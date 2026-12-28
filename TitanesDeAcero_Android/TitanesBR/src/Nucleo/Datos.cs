using System.Numerics;
using Raylib_cs;

namespace Titanes;

public enum TipoDisparo { Bala, Cohete, Rayo, Laser, Granada, Llama }

/// Ficha visual de un arma (la usan los modelos de mecha) y base de las armas montadas.
public record Arma(string Id, string Nombre, TipoDisparo Tipo, float Dano, float Cadencia, float Velocidad, int Perdigones,
    float Dispersion, float Calor, float Explosion, bool Guiado, int Municion, string Sonido, Color Color, int Precio);

public enum Forma { Mecha, Piloto, Tanque, Moto, Caza, Buggy, Dron, Soldado, Torreta, Artilleria, Helicoptero, Kamikaze, Coloso, Avispa, Fortaleza, Nemesis, Camion, Generador, Base, Arana, Reparador, Bombardero, Escorpion, Leviatan, Hidra }

public enum Municion { Ligera, Media, Pesada, Cartuchos, Energia, Cohetes }
public enum Rareza { Comun, PocoComun, Raro, Epico, Legendario }
public enum Acc { Mira, Cargador, Empunadura, Silenciador }

/// Arma de infanteria. Caida = distancia a partir de la cual pierde daño.
public record ArmaDef(string Id, string Nombre, Municion Municion, float Dano, float Cadencia, int Cargador, float Recarga,
    float Dispersion, int Perdigones, float Velocidad, float Gravedad, float Caida, bool Auto, float Zoom, float Explosion,
    float Retroceso, float Cabeza, string Sonido, Color Color);

/// Legend / operador: cada uno pilota un Titan (chasis del juego original).
public record Clase(string Nombre, string Titan, string Tactica, string DescTactica, float Recarga, string Pasiva,
    float VidaTitan, float VelTitan, int Variante, Color Color, string ArmaTitanA, string ArmaTitanB);

public record ModoJuego(string Nombre, string Desc, int Equipo, bool Resurgimiento, bool Clasificatoria, bool Entrenamiento);

public record Region(string Nombre, int Bioma, Vector3 Centro, Color Mapa);

public record VehiculoDef(string Nombre, Forma Forma, float Vida, float Velocidad, float Radio, float Altura, bool Vuela, int Asientos, Color Color, string ArmaA);

public static class Datos
{
    static Color C(int r, int g, int b) => new(r, g, b, 255);

    // ------------------------------------------------------------- armas montadas (mecha y vehiculos)
    public static readonly Dictionary<string, Arma> Armas = new Arma[]
    {
        new("metra",  "Ametralladora",      TipoDisparo.Bala,     9, 10,   170, 1, 0.022f, 0, 0,   false, -1, "metralla", C(255,220,90), 0),
        new("auto",   "Cañón automático",   TipoDisparo.Bala,    28, 3,    150, 1, 0.009f, 0, 1.5f,false, -1, "canon",    C(255,160,50), 0),
        new("plasma", "Escopeta de plasma", TipoDisparo.Bala,    10, 1.4f,  95, 9, 0.07f,  0, 0,   false, -1, "plasma",   C(90,255,200), 0),
        new("misil",  "Lanzamisiles",       TipoDisparo.Cohete,  45, 1.4f,  65, 1, 0.02f,  0, 5,   false, -1, "misil",    C(255,90,60), 0),
        new("riel",   "Cañón de riel",      TipoDisparo.Bala,   140, 0.6f, 420, 1, 0,      0, 0,   false, -1, "riel",     C(130,190,255), 0),
        new("laser",  "Láser continuo",     TipoDisparo.Bala,     7, 14,   300, 1, 0.004f, 0, 0,   false, -1, "laser",    C(255,60,200), 0),
        new("grana",  "Lanzagranadas",      TipoDisparo.Granada, 60, 1.3f,  48, 1, 0.015f, 0, 6,   false, -1, "lanzar",   C(150,230,80), 0),
        new("llama",  "Lanzallamas",        TipoDisparo.Llama,    5, 16,    36, 2, 0.11f,  0, 0,   false, -1, "llama",    C(255,130,30), 0),
        new("v_canon","Cañón de 120 mm",    TipoDisparo.Cohete, 120, 0.6f, 130, 1, 0.002f, 0, 8,   false, -1, "canon",    C(255,200,80), 0),
    }.ToDictionary(a => a.Id);

