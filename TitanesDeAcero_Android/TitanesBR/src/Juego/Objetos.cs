using System.Numerics;
using Raylib_cs;

namespace Titanes;

public enum AccionUsar { Nada, Botin, Cofre, Vehiculo, Reanimar, Tienda, Baliza, Contrato, Tirolina }

public partial class Partida
{
    static readonly string[] armasComunes = { "pistola", "pistola", "magnum", "smg", "smg", "fusil", "fusil", "rafaga", "escopeta", "escopeta", "lmg", "dmr", "plasma" };
    static readonly string[] armasRaras = { "fusil", "rafaga", "smg", "escopeta", "lmg", "dmr", "sniper", "plasma", "lanzagranadas", "cohete", "riel", "magnum" };

    Rareza SortearRareza(int suerte)
    {
        int n = Azar.Next(100) + suerte;
        return n < 46 ? Rareza.Comun : n < 74 ? Rareza.PocoComun : n < 91 ? Rareza.Raro : n < 110 ? Rareza.Epico : Rareza.Legendario;
    }

    public Botin Soltar(Vector3 pos, ClaseBotin clase, int indice = 0, int cantidad = 1, Rareza r = Rareza.Comun)
    {
        var b = new Botin { Pos = pos, Clase = clase, Indice = indice, Cantidad = cantidad, Rareza = r };
        Botines.Add(b);
        return b;
    }

    void SoltarArmaConMunicion(Vector3 pos, ArmaInst w)
    {
        Botines.Add(new Botin { Pos = pos, Clase = ClaseBotin.Arma, Arma = w, Rareza = w.Rareza });
        int m = (int)w.Def.Municion;
        Soltar(pos + new Vector3(0.9f, 0, 0), ClaseBotin.Municion, m, Datos.PaqueteMunicion[m]);
    }

    public ArmaInst CrearArma(Rareza r, string id = null)
    {
        var lista = r >= Rareza.Raro ? armasRaras : armasComunes;
        var w = new ArmaInst(Datos.ArmasPie[id ?? lista[Azar.Next(lista.Length)]], r);
        for (int i = 0; i < 4; i++) if (Azar.Next(100) < ((int)r - 1) * 18) w.Acc[i] = true;
        w.Balas = w.Cargador;
        return w;
    }

    /// Un objeto aleatorio en el suelo.
    void SoltarAlAzar(Vector3 p, bool bueno, int suerte = 0)
    {
        int n = Azar.Next(100);
        if (bueno) suerte += 20;
        if (n < 34) SoltarArmaConMunicion(p, CrearArma(SortearRareza(suerte)));
        else if (n < 46) { int m = Azar.Next(6); Soltar(p, ClaseBotin.Municion, m, Datos.PaqueteMunicion[m]); }
        else if (n < 66) { int c = Azar.Next(100) switch { < 40 => 0, < 52 => 1, < 82 => 2, < 96 => 3, _ => 4 }; Soltar(p, ClaseBotin.Cura, c, c is 0 or 2 ? 2 : 1, c == 4 ? Rareza.Legendario : c is 1 or 3 ? Rareza.Raro : Rareza.Comun); }
        else if (n < 74) Soltar(p, ClaseBotin.Granada, Azar.Next(4), 1, Rareza.PocoComun);
        else if (n < 80) { var r = SortearRareza(suerte); int nivel = Math.Clamp((int)r, 1, 3); Soltar(p, ClaseBotin.Escudo, nivel, 1, (Rareza)(nivel + 1)); }
        else if (n < 85) { int nivel = Math.Clamp((int)SortearRareza(suerte), 1, 3); Soltar(p, ClaseBotin.Casco, nivel, 1, (Rareza)nivel); }
        else if (n < 90) { int nivel = Math.Clamp((int)SortearRareza(suerte), 1, 3); Soltar(p, ClaseBotin.Mochila, nivel, 1, (Rareza)nivel); }
        else if (n < 95) Soltar(p, ClaseBotin.Acc, Azar.Next(4), 1, Rareza.Raro);
        else if (n < 99 || !bueno) Soltar(p, ClaseBotin.Dinero, 0, 300 + Azar.Next(8) * 100, Rareza.PocoComun);
        else Soltar(p, ClaseBotin.AutoReanimar, 0, 1, Rareza.Epico);
    }

