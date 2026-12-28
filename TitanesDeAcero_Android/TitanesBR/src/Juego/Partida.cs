using System.Numerics;
using Raylib_cs;

namespace Titanes;

public enum FinPartida { Jugando, Victoria, Derrota }

/// Simulacion completa de una partida. No lee teclado ni dibuja: recibe un Mando.
public partial class Partida
{
    public readonly Guardado G;
    public readonly ModoJuego Modo;
    public readonly Mapa Mapa;
    public readonly Random Azar;
    public readonly List<Actor> Actores = new();
    public readonly List<Vehiculo> Vehiculos = new();
    public readonly List<Botin> Botines = new();
    public readonly List<Cofre> Cofres = new();
    public readonly List<Proyectil> Proyectiles = new();
    public readonly List<Granada> Granadas = new();
    public readonly List<Nube> Nubes = new();
    public readonly List<Particula> Particulas = new();
    public readonly List<Estela> Estelas = new();
    public readonly List<Peligro> Peligros = new();
    public readonly List<NumeroDano> Numeros = new();
    public readonly List<Noticia> Noticias = new();
    public readonly List<Marca> Marcas = new();
    public readonly List<Contrato> Contratos = new();
    public Jefe Jefe;
    public Actor Yo;
    public Actor Observado;               // a quien sigue la camara al morir
    public FinPartida Fin;
    public int Puesto, EquiposTotales, XpGanada, CreditosGanados, RangoGanado, Contratados;
    public float Tiempo, TiempoFin, Temblor, MarcaImpacto, MarcaBaja, DanoRecibido, AnguloDano;
    public string Cartel = "", CartelSub = "";
    public float CartelTiempo;
    public Actor Asesino;
    public string ArmaAsesina = "";
    public int Clima;                      // 0 dia, 1 atardecer, 2 noche, 3 niebla
    public int ContratosHechos;
    public bool Automatica;                // piloto automatico tambien para el humano (pruebas)

    // avion
    public Vector3 AvionA, AvionB, AvionPos;
    public float AvionT;
    const float DuracionAvion = 22, AltoAvion = 130;

    public bool Entrenamiento => Modo.Entrenamiento;

    public Partida(Guardado g, int modo, int semilla)
    {
        G = g;
        Modo = Datos.Modos[modo];
        Azar = new Random(semilla);
        Mapa = new Mapa(semilla);
        Clima = Azar.Next(10) switch { < 5 => 0, < 7 => 1, < 9 => 2, _ => 3 };

        CrearEquipos();
        CrearMundo();

        float ang = (float)Azar.NextDouble() * MathF.Tau, off = R(-90, 90);
        var dir = new Vector3(MathF.Sin(ang), 0, MathF.Cos(ang));
        var lat = new Vector3(dir.Z, 0, -dir.X) * off;
        AvionA = lat - dir * 370 + new Vector3(0, AltoAvion, 0);
        AvionB = lat + dir * 370 + new Vector3(0, AltoAvion, 0);
        AvionPos = AvionA;
        PrepararZona();
        if (Entrenamiento) PrepararEntrenamiento();
        else
        {
            foreach (var a in Actores) { a.Pos = AvionA; a.Estado = Estado.Avion; }
            Avisar("DESPLIEGUE", "ESPACIO para saltar  -  M abre el mapa para marcar tu destino", 6);
        }
    }

    public float R(float a, float b) => a + (float)Azar.NextDouble() * (b - a);

    void CrearEquipos()
    {
        int total = Entrenamiento ? 1 : G.Jugadores;
        int tam = Modo.Equipo;
        total = total / tam * tam;
        EquiposTotales = total / tam;
        var nombres = Datos.Nombres.OrderBy(_ => Azar.Next()).ToList();
        for (int i = 0; i < total; i++)
        {
            var a = new Actor
            {
                Id = i, Equipo = i / tam, Humano = i == 0,
                Nombre = i == 0 ? "Tú" : nombres[i % nombres.Count] + (i >= nombres.Count ? "-" + (i / nombres.Count + 1) : ""),
                Mecha = i == 0 ? G.Mecha : Azar.Next(Mechas.Lista.Length),
                Clase = i == 0 ? G.Clase : Azar.Next(Datos.Clases.Length),
            };
            if (!a.Humano) a.IA = new Cerebro(this);
            Actores.Add(a);
        }
        Yo = Actores[0];
        Observado = Yo;
    }

