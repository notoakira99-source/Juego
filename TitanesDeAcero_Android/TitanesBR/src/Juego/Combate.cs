using System.Numerics;
using Raylib_cs;

namespace Titanes;

public partial class Partida
{
    void Cambiar(Actor a, int r)
    {
        if (a.Ranura == r) return;
        a.Ranura = r; a.Recargando = 0; a.CambioArma = 0.35f;
    }

    public void Recargar(Actor a)
    {
        var w = a.Arma;
        if (w == null || a.Recargando > 0 || w.Balas >= w.Cargador || a.Balas[(int)w.Def.Municion] <= 0) return;
        a.Recargando = w.Recarga;
        a.CuraEnUso = -1;
        if (a.Humano) Audio.Sfx("vacio", 0.8f);
    }

    void ActualizarRecarga(Actor a, float dt)
    {
        if (a.Recargando <= 0) return;
        a.Recargando -= dt;
        var w = a.Arma;
        if (a.Recargando > 0 || w == null) return;
        int tipo = (int)w.Def.Municion, n = Math.Min(w.Cargador - w.Balas, a.Balas[tipo]);
        w.Balas += n;
        if (!Entrenamiento) a.Balas[tipo] -= n;
        if (a.Humano) Audio.Sfx("recoger", 0.45f);
    }

    public void Disparar(Actor a, bool nuevo, bool apuntando)
    {
        var w = a.Arma;
        if (w == null) { if (nuevo) Cuchillada(a); return; }
        if (a.CambioArma > 0 || a.Cadencia > 0 || !w.Def.Auto && !nuevo && a.Humano && !Automatica) return;
        if (a.Recargando > 0)
        {
            // las escopetas pueden interrumpir la recarga
            if (w.Def.Id != "escopeta" || w.Balas == 0) return;
            a.Recargando = 0;
        }
        if (w.Balas <= 0) { if (a.Humano && nuevo) Audio.Sfx("vacio"); Recargar(a); return; }
        a.CuraEnUso = -1;
        a.Cadencia = 1 / w.Def.Cadencia;
        w.Balas--;

        float disp = w.Def.Dispersion;
        float movimiento = new Vector2(a.Vel.X, a.Vel.Z).Length();
        if (apuntando) disp *= w.Def.Perdigones > 1 ? 0.8f : 0.3f;
        else if (w.Def.Id is "sniper" or "dmr" or "riel") disp = 0.07f;
        if (movimiento > 3) disp *= 1.35f;
        if (!a.EnSuelo) disp *= 1.7f;
        if (a.Agachado) disp *= 0.75f;
        if (w.Acc[(int)Acc.Empunadura]) disp *= 0.75f;
        if (w.Acc[(int)Acc.Mira] && apuntando) disp *= 0.75f;

        var origen = a.Ojo;
        for (int i = 0; i < w.Def.Perdigones; i++)
        {
            var d = a.Frente + new Vector3(R(-disp, disp), R(-disp, disp), R(-disp, disp));
            d = Vector3.Normalize(d);
            Proyectiles.Add(new Proyectil
            {
                Pos = origen + d * 0.5f, Vel = d * w.Def.Velocidad, Dano = w.Dano, Gravedad = w.Def.Gravedad, Explosion = w.Def.Explosion,
                Dueno = a, Arma = w.Def.Nombre, Color = w.Def.Color, Caida = w.Def.Caida, Cabeza = w.Def.Cabeza,
                Tipo = w.Def.Explosion > 0 ? (w.Def.Gravedad > 10 ? TipoDisparo.Granada : TipoDisparo.Cohete) : TipoDisparo.Bala,
                Vida = 3,
            });
        }
        float retro = w.Def.Retroceso * (w.Acc[(int)Acc.Empunadura] ? 0.6f : 1) * (apuntando ? 0.7f : 1) * (a.Agachado ? 0.7f : 1);
        a.Pitch = MathF.Min(1.45f, a.Pitch + retro);
        a.Yaw += R(-retro, retro) * 0.35f;
        a.Retroceso = 1;
        bool silencio = w.Acc[(int)Acc.Silenciador];
        if (!silencio) a.Disparo = 1.5f;
        if (a.Humano) Audio.Sfx(w.Def.Sonido, silencio ? 0.25f : 0.7f);
        else Sonar(w.Def.Sonido, a.Pos, silencio ? 0.15f : 0.6f, silencio ? 25 : 120);
        if (w.Balas == 0 && a.Balas[(int)w.Def.Municion] > 0) Recargar(a);
    }

