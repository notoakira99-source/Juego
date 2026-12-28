using System.Numerics;

namespace Titanes;

/// Inteligencia de un combatiente. Solo produce un Mando: juega con las mismas reglas que una persona.
public class Cerebro
{
    readonly Partida p;
    Actor enemigo;
    Vector3 ultimaVista, destino, anterior, rumbo;
    float tMirar, tVisto = 99, tEnemigo, tAtasco, tRodeo, tDecidir, tLado, tGranada;
    int lado = 1, fallos;
    bool visible;
    Botin botin;
    Cofre cofre;
    float tBotin;
    readonly HashSet<object> ignorados = new();
    Vector3? salto;
    float momentoSalto = -1;
    Vector3 error;

    public Cerebro(Partida partida)
    {
        p = partida;
        tMirar = (float)p.Azar.NextDouble() * 0.3f;
    }

    float Habil => p.G.Dificultad;           // 0 recluta, 1 veterano, 2 elite

    public void Alerta(Actor atacante)
    {
        if (enemigo == null || !visible) { enemigo = atacante; ultimaVista = atacante.Pos; tVisto = 0.5f; tEnemigo = 0; }
    }

    /// Elige destino de caida y decide en que punto del recorrido saltar.
    public bool QuiereSaltar(Actor a)
    {
        if (momentoSalto < 0)
        {
            // todo el equipo al mismo sitio
            var azarEquipo = new Random(a.Equipo * 7919 + (int)(p.AvionA.X * 13));
            var region = Datos.Regiones[azarEquipo.Next(9)].Centro;
            salto = region + new Vector3(p.R(-105, 105), 0, p.R(-105, 105));
            var ruta = p.AvionB - p.AvionA;
            var v = salto.Value - p.AvionA; v.Y = 0;
            momentoSalto = Math.Clamp(Vector3.Dot(v, ruta) / ruta.LengthSquared() + p.R(-0.04f, 0.02f), 0.14f, 0.84f);
        }
        return p.AvionT >= momentoSalto;
    }

    public Mando Pensar(Actor a, float dt)
    {
        var m = new Mando();
        if (a.Estado == Estado.Avion) return m;
        tEnemigo += dt; tVisto += dt; tDecidir -= dt; tLado -= dt; tMirar -= dt; tGranada -= dt;

        if (a.Estado == Estado.Derribado)
        {
            var amigo = Companero(a, false);
            if (amigo != null) IrHacia(a, ref m, amigo.Pos, dt, 1.5f, false);
            m.UsarMantenido = a.AutoReanimar;
            return m;
        }

        if (tMirar <= 0) { tMirar = 0.22f + (float)p.Azar.NextDouble() * 0.1f; Mirar(a); }

        if (a.Estado == Estado.Caida)
        {
            var meta = salto ?? p.CentroZona;
            var lider = p.Yo;
            if (a.Equipo == lider.Equipo && a != lider && lider.EnPie) meta = lider.Pos + Desfase(a);
            var v = meta - a.Pos; v.Y = 0;
            Encarar(a, ref m, meta, dt, 6);
            m.Mover.Y = v.Length() > 5 ? 1 : 0;
            m.Correr = v.Length() < 40;
            return m;
        }

        var enZona = !p.FueraDeZona(a.Pos) || a.EnGulag;
        bool hayEnemigo = enemigo != null && enemigo.Vivo && tVisto < 5;

        // curarse cuando no hay nadie a la vista
        if (a.CuraEnUso < 0 && p.MejorCura(a) >= 0 && (!visible || tVisto > 1.2f) && a.SinDano > 1.5f) m.Curar = true;
        if (a.CuraEnUso >= 0 && !visible)
        {
            if (!enZona) IrZona(a, ref m, dt);
            return m;
        }

        if (a.Tactica <= 0 && a.CdTactica <= 0 && !a.EnGulag) m.Tactica = UsarTactica(a, hayEnemigo);
        if (a.Titan >= 1 && hayEnemigo && a.Veh == null && !a.EnGulag && p.Fase >= 1) m.Titan = true;

        var caido = Companero(a, true);
        if (caido != null && a.Veh == null && (!visible || Vector3.Distance(a.Pos, caido.Pos) < 4) && Vector3.Distance(a.Pos, caido.Pos) < 40)
        {
            if (Vector3.Distance(a.Pos, caido.Pos) < 2.2f) m.UsarMantenido = true;
            else IrHacia(a, ref m, caido.Pos, dt, 1.8f, true);
            return m;
        }

        if (a.Veh == null && !visible && enZona && Recuperar(a, ref m, dt)) return m;

        var titan = a.Veh == null ? p.Vehiculos.FirstOrDefault(v => v.EsTitan && v.Dueno == a && v.Conductor == null) : null;
        if (titan != null && Vector3.Distance(a.Pos, titan.Pos) < 30)
        {
            if (Vector3.Distance(a.Pos, titan.Pos) < 3.5f) p.Subirse(a, titan);
            else IrHacia(a, ref m, titan.Pos, dt, 2, true);
        }
        else if (hayEnemigo && enZona && (a.Armas[0] != null || a.Armas[1] != null || a.Veh != null || Vector3.Distance(a.Pos, enemigo.Pos) < 9)) Combatir(a, ref m, dt);
        else
        {
            if (hayEnemigo) Combatir(a, ref m, dt);      // huye hacia la zona disparando
            var movido = m.Mover;
            Explorar(a, ref m, dt, enZona);
            if (hayEnemigo && visible && movido != Vector2.Zero && enZona) m.Mover = movido;
        }

        // recargar en calma
        if (!m.Fuego && !visible && a.Arma != null && a.Arma.Balas < a.Arma.Cargador / 2) m.Recargar = true;
        return m;
    }

