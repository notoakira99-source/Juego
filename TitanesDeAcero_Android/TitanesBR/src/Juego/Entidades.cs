using System.Numerics;
using Raylib_cs;

namespace Titanes;

public enum Estado { Avion, Caida, Activo, Derribado, Muerto, Eliminado }

public class ArmaInst
{
    public ArmaDef Def;
    public Rareza Rareza;
    public int Balas;
    public bool[] Acc = new bool[4];
    public int Cargador => (int)(Def.Cargador * (Acc[(int)Titanes.Acc.Cargador] ? 1.45f : 1) + ((int)Rareza >= 3 && Def.Cargador > 5 ? Def.Cargador * 0.15f : 0));
    public float Dano => Def.Dano * (1 + 0.07f * (int)Rareza);
    public float Recarga => Def.Recarga * (1 - 0.06f * (int)Rareza) * (Acc[(int)Titanes.Acc.Cargador] ? 0.85f : 1);
    public string Nombre => Def.Nombre;
    public ArmaInst(ArmaDef d, Rareza r) { Def = d; Rareza = r; Balas = Cargador; }
}

public class Actor
{
    public int Id, Equipo;
    public string Nombre = "";
    public bool Humano, Neutral;            // Neutral: jefe o guardian, no cuenta como equipo
    public Vector3 Pos, Vel;
    public float Yaw, Pitch;
    public Estado Estado = Estado.Avion;
    public bool EnSuelo, Agachado, Planeando, EnGulag, UsoGulag, Saltado;
    public float Vida = 100, VidaMax = 100, Escudo, VidaDerribo;
    public int NivelEscudo = 1, Casco, Mochila;
    public float Evo;
    public float EscudoMax => 25 + 25 * NivelEscudo;

    public readonly ArmaInst[] Armas = new ArmaInst[2];
    public int Ranura;
    public ArmaInst Arma => Armas[Ranura];
    public readonly int[] Balas = new int[6];
    public readonly int[] Curas = new int[5];
    public readonly int[] Granadas = new int[4];
    public int GranadaSel;
    public int Dinero;
    public bool Llave, AutoReanimar;

    public int Clase;
    public float CdTactica, Tactica, Titan, TitanActivo;
    public Vehiculo Veh;

    public float Cadencia, Recargando, Usando, UsoTotal, Deslizando, Retroceso, SinDano, Anim, Destello, CambioArma, Golpe;
    public int CuraEnUso = -1, CuraSel;
    public float Quemado, Pem, Revelado, Disparo;      // Disparo > 0: se le oye y sale en el minimapa
    public bool DobleSalto;
    public Actor UltimoAtacante;
    public float TiempoAtacante;
    public Actor Reanimando;
    public float Reanimacion;
    public int Bajas, Derribos, Asistencias, Muertes, Cofres, Reanimados;
    public float Dano;
    public float Reaparicion;               // cuenta atras en Resurgimiento
    public bool EstandarteTomado;
    public Vector3 PosMuerte;
    public readonly Dictionary<Actor, float> Danantes = new();
    public Cerebro IA;

    public bool Vivo => Estado is Estado.Activo or Estado.Caida or Estado.Derribado or Estado.Avion;
    public bool EnPie => Estado is Estado.Activo or Estado.Caida;
    public int Mecha;
    public bool TitanUsado;
    public Mecha DefMecha => Mechas.Lista[Mecha];
    public Clase Def => Datos.Clases[Clase];
    public float Altura => Estado == Estado.Derribado ? 0.8f : Agachado || Deslizando > 0 ? 1.25f : 1.9f;
    public Vector3 Ojo => Pos + new Vector3(0, Altura * 0.86f, 0);
    public Vector3 Centro => Pos + new Vector3(0, Altura * 0.55f, 0);
    public Vector3 Frente => new(MathF.Sin(Yaw) * MathF.Cos(Pitch), MathF.Sin(Pitch), MathF.Cos(Yaw) * MathF.Cos(Pitch));
    public int ContarCuras => Curas.Sum();
    public int ContarGranadas() => Granadas.Sum();
}