    void Cuchillada(Actor a)
    {
        if (a.Golpe > 0 || a.Veh != null) return;
        a.Golpe = 0.6f;
        a.CuraEnUso = -1;
        var f = new Vector3(MathF.Sin(a.Yaw), 0, MathF.Cos(a.Yaw));
        Sonar("impacto", a.Pos, 0.8f, 30);
        foreach (var o in Actores.ToList())
        {
            var v = o.Centro - a.Centro;
            if (o.Equipo == a.Equipo || !o.Vivo || v.Length() > 2.8f || Vector3.Dot(Vector3.Normalize(new(v.X, 0, v.Z + 0.001f)), f) < 0.4f) continue;
            Danar(o, 45, a, "Cuchilla");
            break;
        }
        if (Jefe is { Vivo: true } && Vector3.Distance(Jefe.Centro, a.Centro) < Jefe.Radio + 2.5f) DanarJefe(45, a);
    }

    // ------------------------------------------------------------- daño
    public bool SonAliados(Actor a, Actor b) => a != null && b != null && a.Equipo == b.Equipo;

    public void Danar(Actor v, float d, Actor atacante, string arma, bool cabeza = false, bool silencioso = false)
    {
        if (!v.Vivo || v.Estado == Estado.Avion || d <= 0) return;
        if (atacante != null && atacante != v && SonAliados(atacante, v)) return;
        if (v.Veh != null && atacante != null) { DanarVehiculo(v.Veh, d, atacante); return; }
        if (v.Clase == 2) d *= 0.88f;
        if (v.Clase == 0 && v.Tactica > 0) d *= 0.5f;
        if (cabeza) d *= 1 - 0.12f * v.Casco;
        if (!v.Humano && Yo.Equipo == v.Equipo) d *= 0.8f;          // los compañeros bot aguantan un poco mas
        if (v.Humano && atacante is { Humano: false }) d *= G.Dificultad == 0 ? 0.65f : G.Dificultad == 1 ? 0.85f : 1;

        if (atacante is { Humano: false, Neutral: false } && !v.Humano && !v.EnGulag) d *= Fase == 0 ? 0.45f : Fase == 1 ? 0.6f : 0.8f;

        v.SinDano = 0; v.Destello = 0.07f;
        if (atacante != null && atacante != v)
        {
            v.UltimoAtacante = atacante; v.TiempoAtacante = 8;
            v.Danantes[atacante] = Tiempo;
            v.IA?.Alerta(atacante);
        }
        if (v.CuraEnUso >= 0 && !silencioso && d > 12) v.CuraEnUso = -1;

        float total = d;
        bool teniaEscudo = v.Escudo > 0;
        if (v.Estado == Estado.Derribado) v.VidaDerribo -= d;
        else
        {
            float e = MathF.Min(v.Escudo, d);
            if (arma is "Zona" or "Caída" or "Lava" or "Desangrado") e = 0;
            v.Escudo -= e; d -= e;
            v.Vida -= d;
        }

        if (atacante != null && atacante != v)
        {
            atacante.Dano += total;
            if (atacante.Armas[0] != null || atacante.Veh != null) atacante.Titan = MathF.Min(1, atacante.Titan + total / 1600);
            Evolucionar(atacante, total);
            if (atacante.Humano && !silencioso)
            {
                MarcaImpacto = 0.18f;
                if (G.NumerosDano) Numeros.Add(new NumeroDano { Pos = v.Centro + new Vector3(R(-0.5f, 0.5f), 0.8f, R(-0.5f, 0.5f)), Valor = (int)MathF.Ceiling(total), Escudo = teniaEscudo, Cabeza = cabeza });
                Audio.Sfx("impacto", cabeza ? 0.9f : 0.5f);
                if (teniaEscudo && v.Escudo <= 0) Audio.Sfx("escudo_roto", 0.8f);
            }
        }
        if (v.Humano && !silencioso)
        {
            Audio.Sfx("dano", 0.6f);
            Temblor = MathF.Min(1, Temblor + total / 80);
            if (atacante != null && atacante != v)
            {
                DanoRecibido = 0.8f;
                var dir = atacante.Pos - v.Pos;
                AnguloDano = MathF.IEEERemainder(MathF.Atan2(dir.X, dir.Z) - v.Yaw, MathF.Tau);
            }
        }

        if (v.Estado == Estado.Derribado) { if (v.VidaDerribo <= 0) Matar(v, atacante, arma); }
        else if (v.Vida <= 0) Caer(v, atacante, arma);
    }