    // ------------------------------------------------------------- armas de infanteria
    public static readonly ArmaDef[] ListaArmas =
    {
        //   id          nombre               municion            dano cad   carg rec   disp    perd vel  grav caida auto   zoom expl retro cabeza sonido      color
        new("pistola",  "Pistola P9",        Municion.Ligera,     15, 5.0f, 15, 1.4f, 0.018f, 1, 190, 3,  35, false, 1.3f, 0, 0.010f, 1.6f, "pistola",   C(200,200,210)),
        new("magnum",   "Magnum Cobalto",    Municion.Pesada,     42, 2.0f,  6, 2.2f, 0.012f, 1, 220, 3,  45, false, 1.4f, 0, 0.035f, 1.7f, "pistola",   C(255,190,120)),
        new("smg",      "Subfusil Avispa",   Municion.Ligera,     13, 13f,  30, 1.9f, 0.032f, 1, 180, 4,  28, true,  1.3f, 0, 0.007f, 1.4f, "metralla",  C(255,220,90)),
        new("fusil",    "Fusil Vanguardia",  Municion.Media,      17, 8.5f, 30, 2.2f, 0.018f, 1, 230, 3,  70, true,  1.6f, 0, 0.009f, 1.6f, "metralla",  C(255,160,60)),
        new("rafaga",   "Fusil Delta",       Municion.Media,      21, 6.0f, 24, 2.3f, 0.012f, 1, 240, 3,  85, true,  1.9f, 0, 0.011f, 1.7f, "metralla",  C(230,120,90)),
        new("lmg",      "Ametralladora Goliat", Municion.Media,   16, 10f,  75, 4.0f, 0.030f, 1, 210, 3,  65, true,  1.4f, 0, 0.008f, 1.4f, "canon",     C(190,190,90)),
        new("dmr",      "Tirador Halcón",    Municion.Pesada,     44, 2.8f, 14, 2.6f, 0.005f, 1, 270, 4, 130, false, 3.0f, 0, 0.024f, 1.8f, "pistola",   C(120,220,160)),
        new("sniper",   "Francotirador",     Municion.Pesada,     90, 0.75f, 5, 3.2f, 0.001f, 1, 300, 9, 250, false, 5.0f, 0, 0.060f, 2.2f, "sniper",    C(150,200,255)),
        new("escopeta", "Escopeta Brasa",    Municion.Cartuchos,  11, 1.2f,  6, 2.8f, 0.065f, 9, 150, 6,  12, false, 1.2f, 0, 0.055f, 1.3f, "escopetazo",C(255,110,60)),
        new("plasma",   "Rifle de plasma",   Municion.Energia,    19, 7.0f, 28, 2.4f, 0.016f, 1, 160, 0,  60, true,  1.6f, 0, 0.008f, 1.5f, "plasma",    C(90,255,200)),
        new("riel",     "Cañón de riel",     Municion.Energia,   105, 0.6f,  3, 3.0f, 0.001f, 1, 600, 0, 400, false, 3.5f, 0, 0.070f, 1.6f, "riel",      C(130,190,255)),
        new("lanzagranadas","Lanzagranadas", Municion.Cohetes,    70, 1.5f,  6, 3.4f, 0.015f, 1,  45, 22, 999, false, 1.2f, 6, 0.050f, 1f,  "lanzar",    C(150,230,80)),
        new("cohete",   "Lanzacohetes",      Municion.Cohetes,   110, 0.8f,  1, 2.6f, 0.006f, 1,  70, 2, 999, false, 1.8f, 7, 0.080f, 1f,   "misil",     C(255,90,60)),
    };
    public static readonly Dictionary<string, ArmaDef> ArmasPie = ListaArmas.ToDictionary(a => a.Id);

