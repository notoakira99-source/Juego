using System.Numerics;
using Raylib_cs;

namespace Titanes;

/// Interfaz en partida, minimapa y mapa completo (lienzo de 640x360).
public static class Hud
{
    const int W = Escena.W, H = Escena.H;
    public static readonly Color Blanco = Color.White, Sombra = new(0, 0, 0, 180), Cian = new(110, 240, 255, 255),
        Amarillo = new(255, 215, 90, 255), Rojo = new(255, 80, 70, 255), Verde = new(110, 230, 120, 255), Gris = new(165, 170, 190, 255), Panel = new(10, 14, 26, 190);

    public static void Texto(string s, int x, int y, Color c, int tam = 10)
    {
        Raylib.DrawText(s, x + 1, y + 1, tam, Sombra);
        Raylib.DrawText(s, x, y, tam, c);
    }
    public static int Ancho(string s, int tam = 10) => Raylib.MeasureText(s, tam);
    public static void Centrado(string s, int y, Color c, int tam = 10) => Texto(s, (W - Ancho(s, tam)) / 2, y, c, tam);
    static void Derecha(string s, int x, int y, Color c, int tam = 10) => Texto(s, x - Ancho(s, tam), y, c, tam);
    static void Barra(int x, int y, int w, int h, float k, Color c)
    {
        Raylib.DrawRectangle(x, y, w, h, Panel);
        Raylib.DrawRectangle(x, y, (int)(w * Math.Clamp(k, 0, 1)), h, c);
    }

    // ------------------------------------------------------------- mapa
    static Texture2D mapaTex;
    static Mapa mapaDe;
    const int TamMapa = 660;

    static void PrepararMapa(Mapa m)
    {
        if (mapaDe == m) return;
        if (mapaDe != null) Raylib.UnloadTexture(mapaTex);
        mapaDe = m;
        var img = Raylib.GenImageColor(TamMapa, TamMapa, Color.Black);
        float L = Datos.Lado, e = TamMapa / (L * 2);
        void Rect(float x0, float z0, float x1, float z1, Color c)
        {
            x0 = Math.Clamp(x0, -L, L); x1 = Math.Clamp(x1, -L, L); z0 = Math.Clamp(z0, -L, L); z1 = Math.Clamp(z1, -L, L);
            Raylib.ImageDrawRectangle(ref img, (int)((L - x1) * e), (int)((L - z1) * e), Math.Max(1, (int)((x1 - x0) * e)), Math.Max(1, (int)((z1 - z0) * e)), c);
        }
        foreach (var r in Datos.Regiones)
            Rect(r.Centro.X - 110, r.Centro.Z - 110, r.Centro.X + 110, r.Centro.Z + 110, r.Mapa);
        foreach (var c in m.Caminos) Rect(c.x0, c.z0, c.x1, c.z1, new Color(70, 72, 82, 255));
        foreach (var l in m.Lava) Rect(l.x - l.r, l.z - l.r, l.x + l.r, l.z + l.r, new Color(245, 110, 20, 255));
        foreach (var b in m.Bloques)
        {
            if (b.Min.Y > 2) continue;
            var c = new Color((byte)(b.Color.R * 0.55f), (byte)(b.Color.G * 0.55f), (byte)(b.Color.B * 0.55f), (byte)255);
            Rect(b.Min.X, b.Min.Z, b.Max.X, b.Max.Z, c);
        }
        mapaTex = Raylib.LoadTextureFromImage(img);
        Raylib.UnloadImage(img);
    }

    public static Vector2 AMapa(Vector3 p, Rectangle zona, Vector2 centro, float ventana)
        => new(zona.X + zona.Width / 2 + (centro.X - p.X) / ventana * zona.Width, zona.Y + zona.Height / 2 + (centro.Y - p.Z) / ventana * zona.Height);