    public void CrearMundo()
    {
        foreach (var p in Mapa.PuntosBotin) SoltarAlAzar(p, false);
        // botin suelto por el campo
        for (int i = 0; i < 220; i++)
        {
            var p = new Vector3(R(-Datos.Lado + 8, Datos.Lado - 8), 0, R(-Datos.Lado + 8, Datos.Lado - 8));
            if (!Mapa.Choca(p, 1, 2, 0.1f)) SoltarAlAzar(p, false);
        }
        foreach (var p in Mapa.PuntosCofre) Cofres.Add(new Cofre { Pos = p, Dorado = Azar.Next(9) == 0 });

        int n = 0;
        foreach (var p in Mapa.PuntosVehiculo)
        {
            int tipo = n < 14 ? 0 : n < 22 ? 1 : n < 24 ? 2 : 3;
            var def = Datos.Vehiculos[tipo];
            Vehiculos.Add(new Vehiculo { Def = def, Pos = p, Vida = def.Vida, VidaMax = def.Vida, Yaw = R(0, MathF.Tau) });
            n++;
        }
        if (Entrenamiento) return;
        var tipos = new[] { TipoContrato.Caza, TipoContrato.Reconocimiento, TipoContrato.Saqueo };
        for (int i = 0; i < 15; i++)
        {
            var c = Datos.Regiones[i % 9].Centro + new Vector3(R(-70, 70), 0, R(-70, 70));
            for (int k = 0; k < 40 && Mapa.Choca(c, 2, 2, 0.1f); k++) c += new Vector3(R(-5, 5), 0, R(-5, 5));
            Contratos.Add(new Contrato { Tipo = tipos[i % 3], Pos = c });
        }
    }

    // ------------------------------------------------------------- avisos
    public void Avisar(string titulo, string sub = "", float t = 3.5f) { Cartel = titulo; CartelSub = sub; CartelTiempo = t; }
    public void Noticia(string texto, Color c) { Noticias.Add(new Noticia { Texto = texto, Color = c }); if (Noticias.Count > 6) Noticias.RemoveAt(0); }

    /// Volumen segun la distancia al punto de vista.
    public void Sonar(string nombre, Vector3 pos, float vol = 1, float alcance = 90)
    {
        float d = Vector3.Distance(pos, Observado.Pos);
        if (d < alcance) Audio.Sfx(nombre, vol * (1 - d / alcance));
    }

    public void Chispas(Vector3 p, Color c, int n, float vel = 6, float tam = 0.18f, float grav = 14)
    {
        if (Particulas.Count > 700 || Vector3.DistanceSquared(p, Observado.Pos) > 140 * 140) return;
        for (int i = 0; i < n; i++)
        {
            var v = new Vector3((float)Random.Shared.NextDouble() - 0.5f, (float)Random.Shared.NextDouble() - 0.2f, (float)Random.Shared.NextDouble() - 0.5f) * vel * 2;
            float vida = 0.25f + (float)Random.Shared.NextDouble() * 0.4f;
            Particulas.Add(new Particula { Pos = p, Vel = v, Vida = vida, Max = vida, Tam = tam, Color = c, Grav = grav });
        }
    }