    Vector3 Desfase(Actor a) => new(MathF.Cos(a.Id * 2.1f) * 5, 0, MathF.Sin(a.Id * 2.1f) * 5);

    Actor Companero(Actor a, bool derribado)
    {
        Actor mejor = null; float md = float.MaxValue;
        foreach (var o in p.Actores)
        {
            if (o == a || o.Equipo != a.Equipo || (derribado ? o.Estado != Estado.Derribado : !o.EnPie)) continue;
            float d = Vector3.DistanceSquared(a.Pos, o.Pos);
            if (d < md) { md = d; mejor = o; }
        }
        return mejor;
    }

    /// Recoger el estandarte de un caido y llevarlo a una baliza, o recomprarlo en una tienda.
    bool Recuperar(Actor a, ref Mando m, float dt)
    {
        Actor caido = null;
        foreach (var o in p.Actores)
            if (o != a && o.Equipo == a.Equipo && o.Estado == Estado.Muerto && o.Reaparicion <= 0) { caido = o; if (o.Humano) break; }
        if (caido == null) return false;
        // solo se encarga el compañero en pie con menor numero
        if (p.Actores.Any(o => o != a && o.Equipo == a.Equipo && !o.Humano && o.Estado == Estado.Activo && !o.EnGulag && o.Id < a.Id)) return false;

        var tienda = Cercana(a, p.Mapa.Tiendas);
        if (a.Dinero >= Partida.Articulos[2].Precio && tienda is Vector3 t)
        {
            if (Vector3.Distance(a.Pos, t) < 3.5f) p.Comprar(a, 2);
            else IrHacia(a, ref m, t, dt, 2.5f, true);
            return true;
        }
        if (caido.EstandarteTomado)
        {
            if (Cercana(a, p.Mapa.Balizas) is not Vector3 b) return false;
            if (Vector3.Distance(a.Pos, b) < 3.5f) m.UsarMantenido = true;
            else IrHacia(a, ref m, b, dt, 2.5f, true);
            return true;
        }
        var estandarte = p.Botines.FirstOrDefault(x => x.Clase == ClaseBotin.Estandarte && x.De == caido);
        if (estandarte == null || p.FueraDeZona(estandarte.Pos) || Vector3.Distance(a.Pos, estandarte.Pos) > 160) return false;
        if (Vector3.Distance(a.Pos, estandarte.Pos) < 1.6f) p.Recoger(a, estandarte);
        else IrHacia(a, ref m, estandarte.Pos, dt, 1, true);
        return true;
    }

    Vector3? Cercana(Actor a, List<Vector3> puntos)
    {
        Vector3? mejor = null; float md = 260 * 260;
        foreach (var q in puntos)
        {
            float d = Vector3.DistanceSquared(a.Pos, q);
            if (d < md && !p.FueraDeZona(q)) { md = d; mejor = q; }
        }
        return mejor;
    }