    /// Dibuja la porcion del mapa de lado "ventana" metros centrada en "centro" (x, z) del mundo.
    public static void Mapa(Partida p, Rectangle zona, Vector2 centro, float ventana, bool grande)
    {
        PrepararMapa(p.Mapa);
        float L = Datos.Lado, e = TamMapa / (L * 2);
        Raylib.BeginScissorMode((int)zona.X, (int)zona.Y, (int)zona.Width, (int)zona.Height);
        Raylib.DrawRectangleRec(zona, new Color(20, 40, 70, 255));
        var origen = new Rectangle((L - centro.X - ventana / 2) * e, (L - centro.Y - ventana / 2) * e, ventana * e, ventana * e);
        Raylib.DrawTexturePro(mapaTex, origen, zona, Vector2.Zero, 0, Color.White);
        Vector2 M(Vector3 v) => AMapa(v, zona, centro, ventana);
        float esc = zona.Width / ventana;

        if (!p.Entrenamiento)
        {
            if (p.RadioZona < 470) Raylib.DrawCircleLinesV(M(p.CentroZona), p.RadioZona * esc, new Color(90, 140, 255, 255));
            if (p.RadioSiguiente > 0.5f && p.Fase < Datos.Fases.Length) Raylib.DrawCircleLinesV(M(p.CentroSiguiente), p.RadioSiguiente * esc, Color.White);
            if (p.SiguienteRevelado && p.RadioRevelado > 0) Raylib.DrawCircleLinesV(M(p.CentroSiguiente), p.RadioRevelado * esc, Amarillo);
            if (p.AvionT <= 1 && p.Yo.Estado == Estado.Avion) Raylib.DrawLineEx(M(p.AvionA), M(p.AvionB), grande ? 2 : 1, new Color(255, 215, 90, 200));
            if (p.AvionT <= 1) Raylib.DrawCircleV(M(p.AvionPos), grande ? 4 : 2, Amarillo);
        }
        foreach (var t in p.Mapa.Tiendas) Punto(M(t), Verde, "$");
        foreach (var t in p.Mapa.Balizas) Punto(M(t), new Color(80, 160, 255, 255), "+");
        foreach (var c in p.Contratos)
            if (c.Libre && p.MiContrato == null) Punto(M(c.Pos), Amarillo, "!");
            else if (c.Equipo == p.Yo.Equipo)
            {
                var pos = c.Tipo == TipoContrato.Caza ? p.Actores.FirstOrDefault(a => a.Id == c.Objetivo)?.Pos : c.Tipo == TipoContrato.Reconocimiento ? c.Pos : null;
                if (pos is Vector3 q) Raylib.DrawCircleLinesV(M(q), 6, Rojo);
            }
        foreach (var c in p.Cofres)
            if (!c.Abierto && (c.Dorado && p.Fase >= 1 || c.Boveda || p.Yo.Clase == 4 && Vector3.Distance(c.Pos, p.Yo.Pos) < 60))
                Raylib.DrawRectangleV(M(c.Pos) - new Vector2(2, 2), new(4, 4), c.Boveda ? new Color(190, 100, 255, 255) : Color.Orange);
        if (p.Jefe is { Vivo: true }) Punto(M(p.Jefe.Pos), Color.Orange, "J");

        if (grande)
            foreach (var r in Datos.Regiones)
            {
                var q = M(r.Centro);
                int an = Ancho(r.Nombre);
                Raylib.DrawRectangle((int)q.X - an / 2 - 3, (int)q.Y - 7, an + 6, 13, new Color(10, 12, 20, 190));
                Texto(r.Nombre, (int)q.X - an / 2, (int)q.Y - 5, Blanco);
            }

        foreach (var a in p.Actores)
        {
            if (!a.Vivo || a.Estado == Estado.Avion || a == p.Observado) continue;
            bool amigo = a.Equipo == p.Observado.Equipo;
            bool visto = a.Disparo > 0 && Vector3.Distance(a.Pos, p.Observado.Pos) < 100 || a.Revelado > 0 || p.Uav > 0 && p.UavEquipo == p.Yo.Equipo;
            if (amigo) Raylib.DrawCircleV(M(a.Pos), grande ? 4 : 3, a.Estado == Estado.Derribado ? Rojo : Verde);
            else if (visto) Raylib.DrawCircleV(M(a.Pos), grande ? 3 : 2, Rojo);
        }
        foreach (var m in p.Marcas)
            if (m.De.Equipo == p.Yo.Equipo) { var q = M(m.Pos); Raylib.DrawPoly(q, 4, grande ? 6 : 4, 0, m.Enemigo ? Rojo : Amarillo); }

        var yo = p.Observado;
        var centroYo = M(yo.Pos);
        var f = new Vector2(-MathF.Sin(yo.Yaw), -MathF.Cos(yo.Yaw)); var l = new Vector2(-f.Y, f.X);
        float s = grande ? 7 : 5;
        Raylib.DrawTriangle(centroYo + f * s, centroYo - f * s * 0.7f - l * s * 0.7f, centroYo - f * s * 0.7f + l * s * 0.7f, Cian);
        Raylib.DrawTriangle(centroYo + f * s, centroYo - f * s * 0.7f + l * s * 0.7f, centroYo - f * s * 0.7f - l * s * 0.7f, Cian);
        Raylib.EndScissorMode();
        Raylib.DrawRectangleLinesEx(zona, 1, Gris);

        static void Punto(Vector2 q, Color c, string letra)
        {
            Raylib.DrawRectangle((int)q.X - 4, (int)q.Y - 4, 9, 9, new Color(10, 12, 20, 220));
            Raylib.DrawText(letra, (int)q.X - Raylib.MeasureText(letra, 10) / 2 + 1, (int)q.Y - 4, 10, c);
        }
    }