    // ------------------------------------------------------------- bucle principal
    public void Actualizar(float dt, Mando mando)
    {
        Tiempo += dt;
        if (Fin != FinPartida.Jugando) TiempoFin += dt;
        CartelTiempo -= dt;
        Temblor = MathF.Max(0, Temblor - dt * 2.5f);
        MarcaImpacto -= dt; MarcaBaja -= dt; DanoRecibido -= dt;
        foreach (var n in Noticias) n.Vida -= dt;
        Noticias.RemoveAll(n => n.Vida <= 0);
        foreach (var m in Marcas) m.Vida -= dt;
        Marcas.RemoveAll(m => m.Vida <= 0);

        ActualizarAvion(dt);
        for (int i = 0; i < Actores.Count; i++)
        {
            var a = Actores[i];
            if (a.Estado == Estado.Muerto) { ActualizarMuerto(a, dt); continue; }
            if (a.Estado is Estado.Eliminado or Estado.Avion) continue;
            var m = a == Yo && !Automatica ? mando : (a.IA ??= new Cerebro(this)).Pensar(a, dt);
            ActualizarActor(a, m, dt);
        }
        if (Yo.Estado == Estado.Avion) MandoAvion(Automatica ? (Yo.IA ??= new Cerebro(this)).Pensar(Yo, dt) : mando);
        ActualizarVehiculos(dt);
        ActualizarProyectiles(dt);
        ActualizarGranadas(dt);
        ActualizarJefe(dt);
        ActualizarZona(dt);
        ActualizarEventos(dt);
        ActualizarContratos(dt);
        ActualizarEfectos(dt);
        ActualizarObservado(mando);
        if (!Entrenamiento) ComprobarFin();
    }

    void ActualizarAvion(float dt)
    {
        if (Entrenamiento || AvionT > 1) return;
        AvionT += dt / DuracionAvion;
        AvionPos = Vector3.Lerp(AvionA, AvionB, AvionT);
        foreach (var a in Actores)
        {
            if (a.Estado != Estado.Avion) continue;
            a.Pos = AvionPos; a.Yaw = a == Yo ? a.Yaw : MathF.Atan2(AvionB.X - AvionA.X, AvionB.Z - AvionA.Z);
            if (a != Yo || Automatica)
            {
                bool saltar = (a.IA ??= new Cerebro(this)).QuiereSaltar(a);
                // los compañeros del humano saltan con el
                if (a.Equipo == Yo.Equipo && !Automatica) saltar = Yo.Estado != Estado.Avion;
                if (saltar || AvionT > 0.86f) Saltar(a);
            }
        }
        if (Yo.Estado == Estado.Avion && AvionT > 0.88f) Saltar(Yo);
    }

    void MandoAvion(Mando m)
    {
        Yo.Yaw -= m.Mirar.X; Yo.Pitch = Math.Clamp(Yo.Pitch - m.Mirar.Y, -1.4f, 1.4f);
        if (m.SaltoNuevo && AvionT > 0.14f) Saltar(Yo);
    }

    void Saltar(Actor a)
    {
        if (a.Estado != Estado.Avion) return;
        a.Estado = Estado.Caida; a.Saltado = true;
        a.Pos = AvionPos + new Vector3(R(-2, 2), -3, R(-2, 2));
        a.Vel = new(0, -8, 0);
        if (a.Humano) { Audio.Sfx("viento", 0.8f); Avisar("", "W avanza  -  SHIFT picado  -  el planeador se abre solo", 4); }
    }