    void Mirar(Actor a)
    {
        float alcance = (p.Fase == 0 ? 32 : p.Fase == 1 ? 45 : 60) + Habil * 12;
        if (a.Arma?.Def.Id is "sniper" or "dmr" or "riel") alcance += 50;
        if (p.Clima >= 2) alcance *= 0.75f;
        Actor mejor = null; float md = float.MaxValue;
        var frente = new Vector3(MathF.Sin(a.Yaw), 0, MathF.Cos(a.Yaw));
        var ojo = a.Ojo;
        foreach (var o in p.Actores)
        {
            if (o.Equipo == a.Equipo || !o.Vivo || o.Estado == Estado.Avion || o.EnGulag != a.EnGulag) continue;
            var v = o.Pos - a.Pos;
            float d = v.Length();
            float limite = o.Disparo > 0 ? alcance * 1.6f : alcance;
            if (o.Agachado) limite *= 0.65f;
            if (o.Clase == 3 && o.Tactica > 0) limite = 9;
            if (d > limite) continue;
            // fuera del campo de vision solo se detecta lo cercano o ruidoso
            if (d > 14 && o.Disparo <= 0 && Vector3.Dot(v / d, frente) < 0.3f) continue;
            float peso = d * (o.Estado == Estado.Derribado ? 2.5f : 1) * (o == enemigo ? 0.7f : 1) * (o.Estado == Estado.Caida ? 2 : 1);
            if (peso >= md || !p.Mapa.Ve(ojo, o.Centro) || p.Tapado(ojo, o.Centro)) continue;
            md = peso; mejor = o;
        }
        if (mejor != null)
        {
            if (mejor != enemigo) tEnemigo = 0;
            enemigo = mejor; visible = true; tVisto = 0; ultimaVista = mejor.Pos;
            float e = (2.2f - Habil * 0.7f) * (float)Math.Max(0.25, 1.3 - tEnemigo * 0.35);
            error = new(p.R(-e, e), p.R(-e, e) * 0.5f, p.R(-e, e));
        }
        else
        {
            visible = false;
            if (enemigo != null && !enemigo.Vivo) enemigo = null;
        }
    }

    void Encarar(Actor a, ref Mando m, Vector3 punto, float dt, float rapidez)
    {
        var v = punto - (a.Veh != null ? a.Veh.Pos + new Vector3(0, a.Veh.Altura + 0.6f, 0) : a.Ojo);
        float yaw = MathF.Atan2(v.X, v.Z), pitch = MathF.Atan2(v.Y, MathF.Sqrt(v.X * v.X + v.Z * v.Z));
        float k = MathF.Min(1, dt * rapidez);
        m.Mirar.X = -MathF.IEEERemainder(yaw - a.Yaw, MathF.Tau) * k;
        m.Mirar.Y = (a.Pitch - pitch) * k;
    }