    // ------------------------------------------------------------- partida
    static bool Proyectar(Vector3 p, Camera3D cam, out Vector2 q)
    {
        q = default;
        var d = p - cam.Position;
        if (Vector3.Dot(d, cam.Target - cam.Position) <= 0.3f) return false;
        q = Raylib.GetWorldToScreenEx(p, cam, W, H);
        return q.X > -20 && q.X < W + 20 && q.Y > -20 && q.Y < H + 20;
    }

    public static void Dibujar(Partida p, Camera3D cam, bool apuntando, bool primera)
    {
        var a = p.Observado;
        var yo = p.Yo;
        bool vivo = yo.Vivo;

        if (primera && apuntando && a.Veh == null && a.Arma is { Def.Zoom: >= 3 }) Telescopio(a.Arma);
        Marcadores(p, cam);
        if (vivo && a.Estado == Estado.Activo) Mira(p, cam, apuntando, primera);

        // direccion del daño recibido
        if (p.DanoRecibido > 0)
        {
            float g = -p.AnguloDano * Raylib.RAD2DEG - 90;
            byte al = (byte)(220 * Math.Min(1, p.DanoRecibido * 1.5f));
            Raylib.DrawRing(new(W / 2, H / 2), 56, 63, g - 22, g + 22, 16, new Color((byte)255, (byte)60, (byte)50, al));
        }
        if (vivo && a.Vida + a.Escudo < 40 || a.Estado == Estado.Derribado)
            for (int i = 0; i < 4; i++) Raylib.DrawRectangleLinesEx(new(i * 3, i * 3, W - i * 6, H - i * 6), 3, new Color(200, 20, 20, 110 - i * 26));
        if (vivo && p.FueraDeZona(a.Pos) && !a.EnGulag && !p.Entrenamiento)
        {
            Raylib.DrawRectangle(0, 0, W, H, new Color(60, 80, 220, 45));
            Centrado("FUERA DE LA ZONA", 96, new Color(160, 190, 255, 255), 20);
        }
        if (a.Pem > 0) for (int y = (int)(p.Tiempo * 90) % 7; y < H; y += 7) Raylib.DrawRectangle(0, y, W, 1, new Color(120, 220, 255, 60));

        Brujula(p, a);
        Mapa(p, new Rectangle(W - 108, 8, 100, 100), new(a.Pos.X, a.Pos.Z), 220, false);
        Cabecera(p);
        Escuadra(p);
        if (a.Estado != Estado.Avion && a.Vivo) { Estado_(p, a); Armamento(p, a); }
        if (vivo && a.Estado == Estado.Activo) Progresos(p, a);

        // mensajes
        int yn = 126;
        foreach (var n in p.Noticias) { Derecha(n.Texto, W - 8, yn, n.Color); yn += 12; }
        if (p.CartelTiempo > 0)
        {
            if (p.Cartel != "" && !yo.EnGulag) Centrado(p.Cartel, 56, Amarillo, 20);
            if (p.CartelSub != "") Centrado(p.CartelSub, p.Cartel != "" ? 78 : 232, Blanco);
        }
        if (p.Jefe is { Vivo: true } j && Vector3.Distance(j.Pos, a.Pos) < 110)
        {
            Centrado(j.Nombre.ToUpper(), 30, Color.Orange);
            Barra(W / 2 - 90, 42, 180, 5, j.Vida / j.VidaMax, Color.Orange);
        }
        if (yo.Estado == Estado.Avion && !p.Entrenamiento)
        {
            Centrado(p.AvionT > 0.14f ? "ESPACIO: SALTAR" : "Abriendo compuertas...", H - 60, Amarillo, 20);
            Barra(W / 2 - 80, H - 36, 160, 5, p.AvionT / 0.88f, Amarillo);
        }
        if (vivo && yo.Estado == Estado.Caida) Centrado($"Altura {(int)(yo.Pos.Y - p.Mapa.Piso(yo.Pos, 0.5f))} m", H - 70, Blanco);
        if (yo.Estado == Estado.Derribado)
        {
            Centrado("ESTÁS DERRIBADO", 120, Rojo, 20);
            Barra(W / 2 - 70, 144, 140, 6, yo.VidaDerribo / 100, Rojo);
            Centrado(yo.AutoReanimar ? "Mantén E: autorreanimación" : "Arrástrate hacia tus compañeros", 156, Blanco);
            if (yo.Reanimacion > 0) Barra(W / 2 - 70, 170, 140, 6, yo.Reanimacion / (yo.AutoReanimar && !p.Actores.Any(o => o.Reanimando == yo) ? 7 : 5), Verde);
        }
        if (yo.EnGulag)
        {
            Centrado($"GULAG  {(int)Math.Max(0, p.TiempoDuelo)} s", 30, Color.Orange, 20);
            var rival = p.Duelo?.FirstOrDefault(o => o != null && o != yo);
            if (rival != null) Centrado($"Rival: {rival.Nombre}   vida {(int)rival.Vida}", 52, Blanco);
        }
        if (!vivo && p.Fin == FinPartida.Jugando)
        {
            Raylib.DrawRectangle(W / 2 - 150, H - 62, 300, 50, Panel);
            Centrado($"OBSERVANDO A {a.Nombre.ToUpper()}", H - 56, Amarillo);
            Centrado(yo.Reaparicion > 0 ? $"Reapareces en {(int)yo.Reaparicion + 1} s" : yo.EstandarteTomado ? "Tienen tu estandarte: te pueden recuperar" : "Espera a que te recuperen", H - 42, Blanco);
            Centrado("Clic: cambiar de jugador   ESC: salir", H - 28, Gris);
        }
        if (p.MarcaImpacto > 0)
        {
            var c = p.MarcaBaja > 0 ? Rojo : Blanco;
            foreach (var (x, y) in new[] { (-1, -1), (1, -1), (-1, 1), (1, 1) })
                Raylib.DrawLineEx(new(W / 2 + x * 5, H / 2 + y * 5), new(W / 2 + x * 10, H / 2 + y * 10), 2, c);
        }
        if (p.MarcaBaja > 0) Raylib.DrawRing(new(W / 2, H / 2), 13, 15, 0, 360, 24, Rojo);
    }