    public static readonly Color[] ColorRareza = { C(215,215,215), C(90,220,100), C(70,150,255), C(190,100,255), C(255,185,40) };
    public static readonly string[] NombreRareza = { "Común", "Poco común", "Raro", "Épico", "Legendario" };
    public static readonly string[] NombreMunicion = { "Ligera", "Media", "Pesada", "Cartuchos", "Energía", "Cohetes" };
    public static readonly int[] PaqueteMunicion = { 45, 40, 15, 12, 40, 3 };
    public static readonly int[] MaxMunicion = { 240, 210, 70, 56, 180, 14 };
    public static readonly string[] NombreAcc = { "Mira", "Cargador ampliado", "Empuñadura", "Silenciador" };

    // consumibles: 0 venda, 1 botiquin, 2 celda, 3 bateria, 4 fenix
    public static readonly string[] NombreCura = { "Venda", "Botiquín", "Celda de escudo", "Batería", "Kit Fénix" };
    public static readonly float[] TiempoCura = { 2f, 5f, 2f, 4.5f, 7f };
    public static readonly int[] MaxCura = { 8, 3, 6, 3, 1 };
    // granadas: 0 frag, 1 humo, 2 fuego, 3 pulso PEM
    public static readonly string[] NombreGranada = { "Frag", "Humo", "Incendiaria", "Pulso PEM" };
    public static readonly Color[] ColorGranada = { C(110,200,90), C(210,210,215), C(255,130,40), C(90,200,255) };
    public const int MaxGranada = 3;

    // ------------------------------------------------------------- clases (una por chasis)
    public static readonly Clase[] Clases =
    {
        new("Aria",  "Vanguardia", "Barrera",     "Reduce a la mitad el daño recibido durante 5 s.",       20, "Reanima el doble de rápido",            520, 11, 0, C(70,120,210),  "metra", "auto"),
        new("Kit",   "Colibrí",    "Sobrecarga",  "Corres mucho más rápido y saltas alto durante 6 s.",    18, "Doble salto",                           380, 15, 1, C(235,190,50),  "metra", "plasma"),
        new("Bruno", "Goliat",     "Pisotón",     "Onda de choque que daña y lanza a los cercanos.",       18, "Recibe 12% menos de daño",              700,  9, 2, C(190,70,55),   "auto",  "grana"),
        new("Nyx",   "Espectro",   "Camuflaje",   "Invisible para los enemigos lejanos durante 7 s.",      26, "Pasos silenciosos",                     420, 13, 3, C(120,80,180),  "riel",  "metra"),
        new("Vera",  "Supernova",  "Pulso radar", "Revela a los enemigos cercanos a todo el equipo.",      24, "Cofres y botín se ven en el mapa",      560, 10, 4, C(230,110,40),  "plasma","misil"),
        new("Sol",   "Fénix",      "Baliza",      "Campo que cura a tu equipo durante 8 s.",               28, "Regenera vida tras 6 s sin daño",       440, 13, 5, C(220,60,50),   "llama", "misil"),
    };

    public static readonly VehiculoDef[] Vehiculos =
    {
        new("Buggy Escorpión",       Forma.Buggy,  420, 22, 1.5f, 2.2f, false, 3, C(200,150,70),  null),
        new("Aerodeslizador Avispón",Forma.Moto,   240, 29, 1.1f, 1.8f, false, 2, C(220,60,140),  "metra"),
        new("Tanque Bisonte",        Forma.Tanque, 900, 10, 2.2f, 2.6f, false, 2, C(95,130,70),   "v_canon"),
        new("Caza Halcón",           Forma.Caza,   320, 26, 1.8f, 2.0f, true,  1, C(160,175,195), "auto"),
    };