    public void AbrirCofre(Cofre c, Actor a)
    {
        if (c.Abierto) return;
        c.Abierto = true;
        a.Cofres++;
        if (a.Humano) Progreso.Sumar(G, 2, 1);
        Sonar("cofre", c.Pos, 1, 50);
        int suerte = c.Dorado ? 45 : 12;
        var piso = c.Pos;
        Vector3 En(int i) => Junto(piso, i);
        SoltarArmaConMunicion(En(0), CrearArma(SortearRareza(suerte)));
        for (int i = 1; i < (c.Dorado ? 6 : 4); i++) SoltarAlAzar(En(i), true, suerte);
        Soltar(En(6), ClaseBotin.Cura, 2, 2);
        Soltar(En(7), ClaseBotin.Dinero, 0, c.Dorado ? 2000 : 600, Rareza.PocoComun);
        if (c.Boveda)
        {
            SoltarArmaConMunicion(En(3), CrearArma(Rareza.Legendario));
            Soltar(En(5), ClaseBotin.Escudo, 3, 1, Rareza.Legendario);
        }
        Chispas(c.Pos + new Vector3(0, 1, 0), Datos.ColorRareza[c.Dorado ? 4 : 2], 16, 5);
        ContratoCofre(a);
    }

    /// Posicion libre alrededor de un punto, para esparcir botin.
    Vector3 Junto(Vector3 centro, int i)
    {
        for (int k = 0; k < 8; k++)
        {
            float g = (i * 0.79f + k * 0.8f) * 1.3f, r = 1.4f + i % 3 * 0.45f;
            var p = centro + new Vector3(MathF.Cos(g) * r, 0, MathF.Sin(g) * r);
            if (!Mapa.Choca(p, 0.3f, 1, 0.3f)) return p;
        }
        return centro;
    }

    public void SoltarTodo(Actor a)
    {
        if (a.Neutral) return;
        int i = 0;
        var centro = a.Pos; centro.Y = Mapa.Piso(a.Pos, 0.4f);
        foreach (var w in a.Armas) if (w != null) Botines.Add(new Botin { Pos = Junto(centro, i++), Clase = ClaseBotin.Arma, Arma = w, Rareza = w.Rareza });
        for (int m = 0; m < 6; m++) if (a.Balas[m] > 0) Soltar(Junto(centro, i++), ClaseBotin.Municion, m, a.Balas[m]);
        for (int c = 0; c < 5; c++) if (a.Curas[c] > 0) Soltar(Junto(centro, i++), ClaseBotin.Cura, c, a.Curas[c]);
        for (int g = 0; g < 4; g++) if (a.Granadas[g] > 0) Soltar(Junto(centro, i++), ClaseBotin.Granada, g, a.Granadas[g], Rareza.PocoComun);
        if (a.NivelEscudo > 1) Soltar(Junto(centro, i++), ClaseBotin.Escudo, a.NivelEscudo, 1, (Rareza)Math.Min(4, a.NivelEscudo));
        if (a.Casco > 0) Soltar(Junto(centro, i++), ClaseBotin.Casco, a.Casco, 1, (Rareza)a.Casco);
        if (a.Mochila > 0) Soltar(Junto(centro, i++), ClaseBotin.Mochila, a.Mochila, 1, (Rareza)a.Mochila);
        if (a.Dinero > 0) Soltar(Junto(centro, i++), ClaseBotin.Dinero, 0, a.Dinero, Rareza.PocoComun);
        if (a.Llave) Soltar(Junto(centro, i++), ClaseBotin.Llave, 0, 1, Rareza.Legendario);
        a.Armas[0] = a.Armas[1] = null;
        Array.Clear(a.Balas); Array.Clear(a.Curas); Array.Clear(a.Granadas);
        a.NivelEscudo = 1; a.Casco = 0; a.Mochila = 0; a.Dinero = 0; a.Llave = false; a.AutoReanimar = false; a.Evo = 0;
    }

    void DarArma(Actor a, ArmaInst w)
    {
        int r = a.Armas[0] == null ? 0 : a.Armas[1] == null ? 1 : a.Ranura;
        if (a.Armas[r] != null) SoltarArmaDe(a, r);
        a.Armas[r] = w; a.Ranura = r; a.Recargando = 0; a.CambioArma = 0.35f;
    }

    void SoltarArmaDe(Actor a, int r)
    {
        var w = a.Armas[r];
        if (w == null) return;
        var p = a.Pos; p.Y = Mapa.Piso(a.Pos, 0.4f);
        Botines.Add(new Botin { Pos = p, Clase = ClaseBotin.Arma, Arma = w, Rareza = w.Rareza, Descartada = a });
        a.Armas[r] = null;
    }