    void Evolucionar(Actor a, float d)
    {
        if (a.NivelEscudo is < 1 or >= 4) return;
        a.Evo += d;
        float meta = 120 * a.NivelEscudo + 80;
        if (a.Evo < meta) return;
        a.Evo -= meta;
        a.NivelEscudo++;
        a.Escudo = MathF.Min(a.EscudoMax, a.Escudo + 25);
        if (a.Humano) { Noticia($"Escudo evolucionado a nivel {a.NivelEscudo}", Datos.ColorRareza[a.NivelEscudo]); Audio.Sfx("subir", 0.6f); }
    }

    bool EquipoEnPie(int equipo, Actor salvo, bool conGulag = true) => Actores.Any(o => o != salvo && o.Equipo == equipo && o.Estado is Estado.Activo or Estado.Caida && (conGulag || !o.EnGulag));

    void Caer(Actor v, Actor atacante, string arma)
    {
        if (Entrenamiento) { v.Vida = v.VidaMax; v.Escudo = v.EscudoMax; if (v.Humano) Avisar("", "En el campo de tiro no puedes morir", 2); return; }
        if (v.Veh != null) Bajarse(v);
        if (Modo.Equipo > 1 && !v.EnGulag && v.Estado != Estado.Derribado && EquipoEnPie(v.Equipo, v, false))
        {
            v.Estado = Estado.Derribado; v.VidaDerribo = 100; v.Vida = 0; v.Escudo = 0;
            v.CuraEnUso = -1; v.Recargando = 0; v.Reanimando = null; v.Reanimacion = 0;
            if (atacante != null && atacante != v)
            {
                atacante.Derribos++;
                Noticia($"{atacante.Nombre} derribó a {v.Nombre}", ColorNoticia(atacante, v));
                if (atacante.Humano) { MarcaBaja = 0.4f; Audio.Sfx("baja", 0.6f); }
            }
            return;
        }
        Matar(v, atacante, arma);
    }

    Color ColorNoticia(Actor atacante, Actor v)
        => atacante != null && atacante.Equipo == Yo.Equipo ? new Color(110, 240, 255, 255) : v.Equipo == Yo.Equipo ? new Color(255, 100, 90, 255) : new Color(220, 220, 225, 255);

    public void Matar(Actor v, Actor atacante, string arma)
    {
        if (!v.Vivo) return;
        if (v.Veh != null) Bajarse(v);
        if (atacante == v) atacante = null;
        atacante ??= v.TiempoAtacante > 0 ? v.UltimoAtacante : null;
        v.PosMuerte = v.Pos;
        v.Muertes++;
        v.Reanimando = null; v.CuraEnUso = -1; v.Recargando = 0;

        if (atacante != null)
        {
            atacante.Bajas++;
            atacante.Dinero += 500;
            atacante.Titan = MathF.Min(1, atacante.Titan + 0.15f);
            foreach (var (otro, t) in v.Danantes)
                if (otro != atacante && Tiempo - t < 10) { otro.Asistencias++; otro.Dinero += 200; }
            Noticia($"{atacante.Nombre} [{arma}] {v.Nombre}", ColorNoticia(atacante, v));
            if (atacante.Humano)
            {
                MarcaBaja = 0.6f; Audio.Sfx("baja", 1);
                Avisar("", $"ELIMINASTE A {v.Nombre.ToUpper()}", 2);
                Progreso.Sumar(G, 0, 1);
            }
        }
        else Noticia($"{v.Nombre} cayó ({arma})", ColorNoticia(null, v));
        v.Danantes.Clear();
        if (v.Humano) { Asesino = atacante; ArmaAsesina = arma; Audio.Sfx("alarma", 0.7f); }
        ResolverContratos(v, atacante);

        if (v.EnGulag) { v.Estado = Estado.Eliminado; FinGulag(v); return; }
        if (IrAlGulag(v)) return;

        SoltarTodo(v);
        v.Estado = Estado.Muerto;
        v.Vida = 0; v.Escudo = 0;
        v.EstandarteTomado = false;
        v.Reaparicion = Modo.Resurgimiento && Fase < 3 ? 24 : 0;

        if (Modo.Equipo == 1) { Eliminar(v); return; }
        if (!EquipoEnPie(v.Equipo, v))
        {
            // el equipo entero cae: los derribados mueren y nadie vuelve
            foreach (var o in Actores.Where(o => o.Equipo == v.Equipo && o != v).ToList())
            {
                if (o.Estado == Estado.Derribado) Matar(o, o.UltimoAtacante, "Equipo abatido");
                if (o.Estado == Estado.Muerto) Eliminar(o);
            }
            Eliminar(v);
        }
        else if (v.Reaparicion <= 0) Botines.Add(new Botin { Pos = v.PosMuerte, Clase = ClaseBotin.Estandarte, De = v, Rareza = Rareza.Legendario });
    }