    void Combatir(Actor a, ref Mando m, float dt)
    {
        var obj = enemigo.Estado == Estado.Activo || visible ? (visible ? enemigo.Pos : ultimaVista) : ultimaVista;
        var centro = visible ? enemigo.Centro : ultimaVista + new Vector3(0, 1, 0);
        float dist = Vector3.Distance(a.Pos, obj);

        // arma adecuada a la distancia
        if (a.Veh == null && a.Armas[0] != null && a.Armas[1] != null && a.Recargando <= 0)
        {
            int mejor = Puntuar(a, a.Armas[0], dist) >= Puntuar(a, a.Armas[1], dist) ? 0 : 1;
            if (mejor != a.Ranura) { if (mejor == 0) m.Ranura1 = true; else m.Ranura2 = true; }
        }
        var w = a.Arma;
        var apunta = centro + error * MathF.Min(1, dist / 30);
        if (w != null && a.Veh == null)
        {
            float t = dist / w.Def.Velocidad;
            if (visible) apunta += enemigo.Vel * t * (Habil * 0.45f);
            apunta.Y += 0.5f * w.Def.Gravedad * t * t * 0.9f;
        }
        Encarar(a, ref m, apunta, dt, 5 + Habil * 3);

        float alcance = a.Veh != null ? 70 : w == null ? 2.5f : w.Def.Id switch { "escopeta" => 16, "smg" or "pistola" => 38, "sniper" or "dmr" or "riel" => 150, "cohete" or "lanzagranadas" => 45, _ => 70 };
        bool alineado = MathF.Abs(m.Mirar.X) < 0.25f;
        float reaccion = 0.75f - Habil * 0.25f;
        if (visible && dist < alcance && tEnemigo > reaccion && alineado)
        {
            // rafagas: el recluta dispara a trompicones
            bool rafaga = (tEnemigo * (1.1f + a.Id % 3 * 0.1f)) % 1 < 0.55f + Habil * 0.2f;
            m.Fuego = rafaga; m.FuegoNuevo = rafaga;
            m.Apuntar = dist > 18 && a.Veh == null;
            if (a.Veh is { EsTitan: true }) { m.Apuntar = p.Azar.Next(100) < 40; m.Golpe = dist < 7; m.Tactica = dist > 30 && p.Azar.Next(200) == 0; }
            if (w == null && dist < 2.8f) m.Golpe = true;
        }
        if (w != null && w.Balas == 0) m.Recargar = true;
        if (tGranada <= 0 && a.Veh == null && a.ContarGranadas() > 0 && dist is > 10 and < 32 && (!visible || p.Azar.Next(100) < 2))
        {
            m.Granada = true; tGranada = 9 - Habil * 2;
        }

        // movimiento: acercarse, rodear y esquivar
        if (tLado <= 0) { tLado = 0.6f + (float)p.Azar.NextDouble(); lado = p.Azar.Next(2) == 0 ? -1 : 1; }
        if (a.Veh != null)
        {
            if (a.Veh.Conductor != a) return;
            m.Mover = new(a.Veh.EsTitan ? lado * 0.6f : 0, dist > 25 ? 1 : dist < 10 ? -1 : 0);
            return;
        }
        float ideal = w == null ? 1.5f : w.Def.Id switch { "escopeta" => 5, "smg" => 12, "sniper" or "dmr" or "riel" => 55, _ => 25 };
        if (!visible) { IrHacia(a, ref m, ultimaVista, dt, 2, false); return; }
        bool herido = a.Vida + a.Escudo < 55 && Habil > 0;
        m.Mover.Y = herido ? -1 : dist > ideal * 1.4f ? 1 : dist < ideal * 0.6f ? -0.8f : 0;
        m.Mover.X = lado * (0.4f + Habil * 0.3f);
        if (w == null) m.Mover = new(0, 1);
        if (Habil == 2 && p.Azar.Next(150) == 0) m.SaltoNuevo = true;
        if (Habil >= 1 && p.Azar.Next(220) == 0) m.Agacharse = true;
        if (a.EnGulag && tEnemigo > 6) m.Mover.Y = 1;
    }

    static float Puntuar(Actor a, ArmaInst w, float dist)
    {
        if (w.Balas == 0 && a.Balas[(int)w.Def.Municion] == 0) return -100;
        float s = (int)w.Rareza * 0.4f + (w.Balas == 0 ? -2 : 0);
        return s + w.Def.Id switch
        {
            "escopeta" => dist < 10 ? 6 : 0, "smg" => dist < 25 ? 5 : 2, "sniper" or "dmr" or "riel" => dist > 45 ? 6 : 1,
            "pistola" => 1, "magnum" => 2, "cohete" or "lanzagranadas" => dist > 14 ? 3 : 0, _ => 4,
        };
    }

    bool UsarTactica(Actor a, bool hayEnemigo) => a.Clase switch
    {
        0 => hayEnemigo && a.SinDano < 1,
        1 => hayEnemigo || p.FueraDeZona(a.Pos),
        2 => hayEnemigo && Vector3.Distance(a.Pos, enemigo.Pos) < 8,
        3 => hayEnemigo && a.Vida < 50,
        4 => !hayEnemigo && a.Saltado && p.Fase >= 1,
        _ => a.Vida < 60,
    };

    void IrZona(Actor a, ref Mando m, float dt) => IrHacia(a, ref m, p.CentroSiguiente + Desfase(a), dt, 4, true);