    public void SoltarArma(Actor a)
    {
        SoltarArmaDe(a, a.Ranura);
        if (a.Armas[1 - a.Ranura] != null) a.Ranura = 1 - a.Ranura;
    }

    public string NombreBotin(Botin b) => b.Clase switch
    {
        ClaseBotin.Arma => $"{b.Arma.Nombre} ({Datos.NombreRareza[(int)b.Arma.Rareza]})",
        ClaseBotin.Municion => $"Munición {Datos.NombreMunicion[b.Indice]} x{b.Cantidad}",
        ClaseBotin.Cura => $"{Datos.NombreCura[b.Indice]} x{b.Cantidad}",
        ClaseBotin.Granada => $"Granada {Datos.NombreGranada[b.Indice]} x{b.Cantidad}",
        ClaseBotin.Escudo => $"Núcleo de escudo nivel {b.Indice}",
        ClaseBotin.Casco => $"Casco nivel {b.Indice}",
        ClaseBotin.Mochila => $"Mochila nivel {b.Indice}",
        ClaseBotin.Acc => Datos.NombreAcc[b.Indice],
        ClaseBotin.Dinero => $"${b.Cantidad}",
        ClaseBotin.Llave => "Llave de la bóveda",
        ClaseBotin.Estandarte => $"Estandarte de {b.De.Nombre}",
        _ => "Kit de autorreanimación",
    };

    public int Maximo(Actor a, ClaseBotin c, int i) => c switch
    {
        ClaseBotin.Municion => (int)(Datos.MaxMunicion[i] * (1 + 0.25f * a.Mochila)),
        ClaseBotin.Cura => Datos.MaxCura[i] + (i == 4 ? 0 : a.Mochila),
        ClaseBotin.Granada => Datos.MaxGranada + (a.Mochila >= 2 ? 1 : 0),
        _ => 1,
    };

    /// Mejora o rellena algo para este actor: se recoge solo al pasar por encima.
    public bool Util(Actor a, Botin b) => b.Clase switch
    {
        ClaseBotin.Municion => a.Balas[b.Indice] < Maximo(a, b.Clase, b.Indice),
        ClaseBotin.Cura => a.Curas[b.Indice] < Maximo(a, b.Clase, b.Indice),
        ClaseBotin.Granada => a.Granadas[b.Indice] < Maximo(a, b.Clase, b.Indice),
        ClaseBotin.Escudo => b.Indice > a.NivelEscudo,
        ClaseBotin.Casco => b.Indice > a.Casco,
        ClaseBotin.Mochila => b.Indice > a.Mochila,
        ClaseBotin.Acc => a.Armas.Any(w => w != null && !w.Acc[b.Indice]),
        ClaseBotin.AutoReanimar => !a.AutoReanimar,
        ClaseBotin.Arma => a.Armas[0] == null || a.Armas[1] == null,
        _ => true,
    };

    public bool Recoger(Actor a, Botin b)
    {
        if (b.Tomado) return false;
        if (b.Clase != ClaseBotin.Arma && b.Clase != ClaseBotin.Estandarte && !Util(a, b)) return false;
        switch (b.Clase)
        {
            case ClaseBotin.Arma:
                if (a.Armas.Any(w => w != null && w.Def == b.Arma.Def && w.Rareza >= b.Arma.Rareza) && (a.Armas[0] == null || a.Armas[1] == null)) return false;
                DarArma(a, b.Arma);
                break;
            case ClaseBotin.Municion: Sumar(a.Balas); break;
            case ClaseBotin.Cura: Sumar(a.Curas); if (a.Curas.Count(x => x > 0) == 1) a.CuraSel = b.Indice; break;
            case ClaseBotin.Granada: Sumar(a.Granadas); if (a.Granadas[a.GranadaSel] == 0) a.GranadaSel = b.Indice; break;
            case ClaseBotin.Escudo:
                a.NivelEscudo = b.Indice; a.Evo = 0; a.Escudo = a.EscudoMax; break;
            case ClaseBotin.Casco: a.Casco = b.Indice; break;
            case ClaseBotin.Mochila: a.Mochila = b.Indice; break;
            case ClaseBotin.Acc:
                var arma = a.Arma != null && !a.Arma.Acc[b.Indice] ? a.Arma : a.Armas.First(w => w != null && !w.Acc[b.Indice]);
                arma.Acc[b.Indice] = true;
                break;
            case ClaseBotin.Dinero: a.Dinero += b.Cantidad; break;
            case ClaseBotin.Llave: a.Llave = true; break;
            case ClaseBotin.AutoReanimar: a.AutoReanimar = true; break;
            case ClaseBotin.Estandarte:
                if (b.De.Equipo != a.Equipo) return false;
                b.De.EstandarteTomado = true;
                if (a.Humano) Avisar($"ESTANDARTE DE {b.De.Nombre.ToUpper()}", "Llévalo a una baliza o una tienda", 4);
                break;
        }
        if (b.Cantidad > 0 || b.Clase is ClaseBotin.Arma) { b.Tomado = true; Botines.Remove(b); }
        if (a.Humano) Audio.Sfx("recoger", 0.55f);
        return true;

        void Sumar(int[] bolsa)
        {
            int hueco = Maximo(a, b.Clase, b.Indice) - bolsa[b.Indice];
            int n = Math.Min(hueco, b.Cantidad);
            bolsa[b.Indice] += n;
            b.Cantidad -= n;
        }
    }