    static void Telescopio(ArmaInst w)
    {
        const int r = 150;
        Raylib.DrawRing(new(W / 2, H / 2), r, 500, 0, 360, 72, Color.Black);
        Raylib.DrawRing(new(W / 2, H / 2), r - 4, r, 0, 360, 72, new Color(30, 30, 36, 255));
        var c = new Color(10, 10, 10, 220);
        Raylib.DrawRectangle(W / 2 - r, H / 2, r - 8, 1, c); Raylib.DrawRectangle(W / 2 + 8, H / 2, r - 8, 1, c);
        Raylib.DrawRectangle(W / 2, H / 2 - r, 1, r - 8, c); Raylib.DrawRectangle(W / 2, H / 2 + 8, 1, r - 8, c);
        for (int i = 1; i <= 4; i++) Raylib.DrawRectangle(W / 2 - 4 - i, H / 2 + i * 14, 9 + i * 2, 1, c);     // caida de bala
        Raylib.DrawRectangle(W / 2 - 1, H / 2 - 1, 3, 3, Rojo);
    }

    static void Mira(Partida p, Camera3D cam, bool apuntando, bool primera)
    {
        var a = p.Observado;
        if (apuntando && primera && a.Veh == null && a.Arma != null) return;
        var centro = new Vector2(W / 2, H / 2);
        // en tercera persona la bala sale del piloto: se marca donde va a dar
        if (!primera)
        {
            var origen = a.Veh != null ? a.Veh.Pos + new Vector3(0, a.Veh.Altura + 0.6f, 0) : a.Ojo;
            float d = p.Mapa.Rayo(origen, a.Frente, 200);
            if (Proyectar(origen + a.Frente * d, cam, out var q)) centro = q;
        }
        int x = (int)centro.X, y = (int)centro.Y;
        var w = a.Arma;
        if (a.Veh == null && w == null) { Raylib.DrawRectangle(x - 1, y - 1, 2, 2, Blanco); return; }
        int sep = a.Veh != null ? 8 : (int)(4 + w.Def.Dispersion * 220 + a.Retroceso * 4 + (new Vector2(a.Vel.X, a.Vel.Z).Length() > 3 ? 3 : 0));
        if (w?.Def.Id == "escopeta" && a.Veh == null) Raylib.DrawCircleLines(x, y, sep, Blanco);
        else
        {
            Raylib.DrawRectangle(x - sep - 5, y, 5, 1, Blanco); Raylib.DrawRectangle(x + sep, y, 5, 1, Blanco);
            Raylib.DrawRectangle(x, y - sep - 5, 1, 5, Blanco); Raylib.DrawRectangle(x, y + sep, 1, 5, Blanco);
        }
        Raylib.DrawRectangle(x, y, 1, 1, Blanco);
    }