    void Explorar(Actor a, ref Mando m, float dt, bool enZona)
    {
        // hay que moverse hacia la zona?
        var dz = new Vector2(a.Pos.X - p.CentroSiguiente.X, a.Pos.Z - p.CentroSiguiente.Z).Length();
        bool urgente = !enZona || dz > p.RadioSiguiente * 0.9f && (p.Cerrando || p.TiempoZona < 25);
        if (urgente) { IrZona(a, ref m, dt); if (a.Veh == null) Subir(a, ref m, dz); return; }
        if (a.Veh != null)
        {
            if (a.Veh.EsTitan) { IrHacia(a, ref m, p.CentroSiguiente + Desfase(a) * 3, dt, 12, false); return; }
            p.Bajarse(a);
            return;
        }

        // los compañeros de la persona la siguen y obedecen sus marcas
        var yo = p.Yo;
        if (a != yo && a.Equipo == yo.Equipo && yo.EnPie && !yo.EnGulag)
        {
            var marca = p.Marcas.FirstOrDefault(x => x.De == yo);
            float lejos = Vector3.Distance(a.Pos, yo.Pos);
            if (yo.Veh != null && !yo.Veh.EsTitan && lejos < 6) { p.Subirse(a, yo.Veh); return; }
            if (marca != null && Vector3.Distance(a.Pos, marca.Pos) > 5) { IrHacia(a, ref m, marca.Pos + Desfase(a) * 0.5f, dt, 4, true); return; }
            if (lejos > 22) { IrHacia(a, ref m, yo.Pos + Desfase(a), dt, 3, true); return; }
        }

        tBotin += dt;
        if (botin != null && (botin.Tomado || !Interesa(a, botin))) botin = null;
        if (cofre is { Abierto: true }) cofre = null;
        if (tBotin > 14) { if (botin != null) ignorados.Add(botin); if (cofre != null) ignorados.Add(cofre); botin = null; cofre = null; tBotin = 0; }
        if (botin == null && cofre == null && tDecidir <= 0)
        {
            tDecidir = 0.8f;
            Buscar(a);
            tBotin = 0;
        }
        if (botin != null)
        {
            var d = botin.Pos - a.Pos;
            if (new Vector2(d.X, d.Z).Length() < 1.6f && MathF.Abs(d.Y) < 2) { if (!p.Recoger(a, botin)) ignorados.Add(botin); botin = null; }
            else IrHacia(a, ref m, botin.Pos, dt, 1, true);
        }
        else if (cofre != null)
        {
            if (Vector3.Distance(cofre.Pos, a.Pos) < 2.6f) { if (!cofre.Boveda || a.Llave) { a.Llave &= !cofre.Boveda; p.AbrirCofre(cofre, a); } else ignorados.Add(cofre); cofre = null; }
            else IrHacia(a, ref m, cofre.Pos, dt, 2, true);
        }
        else
        {
            // sin nada que recoger: deambular dentro del siguiente circulo, o ir a por alguien al final
            if (destino == Vector3.Zero || Vector3.Distance(a.Pos, destino) < 6 || p.Azar.Next(700) == 0)
            {
                float r = MathF.Max(6, p.RadioSiguiente * 0.6f);
                if (p.Fase >= 3)
                {
                    var presa = p.Actores.Where(o => o.Equipo != a.Equipo && o.EnPie && !o.EnGulag && !o.Neutral).OrderBy(o => Vector3.DistanceSquared(o.Pos, a.Pos)).FirstOrDefault();
                    destino = presa?.Pos ?? p.CentroSiguiente;
                }
                else destino = p.CentroSiguiente + new Vector3(p.R(-r, r), 0, p.R(-r, r));
            }
            IrHacia(a, ref m, destino, dt, 4, p.Fase >= 1);
        }
    }

    bool Interesa(Actor a, Botin b) => b.Clase switch
    {
        ClaseBotin.Arma => a.Armas[0] == null || a.Armas[1] == null ? !a.Armas.Any(w => w?.Def == b.Arma.Def)
            : b.Arma.Rareza > (Rareza)Math.Min((int)a.Armas[0].Rareza, (int)a.Armas[1].Rareza) + 1 && b.Arma.Rareza > a.Arma.Rareza,
        ClaseBotin.Estandarte => b.De.Equipo == a.Equipo,
        ClaseBotin.Municion => a.Armas.Any(w => w != null && (int)w.Def.Municion == b.Indice) && a.Balas[b.Indice] < 60 && p.Util(a, b),
        _ => p.Util(a, b),
    };