    // ------------------------------------------------------------- curas
    public void SiguienteCura(Actor a) => a.CuraSel = Siguiente(a.Curas, a.CuraSel);

    bool Sirve(Actor a, int c) => a.Curas[c] > 0 && (c switch
    {
        0 or 1 => a.Vida < a.VidaMax,
        2 or 3 => a.Escudo < a.EscudoMax,
        _ => a.Vida < a.VidaMax || a.Escudo < a.EscudoMax,
    });

    /// La cura mas util ahora mismo, o -1.
    public int MejorCura(Actor a)
    {
        if (a.Escudo < a.EscudoMax - 10) { if (a.Escudo < a.EscudoMax * 0.4f && Sirve(a, 3)) return 3; if (Sirve(a, 2)) return 2; if (Sirve(a, 3)) return 3; }
        if (a.Vida < 75 && Sirve(a, 1)) return 1;
        if (a.Vida < a.VidaMax - 5 && Sirve(a, 0)) return 0;
        if (Sirve(a, 4) && a.Vida < 50) return 4;
        return -1;
    }

    public void EmpezarCura(Actor a)
    {
        if (a.CuraEnUso >= 0) return;
        int c = a.Humano && !Automatica && Sirve(a, a.CuraSel) ? a.CuraSel : MejorCura(a);
        if (c < 0) return;
        a.CuraEnUso = c; a.Usando = a.UsoTotal = Datos.TiempoCura[c]; a.Recargando = 0;
    }

    void ActualizarCura(Actor a, float dt)
    {
        if (a.CuraEnUso < 0) return;
        a.Usando -= dt;
        if (a.Usando > 0) return;
        int c = a.CuraEnUso;
        a.CuraEnUso = -1;
        if (a.Curas[c] <= 0) return;
        if (!Entrenamiento) a.Curas[c]--;
        switch (c)
        {
            case 0: a.Vida = MathF.Min(a.VidaMax, a.Vida + 25); break;
            case 1: a.Vida = a.VidaMax; break;
            case 2: a.Escudo = MathF.Min(a.EscudoMax, a.Escudo + 25); break;
            case 3: a.Escudo = a.EscudoMax; break;
            default: a.Vida = a.VidaMax; a.Escudo = a.EscudoMax; break;
        }
        if (a.Humano) Audio.Sfx("escudo", 0.5f);
    }