    static void Marcadores(Partida p, Camera3D cam)
    {
        var yo = p.Observado;
        foreach (var a in p.Actores)
        {
            if (a == yo || !a.Vivo || a.Estado == Estado.Avion) continue;
            bool amigo = a.Equipo == yo.Equipo;
            var alto = a.Pos + new Vector3(0, a.Veh != null ? a.Veh.Altura + 1 : a.Altura + 0.55f, 0);
            if (amigo)
            {
                if (!Proyectar(alto, cam, out var q)) continue;
                var c = a.Estado == Estado.Derribado ? Rojo : Verde;
                Raylib.DrawPoly(q, 3, 4, 90, c);
                Texto(a.Nombre, (int)q.X - Ancho(a.Nombre) / 2, (int)q.Y - 16, c);
            }
            else if (a.Revelado > 0 && Proyectar(a.Centro, cam, out var r))
                Raylib.DrawRectangleLines((int)r.X - 6, (int)r.Y - 10, 12, 20, Rojo);
            else if (p.Entrenamiento && a.Neutral && Proyectar(alto, cam, out var t))
                Texto(a.Nombre, (int)t.X - Ancho(a.Nombre) / 2, (int)t.Y - 8, Blanco);
        }
        foreach (var m in p.Marcas)
        {
            if (m.De.Equipo != p.Yo.Equipo || !Proyectar(m.Pos + new Vector3(0, 1.5f, 0), cam, out var q)) continue;
            var c = m.Enemigo ? Rojo : Amarillo;
            Raylib.DrawPoly(q, 4, 5, 0, c);
            var s = $"{m.Texto} {(int)Vector3.Distance(m.Pos, yo.Pos)} m";
            Texto(s, (int)q.X - Ancho(s) / 2, (int)q.Y + 8, c);
        }
        // nombre del botin cercano
        int n = 0;
        foreach (var b in p.Botines)
        {
            if (n > 7 || Vector3.DistanceSquared(b.Pos, yo.Pos) > 36 || b.Clase == ClaseBotin.Municion) continue;
            if (!Proyectar(b.Pos + new Vector3(0, 0.95f, 0), cam, out var q) || !p.Mapa.Ve(cam.Position, b.Pos + new Vector3(0, 0.6f, 0))) continue;
            var s = p.NombreBotin(b);
            Texto(s, (int)q.X - Ancho(s) / 2, (int)q.Y, Datos.ColorRareza[(int)b.Rareza]);
            n++;
        }
        foreach (var d in p.Numeros)
            if (Proyectar(d.Pos, cam, out var q))
                Texto(d.Valor.ToString(), (int)q.X, (int)q.Y, d.Cabeza ? Amarillo : d.Escudo ? new Color(110, 190, 255, 255) : Blanco);
    }

