using System.Numerics;
using Raylib_cs;

namespace Titanes;

/// Zona, contratos, suministros, ataques aereos, jefe neutral y final de partida.
public partial class Partida
{
    public int Fase;
    public float RadioZona, RadioSiguiente, TiempoZona, Uav;
    public int UavEquipo = -1;
    public bool Cerrando;
    public Vector3 CentroZona, CentroSiguiente;
    Vector3 centroPrevio; float radioPrevio;
    int eventos;
    float tGas;

    float Escala => Modo.Resurgimiento ? 0.7f : 1;

    void PrepararZona()
    {
        RadioZona = 480; CentroZona = Vector3.Zero;
        Fase = 0;
        SiguienteCirculo();
        TiempoZona = Datos.Fases[0].Espera * Escala;
    }

    void SiguienteCirculo()
    {
        RadioSiguiente = Datos.Fases[Fase].Radio;
        float libre = MathF.Max(0, MathF.Min(RadioZona - RadioSiguiente, 200));
        Vector3 c = CentroZona;
        for (int i = 0; i < 20; i++)
        {
            float g = R(0, MathF.Tau), d = MathF.Sqrt(R(0, 1)) * libre * 0.85f;
            c = CentroZona + new Vector3(MathF.Cos(g) * d, 0, MathF.Sin(g) * d);
            if (MathF.Abs(c.X) < Datos.Lado - 40 && MathF.Abs(c.Z) < Datos.Lado - 40) break;
        }
        c.X = Math.Clamp(c.X, -Datos.Lado + 30, Datos.Lado - 30); c.Z = Math.Clamp(c.Z, -Datos.Lado + 30, Datos.Lado - 30);
        CentroSiguiente = c;
    }

    public bool FueraDeZona(Vector3 p) => Vector2.Distance(new(p.X, p.Z), new(CentroZona.X, CentroZona.Z)) > RadioZona;

    void ActualizarZona(float dt)
    {
        ActualizarDuelo(dt);
        Uav -= dt;
        if (Entrenamiento) return;
        TiempoZona -= dt;
        if (Fase < Datos.Fases.Length)
        {
            var f = Datos.Fases[Fase];
            if (!Cerrando && TiempoZona <= 0)
            {
                Cerrando = true; TiempoZona = f.Cierre * Escala;
                centroPrevio = CentroZona; radioPrevio = RadioZona;
                Avisar("LA ZONA SE CIERRA", $"Círculo {Fase + 1} de {Datos.Fases.Length}", 3);
                Audio.Sfx("alarma", 0.6f);
            }
            else if (Cerrando)
            {
                float k = Math.Clamp(1 - TiempoZona / (f.Cierre * Escala), 0, 1);
                CentroZona = Vector3.Lerp(centroPrevio, CentroSiguiente, k);
                RadioZona = float.Lerp(radioPrevio, RadioSiguiente, k);
                if (TiempoZona <= 0)
                {
                    Cerrando = false; Fase++;
                    if (Fase < Datos.Fases.Length)
                    {
                        SiguienteCirculo(); TiempoZona = Datos.Fases[Fase].Espera * Escala;
                        Avisar("NUEVO CÍRCULO", "Mira el mapa (M)", 3);
                    }
                }
            }
        }

        tGas -= dt;
        if (tGas > 0) return;
        tGas = 0.5f;
        float dano = Datos.Fases[Math.Clamp(Cerrando ? Fase : Fase - 1, 0, Datos.Fases.Length - 1)].Dano;
        foreach (var a in Actores.ToList())
            if (a.Vivo && a.Estado is Estado.Activo or Estado.Derribado && !a.EnGulag && FueraDeZona(a.Pos))
            {
                if (a.Veh != null) { a.Vida -= dano * 0.5f; a.SinDano = 0; if (a.Vida <= 0) { Bajarse(a); a.Vida = 0.01f; Caer(a, null, "Zona"); } }
                else Danar(a, dano * 0.5f, null, "Zona", silencioso: true);
                if (a.Humano) Audio.Sfx("vacio", 0.4f);
            }
        if (Jefe is { Vivo: true } && FueraDeZona(Jefe.Pos)) Jefe.Vida -= Jefe.VidaMax * 0.02f;
    }