    void Eliminar(Actor a)
    {
        a.Estado = Estado.Eliminado;
        a.Reaparicion = 0;
    }

    void ActualizarMuerto(Actor a, float dt)
    {
        if (a.Reaparicion <= 0) return;
        a.Reaparicion -= dt;
        if (a.Reaparicion > 0) return;
        var companero = Actores.FirstOrDefault(o => o != a && o.Equipo == a.Equipo && !o.EnGulag && o.Estado is Estado.Activo or Estado.Caida);
        if (companero == null) return;
        if (Fase >= 3) { Botines.Add(new Botin { Pos = a.PosMuerte, Clase = ClaseBotin.Estandarte, De = a, Rareza = Rareza.Legendario }); return; }
        Reaparecer(a, companero.Pos);
    }

    public void Reaparecer(Actor a, Vector3 cerca)
    {
        var p = cerca + new Vector3(R(-18, 18), 0, R(-18, 18));
        p.X = Math.Clamp(p.X, -Datos.Lado + 3, Datos.Lado - 3); p.Z = Math.Clamp(p.Z, -Datos.Lado + 3, Datos.Lado - 3);
        a.Pos = new(p.X, 80, p.Z); a.Vel = Vector3.Zero;
        a.Estado = Estado.Caida;
        a.Vida = a.VidaMax; a.Escudo = 25; a.Quemado = 0; a.Pem = 0; a.EstandarteTomado = false; a.Reaparicion = 0;
        DarArma(a, new ArmaInst(Datos.ArmasPie["pistola"], Rareza.Comun));
        a.Balas[(int)Municion.Ligera] = Math.Max(a.Balas[(int)Municion.Ligera], 60);
        a.Curas[0] = Math.Max(a.Curas[0], 2);
        Botines.RemoveAll(b => b.Clase == ClaseBotin.Estandarte && b.De == a);
        if (a.Equipo == Yo.Equipo) Noticia($"{a.Nombre} vuelve al combate", new Color(120, 255, 140, 255));
    }

    // ------------------------------------------------------------- gulag
    public Actor[] Duelo;                       // [1] == null: alguien espera rival
    public float TiempoDuelo;

    bool IrAlGulag(Actor a)
    {
        if (Modo.Resurgimiento || a.UsoGulag || a.Neutral || Fase >= 2) return false;
        if (Modo.Equipo > 1 && !EquipoEnPie(a.Equipo, a)) return false;
        bool esperando = Duelo != null && Duelo[1] == null;
        if (Duelo != null && !esperando && !a.Humano) return false;       // un duelo a la vez
        if (!a.Humano && !esperando && Azar.Next(2) == 0) return false;
        if (Duelo != null && !esperando)
        {
            // el humano tiene prioridad: el duelo en curso se resuelve ya
            var viejos = Duelo; Duelo = null;
            VolverDelGulag(viejos[0]);
            viejos[1].PosMuerte = viejos[1].Pos; viejos[1].Estado = Estado.Eliminado; SalirDeGulagMuerto(viejos[1]);
            esperando = false;
        }
        SoltarTodo(a);
        a.UsoGulag = true;
        if (esperando)
        {
            var otro = Duelo[0];
            EntrarGulag(otro, -15); EntrarGulag(a, 15);
            Duelo[1] = a;
        }
        else
        {
            EntrarGulag(a, -15);
            Duelo = new Actor[] { a, null };
            if (a.Humano)
            {
                // si nadie espera, un guardian ocupa la otra esquina
                var g = new Actor { Id = 900, Equipo = -2, Nombre = "Guardián del Gulag", Neutral = true, Clase = Azar.Next(6), UsoGulag = true };
                g.IA = new Cerebro(this);
                Actores.Add(g);
                EntrarGulag(g, 15);
                Duelo[1] = g;
            }
        }
        TiempoDuelo = 45;
        if (a.Humano) Avisar("GULAG", "Gana el duelo para volver a la isla", 4);
        return true;
    }