    static void Brujula(Partida p, Actor a)
    {
        const int ancho = 200;
        int x0 = W / 2 - ancho / 2;
        Raylib.DrawRectangle(x0, 4, ancho, 16, Panel);
        float rumbo = -a.Yaw * Raylib.RAD2DEG;
        rumbo = (rumbo % 360 + 360) % 360;
        string[] nombres = { "N", "NE", "E", "SE", "S", "SO", "O", "NO" };
        for (int g = 0; g < 360; g += 15)
        {
            float d = ((g - rumbo + 540) % 360) - 180;
            if (MathF.Abs(d) > 70) continue;
            int x = W / 2 + (int)(d * 1.38f);
            if (g % 45 == 0) Texto(nombres[g / 45], x - Ancho(nombres[g / 45]) / 2, 7, g == 0 ? Amarillo : Blanco);
            else Raylib.DrawRectangle(x, 10, 1, 5, Gris);
        }
        foreach (var m in p.Marcas)
        {
            if (m.De.Equipo != p.Yo.Equipo) continue;
            var v = m.Pos - a.Pos;
            float g = -MathF.Atan2(v.X, v.Z) * Raylib.RAD2DEG, d = ((g - rumbo + 720 + 180) % 360) - 180;
            if (MathF.Abs(d) < 70) Raylib.DrawPoly(new(W / 2 + d * 1.38f, 20), 3, 4, -90, m.Enemigo ? Rojo : Amarillo);
        }
        Raylib.DrawRectangle(W / 2, 3, 1, 4, Cian);
    }

    static void Cabecera(Partida p)
    {
        Raylib.DrawRectangle(6, 6, 170, p.Entrenamiento ? 18 : 36, Panel);
        if (p.Entrenamiento) { Texto("CAMPO DE TIRO   ESC: salir", 12, 9, Amarillo); return; }
        Texto($"Vivos {p.JugadoresVivos}  Equipos {p.EquiposVivos}  Bajas {p.Yo.Bajas}", 12, 9, Blanco);
        string z = p.Fase >= Datos.Fases.Length ? "Círculo final" : p.Cerrando ? $"Cerrando: {(int)p.TiempoZona + 1} s" : $"Cierre en {Math.Max(0, (int)p.TiempoZona + 1)} s";
        Texto(z, 12, 26, p.Cerrando ? Rojo : Cian);
        var c = p.MiContrato;
        if (c != null)
        {
            var objetivo = c.Tipo == TipoContrato.Caza ? p.Actores.FirstOrDefault(a => a.Id == c.Objetivo) : null;
            var s = c.Tipo switch
            {
                TipoContrato.Caza => objetivo == null ? "Caza" : $"Caza: {objetivo.Nombre} {(int)Vector3.Distance(objetivo.Pos, p.Observado.Pos)} m",
                TipoContrato.Reconocimiento => $"Bandera {(int)Vector3.Distance(c.Pos, p.Observado.Pos)} m  {(int)(c.Captura / 8 * 100)}%",
                _ => $"Saqueo: cofres {c.Progreso}/3",
            };
            Raylib.DrawRectangle(6, 48, 170, 16, Panel);
            Texto($"{s}  {(int)c.Tiempo}s", 12, 51, Amarillo);
        }
        if (p.Uav > 0 && p.UavEquipo == p.Yo.Equipo) Texto($"UAV {(int)p.Uav}s", 12, 72, Verde);
    }