    // ------------------------------------------------------------- actor
    void ActualizarActor(Actor a, Mando m, float dt)
    {
        a.Cadencia -= dt; a.Destello = MathF.Max(0, a.Destello - dt); a.Retroceso = MathF.Max(0, a.Retroceso - dt * 5);
        a.Disparo -= dt; a.Revelado -= dt; a.Pem -= dt; a.Golpe -= dt; a.CambioArma -= dt; a.SinDano += dt; a.TiempoAtacante -= dt;
        a.CdTactica -= dt; a.Tactica -= dt;
        if (!Entrenamiento) a.Titan = MathF.Min(1, a.Titan + dt / 210); else a.Titan = 1;
        if (a.Quemado > 0) { a.Quemado -= dt; Danar(a, 7 * dt, a.UltimoAtacante, "Fuego", silencioso: true); if (!a.Vivo) return; }

        a.Yaw -= m.Mirar.X;
        a.Pitch = Math.Clamp(a.Pitch - m.Mirar.Y, -1.45f, 1.45f);

        if (a.Estado == Estado.Derribado) { ActualizarDerribado(a, m, dt); return; }
        if (a.Clase == 5 && a.SinDano > 6 && a.Vida < a.VidaMax) a.Vida = MathF.Min(a.VidaMax, a.Vida + 6 * dt);

        if (a.Veh != null) { if (m.Usar) Bajarse(a); else Conducir(a, m, dt); if (m.Marcar) Marcar(a); if (m.Curar) EmpezarCura(a); ActualizarCura(a, dt); return; }
        if (a.Estado == Estado.Caida) { ActualizarCaida(a, m, dt); return; }

        Moverse(a, m, dt);
        if (m.Ranura1) Cambiar(a, 0);
        if (m.Ranura2) Cambiar(a, 1);
        if (m.Cambiar) Cambiar(a, 1 - a.Ranura);
        if (m.Recargar) Recargar(a);
        if (m.SiguienteCura) SiguienteCura(a);
        if (m.Curar) EmpezarCura(a);
        if (m.SiguienteGranada) a.GranadaSel = Siguiente(a.Granadas, a.GranadaSel);
        if (m.Granada) Lanzar(a);
        if (m.Tactica) Tactica(a);
        if (m.Titan) LlamarTitan(a);
        if (m.Marcar) Marcar(a);
        if (m.Golpe) Cuchillada(a);
        if (m.Soltar) SoltarArma(a);
        ActualizarRecarga(a, dt);
        ActualizarCura(a, dt);
        if (m.Fuego) Disparar(a, m.FuegoNuevo, m.Apuntar);
        Interactuar(a, m, dt);
    }

    static int Siguiente(int[] cantidades, int sel)
    {
        for (int i = 1; i <= cantidades.Length; i++)
            if (cantidades[(sel + i) % cantidades.Length] > 0) return (sel + i) % cantidades.Length;
        return sel;
    }

    void ActualizarCaida(Actor a, Mando m, float dt)
    {
        float suelo = Mapa.Piso(a.Pos, 0.5f);
        float alto = a.Pos.Y - suelo;
        a.Planeando = alto < 45;
        float caida = a.Planeando ? -11 : m.Correr ? -48 : -26;
        float vel = a.Planeando ? 19 : m.Correr ? 14 : 24;
        var f = new Vector3(MathF.Sin(a.Yaw), 0, MathF.Cos(a.Yaw));
        var r = new Vector3(-f.Z, 0, f.X);
        var dir = f * m.Mover.Y + r * m.Mover.X;
        a.Vel = Vector3.Lerp(a.Vel, dir * vel + new Vector3(0, caida, 0), MathF.Min(1, dt * 3));
        DesplazarHorizontal(a, a.Vel * dt, 0.5f, a.Altura);
        a.Pos.Y += a.Vel.Y * dt;
        suelo = Mapa.Piso(a.Pos, 0.5f, 2.5f);
        if (a.Pos.Y <= suelo + 0.05f)
        {
            a.Pos.Y = suelo; a.Estado = Estado.Activo; a.EnSuelo = true; a.Planeando = false; a.Vel = Vector3.Zero;
            Sonar("paso", a.Pos, 1, 40);
            Chispas(a.Pos + new Vector3(0, 0.2f, 0), new Color(200, 190, 170, 255), 8, 3);
        }
    }

    void DesplazarHorizontal(Actor a, Vector3 d, float radio, float altura)
    {
        var p = a.Pos; p.X += d.X;
        if (!Mapa.Choca(p, radio, altura, 1.1f)) a.Pos.X = p.X; else a.Vel.X = 0;
        p = a.Pos; p.Z += d.Z;
        if (!Mapa.Choca(p, radio, altura, 1.1f)) a.Pos.Z = p.Z; else a.Vel.Z = 0;
    }