    public static readonly ModoJuego[] Modos =
    {
        new("Solo",             "Todos contra todos. Una segunda oportunidad en el Gulag.",            1, false, false, false),
        new("Dúos",             "Equipos de 2. Derribos, reanimaciones y balizas de regreso.",         2, false, false, false),
        new("Tríos",            "Equipos de 3 al estilo arena de héroes.",                             3, false, false, false),
        new("Escuadrones",      "Equipos de 4. Coordina con marcas y contratos.",                      4, false, false, false),
        new("Resurgimiento",    "Tríos. Reapareces mientras un compañero siga en pie.",                3, true,  false, false),
        new("Clasificatoria",   "Tríos. Ganas o pierdes puntos de rango según puesto y bajas.",        3, false, true,  false),
        new("Campo de tiro",    "Practica con todas las armas, el Titán y los vehículos.",             1, false, false, true),
    };

    // ------------------------------------------------------------- isla: las 9 regiones del juego original
    public const float Celda = 220, Lado = 330;
    static Region R(string n, int b, int x, int z, int r, int g, int bl) => new(n, b, new Vector3(x * Celda, 0, z * Celda), C(r, g, bl));
    // bioma: 0 ciudad, 1 puerto, 2 industria, 3 ruinas, 4 desierto, 5 selva, 6 nieve, 7 neon, 8 volcan
    public static readonly Region[] Regiones =
    {
        R("Base Cobalto",     0,  0,  0,  98,108,130),
        R("Puerto Cobalto",   1,  1, -1,  80,120,150),
        R("Refinería Norte",  2,  0, -1, 135,120, 92),
        R("Ruinas Delta",     3, -1, -1, 135,112,112),
        R("Llanura de Ámbar", 4, -1,  0, 200,150, 90),
        R("Selva Profunda",   5,  1,  0,  72,135, 72),
        R("Paso Helado",      6,  1,  1, 205,220,238),
        R("Distrito Neón",    7,  0,  1,  92, 72,130),
        R("Monte Cinder",     8, -1,  1, 128, 70, 62),
    };

    public static int RegionEn(float x, float z)
    {
        int cx = Math.Clamp((int)MathF.Round(x / Celda), -1, 1), cz = Math.Clamp((int)MathF.Round(z / Celda), -1, 1);
        for (int i = 0; i < Regiones.Length; i++)
            if ((int)(Regiones[i].Centro.X / Celda) == cx && (int)(Regiones[i].Centro.Z / Celda) == cz) return i;
        return 0;
    }

    // ------------------------------------------------------------- zona
    /// Espera antes de cerrar, duracion del cierre, radio final y daño por segundo fuera.
    public static readonly (float Espera, float Cierre, float Radio, float Dano)[] Fases =
    {
        (75, 45, 270, 1.5f), (50, 40, 170, 2.5f), (40, 30, 100, 4), (35, 30, 52, 6), (30, 25, 22, 10), (20, 35, 0, 14),
    };

    public static readonly string[] Nombres =
    {
        "Halcón","Brasa","Cuervo","Nova","Lince","Trueno","Ámbar","Roco","Vega","Marea","Duna","Teo","Alba","Píxel","Magma","Inés","Rosa","Orión",
        "Kilo","Zorro","Puma","Faro","Hiedra","Cobre","Níquel","Saeta","Bruma","Cometa","Quimera","Yunque","Víbora","Sable","Tundra","Fósil","Krill","Onda",
        "Pardo","Ciro","Mora","Gael","Nilo","Iker","Luna","Rayo","Selva","Ónix","Mango","Turbo","Grillo","Nimbo","Pólvora","Chispa","Jade","Lobo",
    };
}