    void EntrarGulag(Actor a, float z)
    {
        a.Estado = Estado.Activo; a.EnGulag = true;
        a.Pos = Mapa.Gulag + new Vector3(0, 0, z); a.Vel = Vector3.Zero;
        a.Yaw = z < 0 ? 0 : MathF.PI; a.Pitch = 0;
        a.Vida = a.VidaMax; a.Escudo = 50; a.Quemado = 0; a.Pem = 0; a.Tactica = 0; a.CuraEnUso = -1; a.Recargando = 0;
        a.Armas[0] = new ArmaInst(Datos.ArmasPie["magnum"], Rareza.Comun); a.Armas[1] = null; a.Ranura = 0; a.CambioArma = 2;
        a.Balas[(int)Municion.Pesada] = 36;
    }

    void SalirDeGulagMuerto(Actor o)
    {
        o.EnGulag = false;
        if (o.Neutral) { o.Estado = Estado.Eliminado; return; }
        o.Armas[0] = o.Armas[1] = null;
        o.Estado = Estado.Muerto;
        if (Modo.Equipo == 1 || !EquipoEnPie(o.Equipo, o)) { Eliminar(o); foreach (var c in Actores.Where(c => c.Equipo == o.Equipo && c.Estado == Estado.Muerto)) Eliminar(c); }
        else Botines.Add(new Botin { Pos = o.PosMuerte, Clase = ClaseBotin.Estandarte, De = o, Rareza = Rareza.Legendario });
    }

    void FinGulag(Actor perdedor)
    {
        SalirDeGulagMuerto(perdedor);
        var ganador = Duelo?.FirstOrDefault(o => o != null && o != perdedor && o.EnGulag);
        Duelo = null;
        if (ganador != null) VolverDelGulag(ganador);
    }

    void VolverDelGulag(Actor a)
    {
        a.EnGulag = false;
        if (a.Neutral) { a.Estado = Estado.Eliminado; return; }
        a.Armas[0] = null;
        Array.Clear(a.Balas);
        var c = CentroZona;
        var comp = Actores.FirstOrDefault(o => o != a && o.Equipo == a.Equipo && o.EnPie && !o.EnGulag);
        Reaparecer(a, comp?.Pos ?? c + new Vector3(R(-RadioZona, RadioZona), 0, R(-RadioZona, RadioZona)) * 0.6f);
        if (a.Humano) Avisar("HAS GANADO EL GULAG", "Vuelves a la isla", 4);
    }

    void ActualizarDuelo(float dt)
    {
        if (Duelo == null) return;
        TiempoDuelo -= dt;
        if (TiempoDuelo > 0 && Fase < 2) return;
        var (a, b) = (Duelo[0], Duelo[1]);
        if (b == null) { Duelo = null; VolverDelGulag(a); return; }      // nadie llego a retarle
        var ganador = a.Vida + a.Escudo >= b.Vida + b.Escudo ? a : b;
        var perdedor = ganador == a ? b : a;
        perdedor.PosMuerte = perdedor.Pos;
        perdedor.Estado = Estado.Eliminado;
        if (perdedor.Humano) ArmaAsesina = "Tiempo del Gulag";
        FinGulag(perdedor);
    }

    // ------------------------------------------------------------- proyectiles
    static float DistSegmento(Vector3 p, Vector3 a, Vector3 b, out float t)
    {
        var ab = b - a;
        t = Math.Clamp(Vector3.Dot(p - a, ab) / MathF.Max(1e-5f, ab.LengthSquared()), 0, 1);
        return Vector3.Distance(p, a + ab * t);
    }