    // ------------------------------------------------------------- eventos de partida
    void ActualizarEventos(float dt)
    {
        foreach (var c in Cofres)
            if (c.Caida > 0)
            {
                c.Caida -= dt * 7;
                c.Pos.Y = MathF.Max(0, c.Caida);
                if (c.Caida <= 0) { c.Pos.Y = Mapa.Piso(c.Pos + new Vector3(0, 50, 0), 1, 0); Sonar("explosion", c.Pos, 0.6f, 120); }
            }
        for (int i = Peligros.Count - 1; i >= 0; i--)
        {
            var p = Peligros[i];
            p.Tiempo -= dt;
            if (p.Tiempo > 0) continue;
            Explotar(p.Pos + new Vector3(0, 0.6f, 0), p.Radio, p.Dano, p.Dueno, p.Aereo ? "Ataque aéreo" : Jefe?.Nombre ?? "Jefe");
            Peligros.RemoveAt(i);
        }
        if (Entrenamiento) return;
        if (eventos == 0 && Tiempo > 35) { eventos++; Boveda(); }
        if (eventos == 1 && Fase >= 1) { eventos++; Suministro(); }
        if (eventos == 2 && Fase >= 2) { eventos++; AparecerJefe(); }
        if (eventos == 3 && Fase >= 3) { eventos++; Suministro(); Suministro(); }
    }

    void Boveda()
    {
        var p = new Vector3(-24, 0, 22);
        for (int i = 0; i < 20 && Mapa.Choca(p, 2, 3, 0.1f); i++) p += new Vector3(-3, 0, 1);
        Cofres.Add(new Cofre { Pos = p, Dorado = true, Boveda = true });
        // la llave aparece cerca de la Refineria o las Ruinas
        var zona = Datos.Regiones[Azar.Next(2) == 0 ? 2 : 3].Centro;
        var q = zona + new Vector3(R(-25, 25), 0, R(-25, 25));
        for (int i = 0; i < 30 && Mapa.Choca(q, 1, 2, 0.1f); i++) q += new Vector3(2, 0, 1);
        Soltar(q, ClaseBotin.Llave, 0, 1, Rareza.Legendario);
    }

    public void Suministro()
    {
        var p = CentroSiguiente + new Vector3(R(-1, 1), 0, R(-1, 1)) * MathF.Max(5, RadioSiguiente * 0.55f);
        p.X = Math.Clamp(p.X, -Datos.Lado + 8, Datos.Lado - 8); p.Z = Math.Clamp(p.Z, -Datos.Lado + 8, Datos.Lado - 8);
        for (int i = 0; i < 30 && Mapa.Choca(p, 1.5f, 60, 0.1f); i++) p += new Vector3(R(-6, 6), 0, R(-6, 6));
        p.Y = 90;
        Cofres.Add(new Cofre { Pos = p, Dorado = true, Boveda = false, Caida = 90 });
        Avisar("SUMINISTRO EN CAMINO", "Columna de humo roja", 3);
        Audio.Sfx("radio", 1);
    }

    public void AtaqueAereo(Actor a)
    {
        var o = a.Ojo; var d = a.Frente;
        float dist = Mapa.Rayo(o, d, 120);
        var centro = o + d * dist; centro.Y = 0;
        for (int i = 0; i < 9; i++)
        {
            var p = centro + new Vector3(R(-12, 12), 0, R(-12, 12));
            Peligros.Add(new Peligro { Pos = p, Radio = 6, Tiempo = 2 + i * 0.25f, Max = 2 + i * 0.25f, Dano = 75, Dueno = a, Aereo = true });
        }
        Sonar("alarma", centro, 1, 150);
    }

    // ------------------------------------------------------------- jefe neutral (enemigos del juego original)
    void AparecerJefe()
    {
        var (nombre, forma, vida, radio, alto, color) = Azar.Next(3) switch
        {
            0 => ("El Coloso", Forma.Coloso, 2200f, 3.2f, 9f, new Color(130, 90, 80, 255)),
            1 => ("Escorpión", Forma.Escorpion, 1900f, 3.4f, 4.5f, new Color(170, 110, 50, 255)),
            _ => ("Hidra", Forma.Hidra, 2000f, 3.0f, 7f, new Color(80, 140, 100, 255)),
        };
        var p = CentroSiguiente + new Vector3(R(-30, 30), 0, R(-30, 30));
        for (int i = 0; i < 60 && Mapa.Choca(p, radio, alto, 1.5f); i++) p += new Vector3(R(-6, 6), 0, R(-6, 6));
        Jefe = new Jefe { Nombre = nombre, Forma = forma, Pos = p, Hogar = p, Vida = vida, VidaMax = vida, Radio = radio, Altura = alto, Color = color };
        Avisar($"JEFE EN LA ISLA: {nombre.ToUpper()}", "Derrótalo para conseguir botín legendario", 5);
        Audio.Sfx("alarma", 1);
    }