    void Moverse(Actor a, Mando m, float dt)
    {
        const float radio = 0.45f;
        var f = new Vector3(MathF.Sin(a.Yaw), 0, MathF.Cos(a.Yaw));
        var r = new Vector3(-f.Z, 0, f.X);
        var dir = f * m.Mover.Y + r * m.Mover.X;
        if (dir.LengthSquared() > 1) dir = Vector3.Normalize(dir);

        bool correr = m.Correr && m.Mover.Y > 0.1f && !m.Apuntar && a.CuraEnUso < 0;
        float vel = correr ? 10.5f : 7.2f;
        if (a.Clase == 1 && a.Tactica > 0) vel *= 1.45f;
        if (m.Apuntar) vel *= 0.55f;
        if (a.CuraEnUso >= 0) vel *= 0.5f;
        if (a.Armas[a.Ranura] == null) vel *= 1.08f;
        if (a.Pem > 0) vel *= 0.6f;

        // deslizamiento
        if (m.AgacharseNuevo && correr && a.EnSuelo && a.Deslizando <= 0)
        {
            a.Deslizando = 0.9f;
            a.Vel = new(f.X * 15, a.Vel.Y, f.Z * 15);
            Sonar("turbo", a.Pos, 0.35f, 30);
        }
        a.Agachado = m.Agacharse && a.Deslizando <= 0;
        if (a.Agachado) vel *= 0.5f;
        if (a.Deslizando > 0)
        {
            a.Deslizando -= dt;
            a.Vel.X *= 1 - dt * 1.1f; a.Vel.Z *= 1 - dt * 1.1f;
        }
        else
        {
            float k = MathF.Min(1, dt * (a.EnSuelo ? 14 : 2.5f));
            a.Vel.X += (dir.X * vel - a.Vel.X) * k;
            a.Vel.Z += (dir.Z * vel - a.Vel.Z) * k;
        }

        if (m.SaltoNuevo)
        {
            float fuerza = a.Clase == 1 && a.Tactica > 0 ? 15 : 10;
            if (a.EnSuelo) { a.Vel.Y = fuerza; a.EnSuelo = false; a.Deslizando = 0; }
            else if (Trepar(a, f)) { }
            else if (a.Clase == 1 && a.DobleSalto) { a.Vel.Y = fuerza; a.DobleSalto = false; Sonar("turbo", a.Pos, 0.4f, 30); }
        }
        else if (m.Salto && !a.EnSuelo && a.Vel.Y is < 3 and > -6) Trepar(a, f);

        a.Vel.Y -= 26 * dt;
        DesplazarHorizontal(a, a.Vel * dt, radio, a.Altura);
        float ny = a.Pos.Y + a.Vel.Y * dt;
        if (a.Vel.Y > 0 && Mapa.Choca(new(a.Pos.X, ny, a.Pos.Z), radio, a.Altura, 0.05f)) { a.Vel.Y = 0; ny = a.Pos.Y; }
        float suelo = Mapa.Piso(a.Pos, radio);
        if (ny <= suelo + 0.02f)
        {
            if (a.Vel.Y < -30) Danar(a, (-a.Vel.Y - 30) * 1.5f, null, "Caída");
            a.Pos.Y = suelo; a.Vel.Y = 0; a.EnSuelo = true; a.DobleSalto = true;
        }
        else { a.Pos.Y = ny; a.EnSuelo = false; }

        float antes = a.Anim;
        float rapidez = new Vector2(a.Vel.X, a.Vel.Z).Length();
        if (a.EnSuelo && a.Deslizando <= 0) a.Anim += rapidez * dt * 1.3f;
        if (a.EnSuelo && (int)(antes / MathF.PI) != (int)(a.Anim / MathF.PI) && a.Clase != 3 && !a.Agachado && !a.Humano)
            Sonar("paso", a.Pos, 0.5f, 22);

        if (Mapa.Quema(a.Pos.X, a.Pos.Z) && a.Pos.Y < 0.3f) Danar(a, 18 * dt, null, "Lava", silencioso: true);

        foreach (var s in Mapa.Saltadores)
            if (a.EnSuelo && Vector2.DistanceSquared(new(s.X, s.Z), new(a.Pos.X, a.Pos.Z)) < 3 && a.Pos.Y < 1)
            {
                a.Vel = new(f.X * 12, 30, f.Z * 12); a.EnSuelo = false;
                a.Estado = Estado.Caida;
                Sonar("turbo", a.Pos, 1, 50);
            }
    }