public class Vehiculo
{
    public VehiculoDef Def;
    public Vector3 Pos, Vel;
    public float Yaw, Vida, VidaMax, Anim, Destello, Cadencia, Cadencia2, Vuelo = 40, Pem, Dash, Pisoton, Blindado;
    public bool EsTitan;
    public Actor Dueno;
    public int Clase;                      // solo titanes
    public readonly List<Actor> Ocupantes = new();
    public Actor Conductor => Ocupantes.Count > 0 ? Ocupantes[0] : null;
    public bool Vivo => Vida > 0;
    public float Radio => EsTitan ? 1.5f : Def.Radio;
    public float Altura => EsTitan ? 4.6f : Def.Altura;
    public Vector3 Centro => Pos + new Vector3(0, Altura * 0.55f, 0);
}

public enum ClaseBotin { Arma, Municion, Cura, Granada, Escudo, Casco, Mochila, Acc, Dinero, Llave, Estandarte, AutoReanimar }

public class Botin
{
    public Vector3 Pos;
    public ClaseBotin Clase;
    public int Indice, Cantidad = 1;
    public ArmaInst Arma;
    public Rareza Rareza;
    public Actor De;               // estandarte
    public Actor Descartada;       // quien la tiro: no la recoge sola
    public bool Tomado;
}

public class Cofre { public Vector3 Pos; public bool Abierto, Dorado, Boveda; public float Caida; }

public class Proyectil
{
    public Vector3 Pos, Vel;
    public float Dano, Gravedad, Explosion, Vida = 3, Recorrido, Caida = 999, Cabeza = 1.5f;
    public Actor Dueno;
    public Vehiculo DeVehiculo;
    public string Arma = "";
    public Color Color;
    public TipoDisparo Tipo;
}

public class Granada { public Vector3 Pos, Vel; public int Tipo; public float Mecha = 2.2f; public Actor Dueno; }
public class Nube { public Vector3 Pos; public int Tipo; public float Vida, Radio; public Actor Dueno; }   // 0 humo, 1 fuego, 2 curacion

public class Particula { public Vector3 Pos, Vel; public float Vida, Max, Tam, Grav; public Color Color; }
public class Estela { public Vector3 A, B; public float Vida, Grosor; public Color Color; }
public class Peligro { public Vector3 Pos; public float Radio, Tiempo, Max, Dano; public Actor Dueno; public bool Aereo; }

public class NumeroDano { public Vector3 Pos; public int Valor; public float Vida = 0.8f; public bool Escudo, Cabeza; }
public class Noticia { public string Texto; public float Vida = 6; public Color Color; }
public class Marca { public Vector3 Pos; public float Vida = 12; public string Texto; public Actor De; public bool Enemigo; }

public enum TipoContrato { Caza, Reconocimiento, Saqueo }
public class Contrato
{
    public TipoContrato Tipo;
    public Vector3 Pos;
    public bool Libre = true;
    public int Equipo = -1, Objetivo = -1, Progreso;
    public float Tiempo, Captura;
}

/// Jefe neutral que aparece a media partida y suelta botin de primera.
public class Jefe
{
    public string Nombre;
    public Forma Forma;
    public Vector3 Pos, Hogar;
    public float Yaw, Vida, VidaMax, Radio, Altura, Anim, Destello, Cadencia, Ataque = 4;
    public Color Color;
    public bool Vivo => Vida > 0;
    public Vector3 Centro => Pos + new Vector3(0, Altura * 0.55f, 0);
}

/// Mandos de un fotograma (teclado y raton, mando o piloto automatico).
public struct Mando
{
    public Vector2 Mover, Mirar;
    public bool Fuego, FuegoNuevo, Apuntar, Salto, SaltoNuevo, Agacharse, AgacharseNuevo, Correr, Recargar, Usar, UsarMantenido;
    public bool Cambiar, Ranura1, Ranura2, Curar, SiguienteCura, Granada, SiguienteGranada, Tactica, Titan, Marcar, Golpe, Soltar;
}