    void ActualizarJefe(float dt)
    {
        var j = Jefe;
        if (j is not { Vivo: true }) return;
        j.Destello = MathF.Max(0, j.Destello - dt); j.Cadencia -= dt; j.Ataque -= dt;
        Actor obj = null; float md = 55 * 55;
        foreach (var a in Actores)
            if (a.EnPie && !a.EnGulag && (a.Clase != 3 || a.Tactica <= 0))
            {
                float d = Vector3.DistanceSquared(a.Pos, j.Pos);
                if (d < md) { md = d; obj = a; }
            }
        if (obj == null) return;
        var v = obj.Pos - j.Pos; v.Y = 0;
        j.Yaw = MathF.Atan2(v.X, v.Z);
        if (v.Length() > 14 && Vector3.Distance(j.Pos, j.Hogar) < 45 || Vector3.Distance(j.Pos, j.Hogar) > 45)
        {
            var dir = Vector3.Normalize(Vector3.Distance(j.Pos, j.Hogar) > 45 ? j.Hogar - j.Pos : v);
            var p = j.Pos + new Vector3(dir.X, 0, dir.Z) * 4.5f * dt;
            if (!Mapa.Choca(p, j.Radio * 0.6f, j.Altura, 2.5f)) { j.Pos = p; j.Anim += dt * 2.5f; }
        }
        if (j.Cadencia <= 0)
        {
            j.Cadencia = 0.28f;
            var o = j.Pos + new Vector3(0, j.Altura * 0.65f, 0);
            var d = Vector3.Normalize(obj.Centro - o + new Vector3(R(-2, 2), R(-1, 1), R(-2, 2)));
            Proyectiles.Add(new Proyectil { Pos = o + d * j.Radio, Vel = d * 70, Dano = 7, Arma = j.Nombre, Color = new Color(255, 100, 40, 255) });
            Sonar("canon", j.Pos, 0.4f, 100);
        }
        if (j.Ataque <= 0)
        {
            j.Ataque = 4.5f;
            for (int i = 0; i < 3; i++)
                Peligros.Add(new Peligro { Pos = new(obj.Pos.X + (i == 0 ? 0 : R(-9, 9)), 0, obj.Pos.Z + (i == 0 ? 0 : R(-9, 9))), Radio = 5, Tiempo = 1.5f, Max = 1.5f, Dano = 45 });
        }
    }

    public void DanarJefe(float d, Actor autor)
    {
        var j = Jefe;
        if (j is not { Vivo: true }) return;
        j.Vida -= d; j.Destello = 0.05f;
        if (autor != null)
        {
            autor.Dano += d;
            autor.Titan = MathF.Min(1, autor.Titan + d / 3000);
            if (autor.Humano)
            {
                MarcaImpacto = 0.15f; Audio.Sfx("impacto", 0.4f);
                if (G.NumerosDano) Numeros.Add(new NumeroDano { Pos = j.Centro + new Vector3(R(-2, 2), R(0, 2), R(-2, 2)), Valor = (int)MathF.Ceiling(d) });
            }
        }
        if (j.Vida > 0) return;
        Noticia($"{autor?.Nombre ?? "La zona"} derrotó a {j.Nombre}", new Color(255, 190, 60, 255));
        Chispas(j.Centro, new Color(255, 170, 50, 255), 60, 14, 0.8f);
        Sonar("explosion", j.Pos, 1, 200);
        var centro = j.Pos; centro.Y = Mapa.Piso(j.Pos, 1);
        for (int i = 0; i < 3; i++) SoltarArmaConMunicion(Junto(centro, i * 2), CrearArma(Rareza.Legendario));
        Soltar(Junto(centro, 6), ClaseBotin.Escudo, 3, 1, Rareza.Legendario);
        Soltar(Junto(centro, 7), ClaseBotin.Cura, 4, 1, Rareza.Legendario);
        Soltar(Junto(centro, 8), ClaseBotin.Dinero, 0, 5000, Rareza.Epico);
        if (autor != null) autor.Titan = 1;
    }

    // ------------------------------------------------------------- contratos
    public static string NombreContrato(TipoContrato t) => t switch { TipoContrato.Caza => "caza", TipoContrato.Reconocimiento => "reconocimiento", _ => "saqueo" };

    public Contrato MiContrato => Contratos.FirstOrDefault(c => c.Equipo == Yo.Equipo);