    void ActualizarProyectiles(float dt)
    {
        for (int i = Proyectiles.Count - 1; i >= 0; i--)
        {
            var p = Proyectiles[i];
            p.Vida -= dt;
            p.Vel.Y -= p.Gravedad * dt;
            var paso = p.Vel * dt;
            float largo = paso.Length();
            if (largo < 1e-4f) { Proyectiles.RemoveAt(i); continue; }
            var dir = paso / largo;
            float tope = Mapa.Rayo(p.Pos, dir, largo);
            var fin = p.Pos + dir * tope;

            // primer objetivo tocado antes del muro
            Actor blanco = null; Vehiculo veh = null; bool jefe = false, cabeza = false; float mejor = 2;
            foreach (var a in Actores)
            {
                if (a == p.Dueno || !a.Vivo || a.Estado == Estado.Avion || a.Veh != null || SonAliados(a, p.Dueno)) continue;
                if (Vector3.DistanceSquared(a.Pos, p.Pos) > (largo + 4) * (largo + 4)) continue;
                float radio = a.Estado == Estado.Derribado ? 0.75f : 0.55f;
                var baja = a.Pos + new Vector3(0, 0.35f, 0);
                var alta = a.Pos + new Vector3(0, a.Altura * 0.62f, 0);
                var cab = a.Pos + new Vector3(0, a.Altura * 0.9f, 0);
                if (DistSegmento(cab, p.Pos, fin, out float tc) < 0.3f && tc < mejor) { mejor = tc; blanco = a; cabeza = true; }
                float d1 = DistSegmento(baja, p.Pos, fin, out float t1), d2 = DistSegmento(alta, p.Pos, fin, out float t2), d3 = DistSegmento((baja + alta) / 2, p.Pos, fin, out float t3);
                float t = d1 < radio ? t1 : d3 < radio ? t3 : d2 < radio ? t2 : 2;
                if (t < mejor) { mejor = t; blanco = a; cabeza = false; }
            }
            foreach (var v in Vehiculos)
            {
                if (!v.Vivo || v == p.DeVehiculo || v.Conductor != null && SonAliados(v.Conductor, p.Dueno) || v.EsTitan && v.Conductor == null && SonAliados(v.Dueno, p.Dueno)) continue;
                if (DistSegmento(v.Centro, p.Pos, fin, out float t) < v.Radio + 0.2f && t < mejor) { mejor = t; veh = v; blanco = null; }
            }
            if (Jefe is { Vivo: true } && p.Dueno != null && DistSegmento(Jefe.Centro, p.Pos, fin, out float tj) < Jefe.Radio && tj < mejor) { mejor = tj; jefe = true; blanco = null; veh = null; }

            bool toca = blanco != null || veh != null || jefe;
            var impacto = toca ? Vector3.Lerp(p.Pos, fin, mejor) : fin;
            p.Recorrido += largo;

            if (toca || tope < largo - 1e-3f || p.Vida <= 0)
            {
                if (p.Explosion > 0) Explotar(impacto - dir * 0.3f, p.Explosion, p.Dano, p.Dueno, p.Arma, p.DeVehiculo);
                else
                {
                    float d = p.Dano;
                    if (p.Recorrido > p.Caida) d *= MathF.Max(0.4f, 1 - (p.Recorrido - p.Caida) / (p.Caida * 2 + 30));
                    if (blanco != null)
                    {
                        Danar(blanco, d * (cabeza ? p.Cabeza : 1), p.Dueno, p.Arma, cabeza);
                        Chispas(impacto, cabeza ? Color.Yellow : new Color(255, 120, 90, 255), 4, 3, 0.12f);
                    }
                    else if (veh != null) { DanarVehiculo(veh, d, p.Dueno); Chispas(impacto, Color.Orange, 3, 4, 0.14f); }
                    else if (jefe) { DanarJefe(d, p.Dueno); Chispas(impacto, Color.Orange, 3, 4, 0.14f); }
                    else if (p.Vida > 0) Chispas(impacto, new Color(220, 210, 180, 255), 3, 3, 0.1f);
                }
                Estelas.Add(new Estela { A = p.Pos, B = impacto, Vida = 0.06f, Grosor = 0.07f, Color = p.Color });
                Proyectiles.RemoveAt(i);
                continue;
            }
            if (p.Tipo == TipoDisparo.Cohete) Chispas(p.Pos, new Color(160, 160, 160, 255), 1, 0.5f, 0.3f, -1);
            p.Pos = fin;
        }
    }