    // ------------------------------------------------------------- interaccion
    /// Lo que haria la tecla E ahora mismo.
    public (AccionUsar accion, object obj, string texto) Cercano(Actor a)
    {
        foreach (var o in Actores)
            if (o != a && o.Equipo == a.Equipo && o.Estado == Estado.Derribado && Vector3.Distance(o.Pos, a.Pos) < 2.6f)
                return (AccionUsar.Reanimar, o, $"Mantén E: reanimar a {o.Nombre}");
        foreach (var c in Cofres)
            if (!c.Abierto && c.Caida <= 0 && Vector3.Distance(c.Pos, a.Pos) < 2.8f)
                return (AccionUsar.Cofre, c, c.Boveda ? (a.Llave ? "E: abrir la bóveda" : "Bóveda cerrada: necesitas la llave") : c.Dorado ? "E: abrir cofre dorado" : "E: abrir cofre");
        foreach (var t in Mapa.Tiendas)
            if (Vector3.Distance(t, a.Pos) < 4) return (AccionUsar.Tienda, t, "E: tienda");
        foreach (var t in Mapa.Balizas)
            if (Vector3.Distance(t, a.Pos) < 4 && Actores.Any(o => o.Equipo == a.Equipo && o.Estado == Estado.Muerto && o.EstandarteTomado))
                return (AccionUsar.Baliza, t, "Mantén E: traer de vuelta a tu equipo");
        foreach (var c in Contratos)
            if (c.Libre && Vector3.Distance(c.Pos, a.Pos) < 3.5f && !Contratos.Any(o => o.Equipo == a.Equipo))
                return (AccionUsar.Contrato, c, $"E: contrato de {NombreContrato(c.Tipo)}");
        Vehiculo veh = null;
        foreach (var v in Vehiculos)
            if (v.Vivo && v.Ocupantes.Count < (v.EsTitan ? 1 : v.Def.Asientos) && Vector3.Distance(v.Pos, a.Pos) < v.Radio + 2.6f
                && (v.Conductor == null || v.Conductor.Equipo == a.Equipo) && (!v.EsTitan || v.Dueno == a)) { veh = v; break; }
        // el botin que se esta mirando tiene prioridad sobre el vehiculo
        Botin mejor = null; float md = 2.6f;
        var frente = new Vector3(MathF.Sin(a.Yaw), 0, MathF.Cos(a.Yaw));
        foreach (var b in Botines)
        {
            var v = b.Pos - a.Pos;
            if (MathF.Abs(v.Y) > 2 || v.LengthSquared() > 9) continue;
            float d = v.Length() - Vector3.Dot(v, frente) * 0.5f;
            if (d < md && (b.Clase == ClaseBotin.Arma || Util(a, b) || b.Clase == ClaseBotin.Estandarte && b.De.Equipo == a.Equipo)) { md = d; mejor = b; }
        }
        if (mejor != null) return (AccionUsar.Botin, mejor, $"E: {NombreBotin(mejor)}");
        if (veh != null) return (AccionUsar.Vehiculo, veh, $"E: subir a {(veh.EsTitan ? "tu Titán" : veh.Def.Nombre)}");
        foreach (var t in Mapa.Tirolinas)
        {
            if (Vector2.Distance(new(t.A.X, t.A.Z), new(a.Pos.X, a.Pos.Z)) < 3.5f && MathF.Abs(a.Pos.Y + 2 - t.A.Y) < 3) return (AccionUsar.Tirolina, t, "E: tirolina");
            if (Vector2.Distance(new(t.B.X, t.B.Z), new(a.Pos.X, a.Pos.Z)) < 2.5f && a.Pos.Y < 2) return (AccionUsar.Tirolina, t, "E: tirolina (subir)");
        }
        return (AccionUsar.Nada, null, "");
    }

    void Interactuar(Actor a, Mando m, float dt)
    {
        // recogida automatica de municion, curas y mejoras
        for (int i = Botines.Count - 1; i >= 0; i--)
        {
            if (i >= Botines.Count) continue;
            var b = Botines[i];
            if (MathF.Abs(b.Pos.X - a.Pos.X) > 1.6f || MathF.Abs(b.Pos.Z - a.Pos.Z) > 1.6f || MathF.Abs(b.Pos.Y - a.Pos.Y) > 1.8f) continue;
            if (b.Clase is ClaseBotin.Arma && (!a.Humano || b.Descartada == a)) continue;
            if (b.Clase == ClaseBotin.Arma && (a.Armas[0] != null && a.Armas[1] != null || a.Armas.Any(w => w?.Def == b.Arma.Def))) continue;
            if (b.Clase == ClaseBotin.Estandarte && b.De.Equipo != a.Equipo) continue;
            Recoger(a, b);
        }

        a.Reanimando = null;
        if (m.UsarMantenido)
        {
            var (ac, obj, _) = Cercano(a);
            if (ac == AccionUsar.Reanimar)
            {
                var o = (Actor)obj;
                a.Reanimando = o;
                o.Reanimacion += dt * (a.Clase == 0 ? 2 : 1);
                if (o.Reanimacion >= 5) { a.Reanimando = null; Levantar(o, a); }
                return;
            }
            if (ac == AccionUsar.Baliza)
            {
                a.Reanimacion += dt;
                if (a.Reanimacion > 4) { a.Reanimacion = 0; Recuperar(a, (Vector3)obj); }
                return;
            }
        }
        if (a.Estado == Estado.Activo) a.Reanimacion = 0;
        if (!m.Usar) return;
        var (accion, x, _2) = Cercano(a);
        switch (accion)
        {
            case AccionUsar.Cofre:
                var c = (Cofre)x;
                if (c.Boveda) { if (!a.Llave) return; a.Llave = false; }
                AbrirCofre(c, a);
                break;
            case AccionUsar.Botin: Recoger(a, (Botin)x); break;
            case AccionUsar.Vehiculo: Subirse(a, (Vehiculo)x); break;
            case AccionUsar.Contrato: AceptarContrato(a, (Contrato)x); break;
            case AccionUsar.Tirolina:
                var t = (Tirolina)x;
                bool arriba = a.Pos.Y > 6;
                var destino = arriba ? t.B : t.A;
                var v = destino - a.Pos; v.Y = 0;
                if (arriba) { a.Vel = Vector3.Normalize(v) * (v.Length() / 1.9f) + new Vector3(0, 6, 0); }
                else { a.Vel = v * 0.5f + new Vector3(0, MathF.Sqrt(2 * 26 * (t.A.Y + 3)), 0); }
                a.Estado = Estado.Caida; a.EnSuelo = false;
                Sonar("turbo", a.Pos, 0.8f, 40);
                break;
        }
    }