    public void AceptarContrato(Actor a, Contrato c)
    {
        c.Libre = false; c.Equipo = a.Equipo; c.Progreso = 0; c.Captura = 0;
        c.Tiempo = c.Tipo == TipoContrato.Saqueo ? 90 : 120;
        if (c.Tipo == TipoContrato.Caza)
        {
            var presa = Actores.Where(o => o.Vivo && o.Equipo != a.Equipo && !o.Neutral && !o.EnGulag && o.Estado != Estado.Avion)
                .OrderBy(o => Vector3.DistanceSquared(o.Pos, a.Pos)).FirstOrDefault();
            if (presa == null) { c.Equipo = -1; c.Libre = true; return; }
            c.Objetivo = presa.Id;
        }
        else if (c.Tipo == TipoContrato.Reconocimiento)
        {
            var p = c.Pos;
            for (int i = 0; i < 30; i++)
            {
                p = c.Pos + new Vector3(R(-70, 70), 0, R(-70, 70));
                if (MathF.Abs(p.X) < Datos.Lado - 10 && MathF.Abs(p.Z) < Datos.Lado - 10 && !Mapa.Choca(p, 2, 3, 0.1f)) break;
            }
            c.Pos = p;
        }
        if (a.Equipo == Yo.Equipo)
        {
            Avisar($"CONTRATO DE {NombreContrato(c.Tipo).ToUpper()}", c.Tipo switch { TipoContrato.Caza => "Elimina al objetivo marcado", TipoContrato.Reconocimiento => "Captura la bandera amarilla", _ => "Abre 3 cofres" }, 4);
            Audio.Sfx("radio", 1);
        }
    }

    void Cumplir(Contrato c)
    {
        foreach (var a in Actores)
            if (a.Equipo == c.Equipo && a.Vivo) { a.Dinero += 2000; a.Titan = MathF.Min(1, a.Titan + 0.2f); }
        if (c.Equipo == Yo.Equipo)
        {
            ContratosHechos++;
            Progreso.Sumar(G, 5, 1);
            Avisar("CONTRATO COMPLETADO", "+$2000 para tu equipo", 3);
            Audio.Sfx("subir", 1);
        }
        Contratos.Remove(c);
    }

    void ContratoCofre(Actor a)
    {
        var c = Contratos.FirstOrDefault(c => c.Equipo == a.Equipo && c.Tipo == TipoContrato.Saqueo);
        if (c != null && ++c.Progreso >= 3) Cumplir(c);
    }

    void ResolverContratos(Actor victima, Actor atacante)
    {
        foreach (var c in Contratos.Where(c => c.Tipo == TipoContrato.Caza && c.Objetivo == victima.Id && c.Equipo >= 0).ToList())
            if (atacante != null && atacante.Equipo == c.Equipo) Cumplir(c);
            else Contratos.Remove(c);
    }

    void ActualizarContratos(float dt)
    {
        foreach (var c in Contratos.Where(c => c.Equipo >= 0).ToList())
        {
            c.Tiempo -= dt;
            if (c.Tipo == TipoContrato.Reconocimiento && Actores.Any(a => a.Equipo == c.Equipo && a.EnPie && Vector3.Distance(a.Pos, c.Pos) < 7))
            {
                c.Captura += dt;
                if (c.Captura >= 8)
                {
                    if (c.Equipo == Yo.Equipo) SiguienteRevelado = true;
                    Cumplir(c);
                    continue;
                }
            }
            if (c.Tiempo <= 0 || !Actores.Any(a => a.Equipo == c.Equipo && a.Vivo))
            {
                if (c.Equipo == Yo.Equipo) Avisar("CONTRATO FALLIDO", "", 2);
                Contratos.Remove(c);
            }
        }
    }

    public bool SiguienteRevelado;       // el reconocimiento muestra el circulo que viene despues
    public float RadioRevelado => Fase + 1 < Datos.Fases.Length ? Datos.Fases[Fase + 1].Radio : 0;

    // ------------------------------------------------------------- final
    public int JugadoresVivos => Actores.Count(a => !a.Neutral && a.Estado != Estado.Eliminado && (a.Vivo || a.Estado == Estado.Muerto && a.Reaparicion > 0));
    public int EquiposVivos => Actores.Where(a => !a.Neutral && a.Estado != Estado.Eliminado).Select(a => a.Equipo).Distinct().Count();