    public void Explotar(Vector3 pos, float radio, float dano, Actor autor, string arma, Vehiculo propio = null)
    {
        Chispas(pos, new Color(255, 180, 60, 255), 18, 10, 0.45f);
        Chispas(pos, new Color(90, 80, 75, 255), 10, 4, 0.7f, -2);
        Sonar("explosion", pos, 1, 160);
        float dv = Vector3.Distance(pos, Observado.Pos);
        if (dv < 30) Temblor = MathF.Min(1, Temblor + (30 - dv) / 40);
        foreach (var a in Actores.ToList())
        {
            if (!a.Vivo || a.Estado == Estado.Avion || a.Veh != null) continue;
            float d = Vector3.Distance(a.Centro, pos);
            if (d > radio || !Mapa.Ve(pos, a.Centro)) continue;
            float k = 1 - d / radio * 0.65f;
            float extra = autor != null && autor.Clase == 4 ? 1.2f : 1;
            Danar(a, dano * k * extra * (a == autor ? 0.45f : 1), autor, arma);
            if (a.Vivo && a.Veh == null) { var v = Vector3.Normalize(a.Centro - pos + new Vector3(0, 0.6f, 0)); a.Vel += v * 7 * k; a.EnSuelo = false; }
        }
        foreach (var v in Vehiculos.ToList())
        {
            if (!v.Vivo || v == propio || v.Conductor != null && SonAliados(v.Conductor, autor) || Vector3.Distance(v.Centro, pos) > radio + v.Radio) continue;
            DanarVehiculo(v, dano * 1.5f, autor);
        }
        if (Jefe is { Vivo: true } && autor != null && Vector3.Distance(Jefe.Centro, pos) < radio + Jefe.Radio) DanarJefe(dano, autor);
    }

    // ------------------------------------------------------------- granadas
    void Lanzar(Actor a)
    {
        if (a.Granadas[a.GranadaSel] <= 0) a.GranadaSel = Siguiente(a.Granadas, a.GranadaSel);
        if (a.Granadas[a.GranadaSel] <= 0 || a.Golpe > 0) return;
        if (!Entrenamiento) a.Granadas[a.GranadaSel]--;
        a.Golpe = 0.8f; a.CuraEnUso = -1;
        Granadas.Add(new Granada { Pos = a.Ojo + a.Frente, Vel = a.Frente * 26 + new Vector3(0, 5, 0) + a.Vel * 0.4f, Tipo = a.GranadaSel, Dueno = a });
        Sonar("lanzar", a.Pos, 0.8f, 40);
    }

    void ActualizarGranadas(float dt)
    {
        for (int i = Granadas.Count - 1; i >= 0; i--)
        {
            var g = Granadas[i];
            g.Mecha -= dt;
            g.Vel.Y -= 24 * dt;
            var paso = g.Vel * dt;
            float l = paso.Length();
            bool rebote = false;
            if (l > 1e-4f)
            {
                var d = paso / l;
                if (Mapa.Rayo(g.Pos, d, l + 0.15f) < l + 0.1f)
                {
                    rebote = true;
                    if (MathF.Abs(g.Vel.Y) > MathF.Abs(g.Vel.X) + MathF.Abs(g.Vel.Z) || g.Pos.Y + paso.Y < 0.2f) g.Vel = new(g.Vel.X * 0.6f, -g.Vel.Y * 0.35f, g.Vel.Z * 0.6f);
                    else g.Vel = new(-g.Vel.X * 0.35f, g.Vel.Y, -g.Vel.Z * 0.35f);
                }
                else g.Pos += paso;
            }
            if (g.Mecha > 0 && !(g.Tipo == 2 && rebote)) continue;
            switch (g.Tipo)
            {
                case 0: Explotar(g.Pos, 8, 95, g.Dueno, "Granada"); break;
                case 1: Nubes.Add(new Nube { Pos = g.Pos, Tipo = 0, Vida = 11, Radio = 6, Dueno = g.Dueno }); Sonar("llama", g.Pos, 1); break;
                case 2: Nubes.Add(new Nube { Pos = new(g.Pos.X, Mapa.Piso(g.Pos, 0.3f), g.Pos.Z), Tipo = 1, Vida = 8, Radio = 4.5f, Dueno = g.Dueno }); Sonar("llama", g.Pos, 1); break;
                default:
                    Sonar("riel", g.Pos, 1);
                    Chispas(g.Pos, new Color(120, 220, 255, 255), 30, 12, 0.3f, 0);
                    foreach (var a in Actores.ToList())
                        if (a.Vivo && !SonAliados(a, g.Dueno) && Vector3.Distance(a.Centro, g.Pos) < 10) { a.Pem = 4; a.Revelado = 4; Danar(a, 12, g.Dueno, "Pulso PEM"); }
                    foreach (var v in Vehiculos.ToList())
                        if (v.Vivo && Vector3.Distance(v.Centro, g.Pos) < 11 && !(v.Conductor != null && SonAliados(v.Conductor, g.Dueno))) { v.Pem = 5; DanarVehiculo(v, 120, g.Dueno); }
                    break;
            }
            Granadas.RemoveAt(i);
        }
        for (int i = Nubes.Count - 1; i >= 0; i--)
        {
            var n = Nubes[i];
            n.Vida -= dt;
            if (n.Tipo == 1)
                foreach (var a in Actores.ToList())
                    if (a.EnPie && a.Veh == null && Vector3.Distance(a.Pos, n.Pos) < n.Radio) { if (!SonAliados(a, n.Dueno) || a == n.Dueno) { a.Quemado = 1.2f; if (a != n.Dueno) { a.UltimoAtacante = n.Dueno; a.TiempoAtacante = 4; } } }
            if (n.Tipo == 2)
                foreach (var a in Actores)
                    if (a.EnPie && SonAliados(a, n.Dueno) && Vector3.Distance(a.Pos, n.Pos) < n.Radio) a.Vida = MathF.Min(a.VidaMax, a.Vida + 12 * dt);
            if (n.Vida <= 0) Nubes.RemoveAt(i);
        }
    }