    /// Encaramarse a un borde cercano de hasta 3 m.
    bool Trepar(Actor a, Vector3 f)
    {
        var p = a.Pos + f * 0.9f;
        float borde = Mapa.Piso(p, 0.35f, 3.2f);
        if (borde - a.Pos.Y < 0.6f || borde - a.Pos.Y > 3.2f) return false;
        if (Mapa.Choca(new(p.X, borde, p.Z), 0.4f, 1.3f, 0.1f)) return false;
        a.Vel.Y = MathF.Sqrt(2 * 26 * (borde - a.Pos.Y + 0.35f));
        a.Vel.X = f.X * 5; a.Vel.Z = f.Z * 5;
        return true;
    }

    void ActualizarDerribado(Actor a, Mando m, float dt)
    {
        var f = new Vector3(MathF.Sin(a.Yaw), 0, MathF.Cos(a.Yaw));
        var r = new Vector3(-f.Z, 0, f.X);
        a.Vel.X = (f.X * m.Mover.Y + r.X * m.Mover.X) * 1.8f;
        a.Vel.Z = (f.Z * m.Mover.Y + r.Z * m.Mover.X) * 1.8f;
        DesplazarHorizontal(a, a.Vel * dt, 0.45f, 0.8f);
        float suelo = Mapa.Piso(a.Pos, 0.45f);
        a.Pos.Y = MathF.Max(suelo, a.Pos.Y - 9 * dt);
        a.Anim += new Vector2(a.Vel.X, a.Vel.Z).Length() * dt * 2;
        if (!Actores.Any(o => o != a && o.Equipo == a.Equipo && o.Reanimando == a))
        {
            a.VidaDerribo -= 2.2f * dt;
            if (a.AutoReanimar && m.UsarMantenido)
            {
                a.Reanimacion += dt;
                if (a.Reanimacion > 7) { a.AutoReanimar = false; Levantar(a, null); }
            }
            else a.Reanimacion = 0;
        }
        if (a.VidaDerribo <= 0) Matar(a, a.UltimoAtacante, "Desangrado");
    }

    public void Levantar(Actor a, Actor quien)
    {
        a.Estado = Estado.Activo; a.Vida = 35; a.Reanimacion = 0; a.SinDano = 0;
        if (quien != null) { quien.Reanimados++; if (quien.Humano) Progreso.Sumar(G, 6, 1); }
        Sonar("recoger", a.Pos, 1);
    }

    // ------------------------------------------------------------- camara de espectador
    void ActualizarObservado(Mando m)
    {
        if (Yo.Vivo) { Observado = Yo; return; }
        var vivos = Actores.Where(a => a.Vivo && a.Equipo == Yo.Equipo).ToList();
        if (vivos.Count == 0) vivos = Actores.Where(a => a.Vivo).ToList();
        if (vivos.Count == 0) return;
        if (!vivos.Contains(Observado)) Observado = Asesino is { Vivo: true } && vivos.Contains(Asesino) ? Asesino : vivos[0];
        if (m.FuegoNuevo) Observado = vivos[(vivos.IndexOf(Observado) + 1) % vivos.Count];
    }

    void ActualizarEfectos(float dt)
    {
        foreach (var p in Particulas) { p.Vida -= dt; p.Vel.Y -= p.Grav * dt; p.Pos += p.Vel * dt; if (p.Pos.Y < 0) { p.Pos.Y = 0; p.Vel = Vector3.Zero; } }
        Particulas.RemoveAll(p => p.Vida <= 0);
        foreach (var e in Estelas) e.Vida -= dt;
        Estelas.RemoveAll(e => e.Vida <= 0);
        foreach (var n in Numeros) { n.Vida -= dt; n.Pos.Y += dt * 1.6f; }
        Numeros.RemoveAll(n => n.Vida <= 0);
    }
}