    static void Escuadra(Partida p)
    {
        if (p.Modo.Equipo < 2) return;
        int y = 222 - (p.Modo.Equipo - 1) * 28;
        foreach (var a in p.Actores)
        {
            if (a.Equipo != p.Yo.Equipo || a == p.Yo) continue;
            Raylib.DrawRectangle(6, y, 108, 20, Panel);
            Raylib.DrawRectangle(6, y, 2, 20, a.Def.Color);
            var estado = a.Estado switch { Estado.Derribado => "DERRIBADO", Estado.Muerto => a.EstandarteTomado ? "en camino" : "CAÍDO", Estado.Eliminado => "FUERA", _ => "" };
            Texto(a.Nombre, 12, y + 2, a.Vivo ? Blanco : Gris);
            if (estado != "") Derecha(estado, 112, y + 2, Rojo);
            if (a.EnPie) { Barra(12, y + 14, 50, 3, a.Vida / a.VidaMax, Blanco); Barra(64, y + 14, 46, 3, a.Escudo / a.EscudoMax, new Color(80, 160, 255, 255)); }
            y += 28;
        }
    }

    static void Estado_(Partida p, Actor a)
    {
        int y = H - 80;
        Raylib.DrawRectangle(6, y - 6, 196, 80, Panel);
        var colorEscudo = Datos.ColorRareza[Math.Clamp(a.NivelEscudo, 0, 4)];
        int tramos = (int)(a.EscudoMax / 25);
        for (int i = 0; i < tramos; i++)
        {
            Raylib.DrawRectangle(12 + i * 36, y, 34, 7, new Color(50, 55, 70, 255));
            Raylib.DrawRectangle(12 + i * 36, y, (int)(34 * Math.Clamp((a.Escudo - i * 25) / 25, 0, 1)), 7, colorEscudo);
        }
        Barra(12, y + 13, 142, 9, a.Vida / a.VidaMax, a.Vida < 35 ? Rojo : Blanco);
        Texto($"{(int)MathF.Ceiling(MathF.Max(0, a.Vida))}", 160, y + 13, Blanco);
        Texto($"{a.Def.Nombre}  Casco {a.Casco}  Mochila {a.Mochila}{(a.Llave ? "  LLAVE" : "")}{(a.AutoReanimar ? "  AR" : "")}", 12, y + 30, Gris);
        int c = a.CuraSel;
        Texto($"[4] {Datos.NombreCura[c]} x{a.Curas[c]}", 12, y + 60, a.Curas[c] > 0 ? Verde : Gris);
        int g = a.GranadaSel;
        Texto($"[G] {Datos.NombreGranada[g]} x{a.Granadas[g]}", 82, y + 60, a.Granadas[g] > 0 ? Datos.ColorGranada[g] : Gris);
        Texto($"${a.Dinero}", 12, y + 60, Amarillo);

        // habilidades
        int x = W / 2 - 60, yh = H - 34;
        Habilidad(x, yh, "Q", a.Def.Tactica, a.CdTactica <= 0 ? 1 : 1 - a.CdTactica / a.Def.Recarga, Cian);
        bool fuera = p.Vehiculos.Any(v => v.EsTitan && v.Dueno == a);
        Habilidad(x + 70, yh, "F", "Titán", fuera || a.TitanUsado && !p.Entrenamiento ? 0 : a.Titan, Amarillo);
        static void Habilidad(int x, int y, string tecla, string nombre, float k, Color c)
        {
            k = Math.Clamp(k, 0, 1);
            Raylib.DrawRectangle(x, y, 50, 24, Panel);
            Raylib.DrawRectangle(x, y + 24 - (int)(24 * k), 50, (int)(24 * k), new Color(c.R, c.G, c.B, (byte)(k >= 1 ? 90 : 45)));
            if (k >= 1) Raylib.DrawRectangleLines(x, y, 50, 24, c);
            Texto(tecla, x + 4, y + 2, k >= 1 ? c : Gris);
            Texto(k >= 1 ? nombre : $"{(int)(k * 100)}%", x + (k >= 1 ? 3 : 18), y + 13, Blanco);
        }
    }