    public bool TiendaAbierta => Yo.Estado == Estado.Activo && Mapa.Tiendas.Any(t => Vector3.Distance(t, Yo.Pos) < 4);

    public static readonly (string Nombre, int Precio)[] Articulos =
    {
        ("Celdas de escudo x3", 900), ("Botiquín", 700), ("Recompra de compañero", 4000), ("Dron UAV (revela 20 s)", 2500),
        ("Ataque aéreo (donde miras)", 3000), ("Kit de autorreanimación", 2000), ("Caja de tu armamento", 5000), ("Carga de Titán completa", 6000),
    };

    public bool Comprar(Actor a, int i)
    {
        var (_, precio) = Articulos[i];
        if (a.Dinero < precio) return false;
        switch (i)
        {
            case 0: if (a.Curas[2] >= Maximo(a, ClaseBotin.Cura, 2)) return false; a.Curas[2] = Math.Min(Maximo(a, ClaseBotin.Cura, 2), a.Curas[2] + 3); break;
            case 1: if (a.Curas[1] >= Maximo(a, ClaseBotin.Cura, 1)) return false; a.Curas[1]++; break;
            case 2:
                var caido = Actores.FirstOrDefault(o => o.Equipo == a.Equipo && o.Estado == Estado.Muerto);
                if (caido == null) return false;
                Reaparecer(caido, a.Pos);
                a.Reanimados++; if (a.Humano) Progreso.Sumar(G, 6, 1);
                break;
            case 3: Uav = 20; UavEquipo = a.Equipo; Sonar("radio", a.Pos, 1); break;
            case 4: AtaqueAereo(a); break;
            case 5: if (a.AutoReanimar) return false; a.AutoReanimar = true; break;
            case 6:
                foreach (var id in new[] { G.CajaPrincipal, G.CajaSecundaria })
                {
                    var w = new ArmaInst(Datos.ArmasPie[a.Humano ? id : id == G.CajaPrincipal ? "fusil" : "sniper"], Rareza.Epico);
                    w.Acc[0] = w.Acc[1] = w.Acc[2] = true; w.Balas = w.Cargador;
                    DarArma(a, w);
                    int m = (int)w.Def.Municion;
                    a.Balas[m] = Math.Max(a.Balas[m], Datos.MaxMunicion[m] / 2);
                }
                break;
            case 7: if (a.Titan >= 1) return false; a.Titan = 1; break;
        }
        a.Dinero -= precio;
        if (a.Humano) Audio.Sfx("recoger", 1);
        return true;
    }

    void Recuperar(Actor a, Vector3 baliza)
    {
        foreach (var o in Actores.Where(o => o.Equipo == a.Equipo && o.Estado == Estado.Muerto && o.EstandarteTomado).ToList())
        {
            Reaparecer(o, baliza);
            a.Reanimados++;
            if (a.Humano) Progreso.Sumar(G, 6, 1);
        }
        Sonar("escudo", baliza, 1);
    }
}