    void ComprobarFin()
    {
        if (Fin != FinPartida.Jugando) return;
        var vivos = Actores.Where(a => !a.Neutral && a.Estado != Estado.Eliminado).Select(a => a.Equipo).Distinct().ToList();
        if (!vivos.Contains(Yo.Equipo)) Terminar(FinPartida.Derrota, vivos.Count + 1);
        else if (vivos.Count == 1) Terminar(FinPartida.Victoria, 1);
    }

    void Terminar(FinPartida f, int puesto)
    {
        Fin = f; Puesto = puesto;
        TiempoFin = 0;
        var yo = Yo;
        XpGanada = 150 + yo.Bajas * 120 + yo.Asistencias * 60 + (int)(yo.Dano * 0.3f) + (int)(Tiempo * 0.8f) + Math.Max(0, EquiposTotales - puesto) * 12 + ContratosHechos * 150 + (f == FinPartida.Victoria ? 1200 : 0);
        CreditosGanados = 40 + yo.Bajas * 25 + ContratosHechos * 40 + (f == FinPartida.Victoria ? 400 : puesto <= 5 ? 120 : 0);
        G.Xp += XpGanada; G.Creditos += CreditosGanados;
        G.Partidas++; G.Bajas += yo.Bajas; G.Muertes += yo.Muertes; G.DanoTotal += yo.Dano;
        G.MejorBajas = Math.Max(G.MejorBajas, yo.Bajas);
        if (f == FinPartida.Victoria) { G.Victorias++; G.Nucleos += 40; }
        if (puesto <= 5) { G.Top5++; Progreso.Sumar(G, 4, 1); }
        Progreso.Sumar(G, 3, 1);
        Progreso.Sumar(G, 1, (int)yo.Dano);
        if (Modo.Clasificatoria)
        {
            float pos = 1 - (puesto - 1f) / Math.Max(1, EquiposTotales - 1);
            RangoGanado = (int)(pos * pos * 120) - 35 - G.Rango / 200 + Math.Min(8, yo.Bajas + yo.Asistencias / 2) * 8;
            RangoGanado = Math.Max(RangoGanado, -G.Rango);
            G.Rango += RangoGanado;
        }
        Mechas.FinDePartida(G, puesto <= 5);
        Audio.Sfx(f == FinPartida.Victoria ? "victoria" : "alarma", 1);
    }

    // ------------------------------------------------------------- campo de tiro
    public readonly List<Actor> Dianas = new();
    void PrepararEntrenamiento()
    {
        AvionT = 2;
        Yo.Estado = Estado.Activo; Yo.Pos = new(0, 0, -30); Yo.NivelEscudo = 3; Yo.Escudo = 100; Yo.Titan = 1; Yo.Dinero = 99999;
        DarArma(Yo, new ArmaInst(Datos.ArmasPie["fusil"], Rareza.Epico));
        DarArma(Yo, new ArmaInst(Datos.ArmasPie["sniper"], Rareza.Legendario));
        Yo.Ranura = 0;
        for (int i = 0; i < 6; i++) Yo.Balas[i] = Datos.MaxMunicion[i];
        for (int i = 0; i < 5; i++) Yo.Curas[i] = Datos.MaxCura[i];
        for (int i = 0; i < 4; i++) Yo.Granadas[i] = Datos.MaxGranada;
        int n = 0;
        foreach (var d in Datos.ListaArmas)
        {
            var p = new Vector3(-18 + n * 3, 0, -22);
            Botines.Add(new Botin { Pos = Mapa.Choca(p, 0.3f, 1, 0.2f) ? Junto(p, n) : p, Clase = ClaseBotin.Arma, Arma = new ArmaInst(d, (Rareza)(n % 5)), Rareza = (Rareza)(n % 5) });
            n++;
        }
        for (int i = 0; i < 4; i++)
        {
            var def = Datos.Vehiculos[i];
            Vehiculos.Add(new Vehiculo { Def = def, Pos = new(-20 + i * 13, 0, -48), Vida = def.Vida, VidaMax = def.Vida });
        }
        // dianas fijas a distintas distancias
        for (int i = 0; i < 8; i++)
        {
            var p = new Vector3(i % 2 == 0 ? -3 : 3, 0, -18 + i * 9);
            var t = new Actor { Id = 100 + i, Equipo = 100 + i, Nombre = $"Diana {(int)Vector3.Distance(p, Yo.Pos)} m", Neutral = true, Estado = Estado.Activo, Pos = p, Yaw = MathF.PI, Clase = i % 6, Escudo = 75, NivelEscudo = 2 };
            Actores.Add(t); Dianas.Add(t);
        }
    }
}