    void Buscar(Actor a)
    {
        float md = 45 * 45;
        Botin mb = null; Cofre mc = null;
        foreach (var b in p.Botines)
        {
            float d = Vector3.DistanceSquared(b.Pos, a.Pos);
            if (b.Clase == ClaseBotin.Arma && a.Armas[0] == null && a.Armas[1] == null) d *= 0.2f;
            if (d >= md || MathF.Abs(b.Pos.Y - a.Pos.Y) > 2.5f || ignorados.Contains(b) || !Interesa(a, b) || p.FueraDeZona(b.Pos)) continue;
            md = d; mb = b;
        }
        foreach (var c in p.Cofres)
        {
            float d = Vector3.DistanceSquared(c.Pos, a.Pos) * 0.6f;
            if (c.Abierto || c.Caida > 0 || d >= md || MathF.Abs(c.Pos.Y - a.Pos.Y) > 2.5f || ignorados.Contains(c) || c.Boveda && !a.Llave) continue;
            md = d; mc = c; mb = null;
        }
        botin = mb; cofre = mc;
    }

    void Subir(Actor a, ref Mando m, float distancia)
    {
        if (distancia < 120) return;
        var v = p.Vehiculos.FirstOrDefault(v => !v.EsTitan && !v.Def.Vuela && (v.Conductor == null || v.Conductor.Equipo == a.Equipo)
            && v.Ocupantes.Count < v.Def.Asientos && Vector3.Distance(v.Pos, a.Pos) < v.Radio + 3);
        if (v != null) p.Subirse(a, v);
    }

    /// Camina hacia un punto esquivando obstaculos.
    void IrHacia(Actor a, ref Mando m, Vector3 meta, float dt, float margen, bool correr)
    {
        var v = meta - a.Pos; v.Y = 0;
        float dist = v.Length();
        if (dist < margen) return;
        var dir = v / dist;

        tAtasco += dt;
        if (tAtasco > 0.7f)
        {
            tAtasco = 0;
            if (Vector3.Distance(anterior, a.Pos) < 1.2f && a.CuraEnUso < 0)
            {
                fallos++;
                tRodeo = 0.9f + Math.Min(fallos, 4) * 0.4f;
                float g = (p.Azar.Next(2) == 0 ? 1 : -1) * p.R(1.2f, 2.4f);
                rumbo = new(dir.X * MathF.Cos(g) - dir.Z * MathF.Sin(g), 0, dir.X * MathF.Sin(g) + dir.Z * MathF.Cos(g));
                if (fallos > 6) { if (botin != null) ignorados.Add(botin); if (cofre != null) ignorados.Add(cofre); botin = null; cofre = null; destino = Vector3.Zero; fallos = 0; }
            }
            else fallos = Math.Max(0, fallos - 1);
            anterior = a.Pos;
        }
        if (tRodeo > 0)
        {
            tRodeo -= dt;
            dir = rumbo;
            if (tRodeo > 0.5f && p.Azar.Next(20) == 0) m.SaltoNuevo = true;
        }
        else
        {
            // sondeo por delante: si hay pared, desviarse
            var pie = a.Pos + new Vector3(0, 1.3f, 0);
            if (p.Mapa.Rayo(pie, dir, 3) < 2.5f)
                foreach (float g in new[] { 0.7f, -0.7f, 1.4f, -1.4f })
                {
                    float s = g * (a.Id % 2 == 0 ? 1 : -1);
                    var d = new Vector3(dir.X * MathF.Cos(s) - dir.Z * MathF.Sin(s), 0, dir.X * MathF.Sin(s) + dir.Z * MathF.Cos(s));
                    if (p.Mapa.Rayo(pie, d, 4) >= 3.8f) { dir = d; break; }
                }
        }

        if (!m.Fuego) Encarar(a, ref m, a.Ojo + dir * 10, dt, 8);
        float yaw = a.Yaw - m.Mirar.X;
        var f = new Vector3(MathF.Sin(yaw), 0, MathF.Cos(yaw));
        var r = new Vector3(-f.Z, 0, f.X);
        m.Mover = new(Vector3.Dot(dir, r), Vector3.Dot(dir, f));
        m.Correr = correr && !m.Fuego && dist > 12;
        if (correr && dist > 30 && Habil > 0 && p.Azar.Next(500) == 0) m.AgacharseNuevo = true;
    }
}