    static void Armamento(Partida p, Actor a)
    {
        if (a.Veh is { } v)
        {
            Raylib.DrawRectangle(W - 172, H - 62, 166, 56, Panel);
            Derecha(v.EsTitan ? $"TITÁN {v.Def.Nombre.ToUpper()}" : v.Def.Nombre, W - 12, H - 58, Amarillo);
            Barra(W - 166, H - 44, 154, 9, v.Vida / v.VidaMax, v.Vida < v.VidaMax * 0.3f ? Rojo : Verde);
            if (v.EsTitan)
            {
                Derecha($"Clic: {Datos.Armas[a.DefMecha.A].Nombre}", W - 12, H - 32, Blanco);
                Derecha($"Der: {Datos.Armas[a.DefMecha.B].Nombre}", W - 12, H - 20, Blanco);
                Centrado($"Q {Mechas.Hab[a.DefMecha.Hab].ToLower()}{(v.Dash > 0 ? $" {v.Dash:0}s" : "")}   C pisotón{(v.Pisoton > 0 ? $" {v.Pisoton:0}s" : "")}   E salir", H - 42, Gris);
            }
            else Derecha(v.Def.Vuela ? "ESPACIO sube   CTRL baja   E salir" : "SHIFT turbo   E salir", W - 12, H - 26, Gris);
            return;
        }
        for (int i = 0; i < 2; i++)
        {
            int y = H - 62 + i * 29;
            var w = a.Armas[i];
            Raylib.DrawRectangle(W - 172, y, 166, 27, a.Ranura == i ? Panel : new Color(10, 14, 26, 110));
            Texto($"{i + 1}", W - 168, y + 2, a.Ranura == i ? Amarillo : Gris);
            if (w == null) { Derecha("Cuchilla", W - 12, y + 8, Gris); continue; }
            Raylib.DrawRectangle(W - 9, y, 3, 27, Datos.ColorRareza[(int)w.Rareza]);
            Derecha(w.Nombre, W - 14, y + 3, a.Ranura == i ? Blanco : Gris);
            Derecha($"{w.Balas} / {a.Balas[(int)w.Def.Municion]}", W - 14, y + 15, w.Balas == 0 ? Rojo : Blanco);
            var acc = string.Join("", new[] { "M", "C", "E", "S" }.Where((_, k) => w.Acc[k]));
            Texto(acc, W - 156, y + 15, Cian);
        }
    }

    static void Progresos(Partida p, Actor a)
    {
        void Proceso(string s, float k, Color c) { Centrado(s, H / 2 + 34, Blanco); Barra(W / 2 - 50, H / 2 + 46, 100, 5, k, c); }
        if (a.CuraEnUso >= 0) Proceso(Datos.NombreCura[a.CuraEnUso], 1 - a.Usando / a.UsoTotal, Verde);
        else if (a.Recargando > 0 && a.Arma != null) Proceso("Recargando", 1 - a.Recargando / a.Arma.Recarga, Amarillo);
        else if (a.Reanimando != null) Proceso($"Reanimando a {a.Reanimando.Nombre}", a.Reanimando.Reanimacion / 5, Verde);
        else if (a.Reanimacion > 0) Proceso("Llamando a tu equipo", a.Reanimacion / 4, Cian);
        else
        {
            var (accion, obj, texto) = p.Cercano(a);
            if (accion == AccionUsar.Nada) return;
            var color = obj is Botin b ? Datos.ColorRareza[(int)b.Rareza] : Blanco;
            Raylib.DrawRectangle(W / 2 - Ancho(texto) / 2 - 6, H / 2 + 36, Ancho(texto) + 12, 16, Panel);
            Centrado(texto, H / 2 + 39, color);
        }
    }
}