    /// Hay humo entre dos puntos.
    public bool Tapado(Vector3 a, Vector3 b)
    {
        foreach (var n in Nubes)
            if (n.Tipo == 0 && DistSegmento(n.Pos + new Vector3(0, 1.5f, 0), a, b, out _) < n.Radio * 0.8f) return true;
        return false;
    }

    // ------------------------------------------------------------- habilidades
    void Tactica(Actor a)
    {
        if (a.CdTactica > 0 || a.EnGulag) return;
        a.CdTactica = Entrenamiento ? 4 : a.Def.Recarga;
        switch (a.Clase)
        {
            case 0: a.Tactica = 5; Sonar("escudo", a.Pos, 1); break;
            case 1: a.Tactica = 6; a.DobleSalto = true; Sonar("turbo", a.Pos, 1); break;
            case 2:
                Sonar("explosion", a.Pos, 0.8f);
                Chispas(a.Pos + new Vector3(0, 0.3f, 0), new Color(230, 180, 120, 255), 30, 12, 0.35f);
                foreach (var o in Actores.ToList())
                {
                    if (!o.Vivo || SonAliados(o, a) || o.Veh != null || Vector3.Distance(o.Pos, a.Pos) > 9) continue;
                    var v = o.Pos - a.Pos; v.Y = 0;
                    o.Vel = Vector3.Normalize(v + new Vector3(0.01f, 0, 0)) * 14 + new Vector3(0, 10, 0); o.EnSuelo = false;
                    Danar(o, 30, a, "Pisotón");
                }
                if (Jefe is { Vivo: true } && Vector3.Distance(Jefe.Pos, a.Pos) < 12) DanarJefe(80, a);
                break;
            case 3: a.Tactica = 7; Sonar("turbo", a.Pos, 0.5f, 20); break;
            case 4:
                Sonar("radio", a.Pos, 1);
                int n = 0;
                foreach (var o in Actores)
                    if (o.Vivo && !SonAliados(o, a) && Vector3.Distance(o.Pos, a.Pos) < 75) { o.Revelado = 5; n++; }
                if (a.Humano) Avisar("", n == 0 ? "Pulso: ningún enemigo cerca" : $"Pulso: {n} enemigos revelados", 2.5f);
                break;
            case 5:
                Nubes.Add(new Nube { Pos = a.Pos, Tipo = 2, Vida = 8, Radio = 5.5f, Dueno = a });
                Sonar("recoger", a.Pos, 1);
                break;
        }
    }

    public void Marcar(Actor a)
    {
        var o = a.Ojo; var d = a.Frente;
        float dist = Mapa.Rayo(o, d, 260);
        Actor visto = null; float mejor = dist + 1;
        foreach (var e in Actores)
        {
            if (!e.Vivo || SonAliados(e, a)) continue;
            float t = Vector3.Dot(e.Centro - o, d);
            if (t > 0 && t < mejor && Vector3.Distance(e.Centro, o + d * t) < 1.3f + t * 0.012f) { mejor = t; visto = e; }
        }
        var botin = Botines.FirstOrDefault(b => Vector3.Distance(b.Pos + new Vector3(0, 0.4f, 0), o + d * MathF.Min(dist, Vector3.Distance(o, b.Pos))) < 1.2f);
        var pos = visto?.Pos ?? botin?.Pos ?? o + d * dist;
        Marcas.RemoveAll(m => m.De == a);
        Marcas.Add(new Marca { Pos = pos, De = a, Enemigo = visto != null, Texto = visto != null ? "Enemigo" : botin != null ? NombreBotin(botin) : "Aquí" });
        if (a.Equipo == Yo.Equipo) Audio.Sfx("marca", 0.7f);
    }
}
