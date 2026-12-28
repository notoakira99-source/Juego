using System.Numerics;
using Raylib_cs;

namespace Titanes;

/// Render 3D de la isla y todo lo que hay en ella.
public static class Escena
{
    public const int W = 640, H = 360;

    static readonly (Color cielo, Color niebla, float vision)[] climas =
    {
        (new(120, 180, 240, 255), new(180, 205, 230, 255), 230),
        (new(110, 80, 140, 255), new(235, 150, 105, 255), 210),
        (new(10, 12, 34, 255), new(30, 36, 70, 255), 170),
        (new(150, 160, 170, 255), new(172, 180, 186, 255), 130),
    };

    public static Camera3D Camara(Partida p, bool tercera, bool apuntando, float fov)
    {
        var a = p.Observado;
        var f = a.Frente;
        var r = new Vector3(-MathF.Cos(a.Yaw), 0, MathF.Sin(a.Yaw));
        Vector3 ojo;
        float campo = fov;
        if (a.Estado == Estado.Avion && !p.Entrenamiento)
        {
            var centro = p.AvionPos + new Vector3(0, 3, 0);
            ojo = centro - f * 26 + new Vector3(0, 6, 0);
        }
        else if (a.Veh != null && (tercera || a.Veh.Conductor != a || !a.Veh.EsTitan))
        {
            var v = a.Veh;
            var centro = v.Pos + new Vector3(0, v.Altura + 0.8f, 0);
            float d = v.EsTitan ? 10 : 9;
            var dir = -f * d + r * (v.EsTitan ? 1.8f : 0) + new Vector3(0, 0.8f, 0);
            ojo = Recortar(p, centro, centro + dir);
        }
        else if (a.Veh != null)
            ojo = a.Veh.Pos + new Vector3(0, 4.1f + MathF.Abs(MathF.Cos(a.Veh.Anim)) * 0.15f, 0) + new Vector3(f.X, 0, f.Z) * 0.9f;
        else if (tercera || !a.Humano || a.Estado is Estado.Caida or Estado.Derribado or Estado.Muerto or Estado.Eliminado)
        {
            var centro = a.Pos + new Vector3(0, a.Estado == Estado.Derribado ? 1.2f : a.Altura + 0.15f, 0);
            float d = a.Estado == Estado.Caida ? 7 : apuntando ? 1.8f : 3.6f;
            ojo = Recortar(p, centro, centro - f * d + r * (a.Estado == Estado.Caida ? 0 : 0.75f));
        }
        else ojo = a.Ojo + new Vector3(0, a.EnSuelo ? MathF.Abs(MathF.Sin(a.Anim)) * 0.04f : 0, 0);

        if (apuntando && a.Veh == null && a.Arma != null && a.Estado == Estado.Activo) campo = fov / a.Arma.Def.Zoom / (a.Arma.Acc[(int)Acc.Mira] ? 1.25f : 1);
        float t = p.Temblor * 0.3f;
        var az = Random.Shared;
        ojo += new Vector3((float)az.NextDouble() - 0.5f, (float)az.NextDouble() - 0.5f, (float)az.NextDouble() - 0.5f) * t;
        return new Camera3D(ojo, ojo + f, Vector3.UnitY, campo, CameraProjection.Perspective);
    }

    static Vector3 Recortar(Partida p, Vector3 desde, Vector3 hasta)
    {
        var d = hasta - desde; float l = d.Length();
        if (l < 0.01f) return hasta;
        d /= l;
        float libre = p.Mapa.Rayo(desde, d, l + 0.4f) - 0.4f;
        return desde + d * Math.Clamp(libre, 0.3f, l);
    }

    public static Color ColorPiloto(Partida p, Actor a)
        => a.Humano && p.G.Pintura > 0 ? Modelos.Paleta[p.G.Pintura] : a.Def.Color;

    public static void Dibujar(Partida p, Camera3D cam, bool primera, bool apuntando)
    {
        var (cielo, niebla, vision) = climas[p.Clima];
        float alto = cam.Position.Y;
        if (alto > 30) vision += (alto - 30) * 2.2f;          // desde el aire se ve mas lejos
        if (apuntando) vision *= 1.5f;
        var dir = Vector3.Normalize(cam.Target - cam.Position);
        float pitch = MathF.Asin(Math.Clamp(dir.Y, -1, 1)), yaw = MathF.Atan2(dir.X, dir.Z);
        float focal = H / 2f / MathF.Tan(cam.FovY * MathF.PI / 360);
        int hor = (int)Math.Clamp(H / 2 + MathF.Tan(pitch) * focal, -500, H + 500);

        Raylib.ClearBackground(niebla);
        Raylib.DrawRectangleGradientV(0, hor - H, W, H, cielo, niebla);
        if (hor - H > 0) Raylib.DrawRectangle(0, 0, W, hor - H, cielo);
        Horizonte(p, yaw, hor, focal, cielo, niebla);

        Arte.Inicio3D(cam, niebla, vision);
        var ojo = cam.Position;
        float alcance = vision + 15;
        bool Cerca(Vector3 v, float extra = 0)
        {
            float dx = v.X - ojo.X, dz = v.Z - ojo.Z, m = alcance + extra;
            if (dx * dx + dz * dz > m * m) return false;
            // descarta lo que queda claramente detras de la camara
            return dx * dir.X + dz * dir.Z > -30 - extra || MathF.Abs(pitch) > 0.8f;
        }
        Suelo(p, Cerca);
        foreach (var b in p.Mapa.Bloques)
        {
            var c = b.Centro; float medio = MathF.Max(b.Max.X - b.Min.X, b.Max.Z - b.Min.Z) / 2;
            float px = Math.Clamp(ojo.X, b.Min.X, b.Max.X), pz = Math.Clamp(ojo.Z, b.Min.Z, b.Max.Z);
            if (!Cerca(new(px, 0, pz), medio)) continue;
            Arte.Cubo(c, b.Tam, b.Tex, b.Color, b.Tex == Tex.Caja ? 2.5f : 4);
        }
        foreach (var d in p.Mapa.Adornos)
            if (Cerca(d.Pos, 8)) Arte.Cubo(d.Pos, d.Tam, d.Tex, d.Color, 4, d.Brillo);
        Estructuras(p, Cerca);
        Botin(p, ojo);

        foreach (var v in p.Vehiculos)
        {
            if (!Cerca(v.Pos, 5)) continue;
            bool mio = v.EsTitan ? v.Dueno.Equipo == p.Observado.Equipo : v.Conductor?.Equipo == p.Observado.Equipo;
            if (v == p.Observado.Veh && primera && v.EsTitan) continue;
            Sombra(p, v.Pos, v.Radio * 1.7f);
            if (v.EsTitan)
            {
                var c = Mechas.Lista[v.Clase];
                Modelos.Equipo = (c.A, c.B, 0, 0);
                Modelos.Pintura = v.Dueno.Humano && p.G.Pintura > 0 ? new[] { p.G.Pintura, p.G.Pintura, p.G.Pintura, p.G.Pintura } : null;
                Modelos.Dibujar(Forma.Mecha, v.Pos, v.Yaw, c.Color, v.Anim, 4.8f, v.Destello, !mio, 255, p.Tiempo, c.Variante);
                Modelos.Equipo = null; Modelos.Pintura = null;
                if (v.Pos.Y > 3) Arte.Cubo(v.Pos + new Vector3(0, -2, 0), new(1.2f, 4, 1.2f), Tex.Lava, new Color(255, 255, 255, 170), 0, true);
            }
            else Modelos.Dibujar(v.Def.Forma, v.Pos, v.Yaw, v.Def.Color, v.Anim, v.Def.Altura, v.Destello, v.Conductor != null && !mio, 255, p.Tiempo);
        }

        foreach (var a in p.Actores)
        {
            if (!a.Vivo || a.Estado == Estado.Avion || a.Veh != null || !Cerca(a.Pos, 3)) continue;
            if (a == p.Observado && primera) continue;
            bool amigo = a.Equipo == p.Observado.Equipo;
            byte alfa = 255;
            if (a.Clase == 3 && a.Tactica > 0) alfa = (byte)(amigo ? 110 : Vector3.Distance(a.Pos, ojo) < 9 ? 90 : 25);
            if (a.EnPie) Sombra(p, a.Pos, 0.9f);
            Modelos.Tumbado = a.Estado == Estado.Derribado;
            Modelos.Equipo = null;
            Modelos.Dibujar(Forma.Piloto, a.Pos, a.Yaw, ColorPiloto(p, a), a.Anim, a.Altura, a.Destello, !amigo, alfa, p.Tiempo);
            Modelos.Tumbado = false;
            if (a.Estado == Estado.Caida) Planeador(p, a);
            if (a.Clase == 0 && a.Tactica > 0)
                for (int i = 0; i < 12; i++)
                {
                    float g = i * MathF.Tau / 12 + p.Tiempo * 3;
                    Arte.Cubo(a.Centro + new Vector3(MathF.Cos(g), MathF.Sin(g * 3) * 0.6f, MathF.Sin(g)), new(0.14f, 0.14f, 0.14f), Tex.Luz, new Color(110, 240, 255, 255), 0, true);
                }
        }

        if (p.Jefe is { Vivo: true } j && Cerca(j.Pos, 10))
        {
            Sombra(p, j.Pos, j.Radio * 2);
            Modelos.Dibujar(j.Forma, j.Pos, j.Yaw, j.Color, j.Anim, j.Altura, j.Destello, true, 255, p.Tiempo);
        }
        if (!p.Entrenamiento && p.AvionT <= 1) Avion(p);
        Efectos(p, cam, Cerca);
        Zona(p, ojo, vision);
        if (primera) ArmaEnMano(p, cam, apuntando);
        Arte.Fin3D();
    }

    static void Sombra(Partida p, Vector3 pos, float lado)
    {
        float suelo = p.Mapa.Piso(pos, 0.3f, 0.3f);
        Arte.Cubo(new(pos.X, suelo + 0.07f, pos.Z), new(lado, 0.03f, lado), Tex.Blanco, new Color(0, 0, 0, 80), 0, true);
    }

    static void Horizonte(Partida p, float yaw, int hor, float focal, Color cielo, Color niebla)
    {
        if (p.Clima == 2)
        {
            var r = new Random(5);
            for (int i = 0; i < 140; i++)
            {
                float d = MathF.IEEERemainder(r.Next(628) / 100f - yaw, MathF.Tau); int y = hor - r.Next(10, 300);
                if (MathF.Abs(d) < 1.2f) Raylib.DrawRectangle((int)(W / 2 - MathF.Tan(d) * focal), y, 1, 1, Color.White);
            }
        }
        float ds = MathF.IEEERemainder(0.6f - yaw, MathF.Tau);
        if (MathF.Abs(ds) < 1.2f)
        {
            int sx = (int)(W / 2 - MathF.Tan(ds) * focal);
            var sol = p.Clima switch { 2 => new Color(220, 225, 255, 255), 1 => new Color(255, 190, 90, 255), 3 => new Color(215, 215, 210, 255), _ => new Color(255, 245, 200, 255) };
            int sy = hor - (p.Clima == 1 ? 50 : 130);
            Raylib.DrawRectangle(sx - 12, sy, 24, 24, sol); Raylib.DrawRectangle(sx - 16, sy + 4, 32, 16, sol); Raylib.DrawRectangle(sx - 8, sy - 4, 16, 32, sol);
        }
        var mont = Raylib.ColorLerp(niebla, cielo, 0.25f);
        mont = new Color((byte)(mont.R * 0.82f), (byte)(mont.G * 0.82f), (byte)(mont.B * 0.86f), (byte)255);
        for (int x = 0; x < W; x += 4)
        {
            float ang = yaw - MathF.Atan((x + 2 - W / 2) / focal);
            int h = (int)(18 + 11 * MathF.Sin(ang * 3) + 8 * MathF.Sin(ang * 7 + 1) + 4 * MathF.Sin(ang * 17));
            h = Math.Max(2, h / 3 * 3);
            Raylib.DrawRectangle(x, hor - h, 4, h + 2, mont);
        }
    }

    static (Tex, Color) SueloDe(int bioma) => bioma switch
    {
        0 => (Tex.Suelo, new(125, 135, 140, 255)), 1 => (Tex.Asfalto, new(140, 150, 160, 255)), 2 => (Tex.Suelo, new(155, 140, 115, 255)),
        3 => (Tex.Suelo, new(135, 118, 105, 255)), 4 => (Tex.Arena, new(225, 172, 102, 255)), 5 => (Tex.Arena, new(82, 135, 62, 255)),
        6 => (Tex.Nieve, new(228, 237, 250, 255)), 7 => (Tex.Asfalto, new(88, 74, 125, 255)), _ => (Tex.Roca, new(105, 70, 68, 255)),
    };

    static void Suelo(Partida p, Func<Vector3, float, bool> cerca)
    {
        const float paso = 27.5f;
        float L = Datos.Lado;
        for (float x = -L; x < L - 1; x += paso)
            for (float z = -L; z < L - 1; z += paso)
            {
                if (!cerca(new(x + paso / 2, 0, z + paso / 2), paso)) continue;
                var (tex, col) = SueloDe(Datos.Regiones[Datos.RegionEn(x + paso / 2, z + paso / 2)].Bioma);
                Arte.Plano(x, z, x + paso, z + paso, 0, tex, col, 6);
            }
        foreach (var (x0, z0, x1, z1) in p.Mapa.Caminos)
        {
            bool vertical = z1 - z0 > x1 - x0;
            for (float t = vertical ? z0 : x0; t < (vertical ? z1 : x1) - 1; t += 30)
            {
                float fin = MathF.Min(t + 30, vertical ? z1 : x1);
                var c = vertical ? new Vector3((x0 + x1) / 2, 0, t + 15) : new Vector3(t + 15, 0, (z0 + z1) / 2);
                if (!cerca(c, 20)) continue;
                // los caminos cruzados usan alturas distintas para no parpadear
                if (vertical) Arte.Plano(x0, t, x1, fin, 0.05f, Tex.Asfalto, new Color(170, 170, 180, 255), 8);
                else Arte.Plano(t, z0, fin, z1, 0.07f, Tex.Asfalto, new Color(165, 165, 175, 255), 8);
            }
        }
        foreach (var l in p.Mapa.Lava)
            if (cerca(new(l.x, 0, l.z), l.r))
            {
                byte b = (byte)(225 + MathF.Sin(p.Tiempo * 3 + l.x) * 30);
                Arte.Cubo(new(l.x, 0.08f, l.z), new(l.r * 2, 0.1f, l.r * 2), Tex.Lava, new Color(b, b, b, (byte)255), 6, true);
            }
        // suelo del gulag
        if (cerca(p.Mapa.Gulag, 30)) Arte.Plano(-23, p.Mapa.Gulag.Z - 23, 23, p.Mapa.Gulag.Z + 23, 0, Tex.Suelo, new Color(110, 105, 115, 255), 4);
    }

    static void Estructuras(Partida p, Func<Vector3, float, bool> cerca)
    {
        float t = p.Tiempo;
        foreach (var s in p.Mapa.Tiendas)
        {
            if (!cerca(s, 40)) continue;
            Arte.Cubo(s + new Vector3(0, 1.1f, 0), new(1.8f, 2.2f, 1.2f), Tex.Caja, new Color(70, 150, 90, 255));
            Arte.Cubo(s + new Vector3(0, 1.5f, 0.62f), new(1.3f, 0.7f, 0.05f), Tex.Luz, new Color(130, 255, 160, 255), 0, true);
            Arte.Cubo(s + new Vector3(0, 9, 0), new(0.18f, 13, 0.18f), Tex.Luz, new Color(90, 255, 120, 110), 0, true);
        }
        foreach (var s in p.Mapa.Balizas)
        {
            if (!cerca(s, 40)) continue;
            Arte.Cubo(s + new Vector3(0, 0.3f, 0), new(2.4f, 0.6f, 2.4f), Tex.Franjas, Color.White);
            Arte.Cubo(s + new Vector3(0, 2, 0), new(0.4f, 3, 0.4f), Tex.Metal, Color.White);
            Arte.Cubo(s + new Vector3(0, 3.8f, 0), new(0.9f, 0.9f, 0.9f), Tex.Luz, new Color(80, 160, 255, 255), 0, true);
        }
        foreach (var s in p.Mapa.Saltadores)
            if (cerca(s, 3))
            {
                Arte.Cubo(s + new Vector3(0, 0.15f, 0), new(2.6f, 0.3f, 2.6f), Tex.Franjas, Color.White);
                Arte.Cubo(s + new Vector3(0, 0.45f + MathF.Abs(MathF.Sin(t * 4)) * 0.3f, 0), new(1.2f, 0.15f, 1.2f), Tex.Luz, new Color(90, 255, 230, 255), 0, true);
            }
        foreach (var l in p.Mapa.Tirolinas)
            if (cerca(l.A, 50)) Arte.Haz(l.A, l.B, 0.09f, new Color(255, 215, 90, 255));
        foreach (var c in p.Contratos)
        {
            bool mio = c.Equipo == p.Yo.Equipo;
            if (!c.Libre && !(mio && c.Tipo == TipoContrato.Reconocimiento) || !cerca(c.Pos, 40)) continue;
            var col = c.Libre ? c.Tipo switch { TipoContrato.Caza => new Color(255, 80, 70, 255), TipoContrato.Saqueo => new Color(90, 255, 140, 255), _ => new Color(255, 215, 90, 255) } : new Color(255, 230, 60, 255);
            Arte.Cubo(c.Pos + new Vector3(0, 1.2f + MathF.Sin(t * 3) * 0.2f, 0), new(0.7f, 0.9f, 0.15f), Tex.Caja, col, 0, true);
            Arte.Cubo(c.Pos + new Vector3(0, c.Libre ? 4 : 10, 0), new(0.1f, c.Libre ? 3 : 18, 0.1f), Tex.Luz, col, 0, true);
        }
        foreach (var c in p.Cofres)
        {
            if (!cerca(c.Pos, 60)) continue;
            var col = c.Boveda ? new Color(190, 100, 255, 255) : c.Dorado ? new Color(255, 190, 40, 255) : new Color(80, 130, 190, 255);
            float s = c.Boveda ? 1.7f : 1;
            Arte.Cubo(c.Pos + new Vector3(0, 0.4f * s, 0), new Vector3(1.4f, 0.8f, 0.9f) * s, Tex.Caja, col);
            if (!c.Abierto)
            {
                Arte.Cubo(c.Pos + new Vector3(0, 0.9f * s, 0), new Vector3(1.5f, 0.22f, 1) * s, Tex.Metal, col);
                Arte.Cubo(c.Pos + new Vector3(0, 0.6f * s, 0), new Vector3(0.22f, 0.22f, 0.96f) * s, Tex.Luz, new Color(255, 240, 170, 255), 0, true);
            }
            else Arte.Cubo(c.Pos + new Vector3(0, 1.0f, -0.55f), new(1.5f, 0.8f, 0.14f), Tex.Metal, col);
            if (c.Caida > 0) Arte.Cubo(c.Pos + new Vector3(0, 3.5f, 0), new(4, 1, 4), Tex.Franjas, Color.White);
            // columna de humo rojo sobre los suministros
            if (c.Dorado && !c.Abierto && !c.Boveda && c.Caida >= 0 && c.Pos.Y < 100 && p.Fase >= 1)
                Arte.Cubo(c.Pos + new Vector3(0, 14, 0), new(0.4f, 24, 0.4f), Tex.Luz, new Color(255, 70, 60, 120), 0, true);
        }
    }

    static void Botin(Partida p, Vector3 ojo)
    {
        float t = p.Tiempo;
        foreach (var b in p.Botines)
        {
            float d = Vector3.DistanceSquared(b.Pos, ojo);
            if (d > 80 * 80) continue;
            var col = Datos.ColorRareza[(int)b.Rareza];
            var pos = b.Pos + new Vector3(0, 0.35f, 0);
            float g = t * 1.4f + b.Pos.X;
            var x = new Vector3(MathF.Cos(g), 0, MathF.Sin(g)); var z = new Vector3(-x.Z, 0, x.X);
            void C(float dx, float y, float dz, float sx, float sy, float sz, Color c, Tex tex = Tex.Metal, bool luz = false)
                => Arte.Caja(pos + x * dx + Vector3.UnitY * y + z * dz, x, Vector3.UnitY, z, new(sx, sy, sz), tex, c, 0, luz);
            Arte.Cubo(b.Pos + new Vector3(0, 0.06f, 0), new(0.8f, 0.04f, 0.8f), Tex.Blanco, new Color(col.R, col.G, col.B, (byte)130), 0, true);
            if (d > 45 * 45) { C(0, 0, 0, 0.45f, 0.3f, 0.45f, col, Tex.Luz, true); continue; }
            var gris = new Color(60, 64, 78, 255);
            switch (b.Clase)
            {
                case ClaseBotin.Arma:
                    float largo = b.Arma.Def.Id is "sniper" or "dmr" or "riel" or "cohete" ? 1.5f : b.Arma.Def.Id is "pistola" or "magnum" ? 0.55f : 1.05f;
                    C(0, 0.1f, 0, 0.18f, 0.22f, largo * 0.6f, col, Tex.Blindaje);
                    C(0, 0.14f, largo * 0.5f, 0.09f, 0.09f, largo * 0.5f, gris);
                    C(0, -0.1f, -0.1f, 0.1f, 0.24f, 0.14f, gris);
                    C(0, 0.03f, -largo * 0.4f, 0.12f, 0.16f, 0.22f, b.Arma.Def.Color);
                    break;
                case ClaseBotin.Municion: C(0, 0, 0, 0.45f, 0.3f, 0.3f, new Color(110, 120, 80, 255), Tex.Caja); C(0, 0.18f, 0, 0.46f, 0.07f, 0.31f, b.Indice switch { 0 => new(255, 180, 80, 255), 1 => new(90, 220, 140, 255), 2 => new(120, 170, 255, 255), 3 => new(255, 90, 80, 255), 4 => new(110, 255, 230, 255), _ => new(220, 220, 90, 255) }, Tex.Luz, true); break;
                case ClaseBotin.Cura:
                    if (b.Indice <= 1) { C(0, 0, 0, b.Indice == 1 ? 0.6f : 0.35f, 0.3f, 0.35f, Color.White, Tex.Blindaje); C(0, 0.16f, 0, 0.24f, 0.04f, 0.08f, Color.Red, Tex.Luz, true); C(0, 0.161f, 0, 0.08f, 0.04f, 0.24f, Color.Red, Tex.Luz, true); }
                    else { C(0, 0.05f, 0, 0.25f, b.Indice == 3 ? 0.55f : 0.38f, 0.25f, new Color(80, 180, 255, 255), Tex.Luz, true); C(0, b.Indice == 3 ? 0.36f : 0.28f, 0, 0.16f, 0.08f, 0.16f, b.Indice == 4 ? Color.Orange : gris); }
                    break;
                case ClaseBotin.Granada: C(0, 0, 0, 0.28f, 0.34f, 0.28f, Datos.ColorGranada[b.Indice], Tex.Blindaje); C(0, 0.22f, 0, 0.1f, 0.12f, 0.1f, gris); break;
                case ClaseBotin.Escudo: C(0, 0.1f, 0, 0.5f, 0.55f, 0.14f, col, Tex.Blindaje, true); break;
                case ClaseBotin.Casco: C(0, 0, 0, 0.45f, 0.28f, 0.48f, col, Tex.Blindaje); C(0, -0.02f, 0.25f, 0.3f, 0.1f, 0.05f, gris); break;
                case ClaseBotin.Mochila: C(0, 0.05f, 0, 0.45f, 0.55f, 0.3f, col, Tex.Caja); break;
                case ClaseBotin.Acc: C(0, 0, 0, 0.18f, 0.18f, 0.5f, gris); C(0, 0.12f, 0, 0.06f, 0.06f, 0.14f, Color.SkyBlue, Tex.Luz, true); break;
                case ClaseBotin.Dinero: C(0, 0, 0, 0.45f, 0.14f, 0.28f, new Color(90, 200, 110, 255), Tex.Caja); C(0, 0.09f, 0, 0.14f, 0.05f, 0.29f, Color.White); break;
                case ClaseBotin.Llave: C(0, 0.2f, 0, 0.14f, 0.5f, 0.06f, Color.Gold, Tex.Luz, true); C(0, 0.5f, 0, 0.32f, 0.24f, 0.07f, Color.Gold, Tex.Luz, true); break;
                case ClaseBotin.Estandarte: C(0, 0.6f, 0, 0.07f, 1.6f, 0.07f, gris); C(0.3f, 1.15f, 0, 0.6f, 0.45f, 0.04f, b.De.Def.Color, Tex.Franjas, true); break;
                default: C(0, 0.05f, 0, 0.3f, 0.45f, 0.18f, new Color(255, 90, 90, 255), Tex.Luz, true); break;
            }
            if (b.Rareza == Rareza.Legendario) Arte.Cubo(b.Pos + new Vector3(0, 2.6f, 0), new(0.07f, 4, 0.07f), Tex.Luz, new Color(255, 190, 50, 190), 0, true);
        }
    }

    static void Planeador(Partida p, Actor a)
    {
        var f = new Vector3(MathF.Sin(a.Yaw), 0, MathF.Cos(a.Yaw)); var r = new Vector3(-f.Z, 0, f.X);
        var color = a.Humano ? ColorEstela(p.G.Estela) : a.Def.Color;
        if (a.Planeando)
            foreach (int s in new[] { -1, 1 })
            {
                var centro = a.Pos + new Vector3(0, 2.6f, 0) + r * s * 1.1f;
                Arte.Caja(centro, r, Vector3.UnitY, f, new(2.1f, 0.1f, 0.9f), Tex.Franjas, color);
                Arte.Haz(a.Pos + new Vector3(0, 1.6f, 0), centro + r * s * 0.6f, 0.04f, Color.DarkGray);
            }
        for (int i = 1; i < 7; i++)
        {
            var q = a.Pos - a.Vel * i * 0.045f + new Vector3(0, 1, 0);
            float s = 0.4f - i * 0.05f;
            Arte.Cubo(q, new(s, s, s), Tex.Luz, new Color(color.R, color.G, color.B, (byte)(220 - i * 28)), 0, true);
        }
    }

    public static Color ColorEstela(int i) => i switch
    {
        1 => new(110, 240, 255, 255), 2 => new(255, 140, 40, 255), 3 => new(150, 255, 70, 255),
        4 => new(255, 70, 210, 255), 5 => new(255, 205, 60, 255), _ => new(235, 240, 250, 255),
    };

    static void Avion(Partida p)
    {
        var f = Vector3.Normalize(p.AvionB - p.AvionA); var r = new Vector3(-f.Z, 0, f.X); var o = p.AvionPos;
        void C(float x, float y, float z, float sx, float sy, float sz, Color c, Tex t = Tex.Blindaje, bool b = false)
            => Arte.Caja(o + r * x + Vector3.UnitY * y + f * z, r, Vector3.UnitY, f, new(sx, sy, sz), t, c, 0, b);
        var cuerpo = new Color(100, 115, 145, 255);
        C(0, 2, 0, 5, 4, 20, cuerpo); C(0, 2, 11.5f, 3.4f, 2.8f, 3, new Color(70, 190, 220, 255), Tex.Luz);
        C(0, 3.5f, 0, 30, 0.6f, 5, cuerpo, Tex.Metal); C(0, 3, -10, 12, 0.5f, 3, cuerpo, Tex.Metal); C(0, 5.5f, -10, 0.6f, 4, 3, new Color(210, 70, 60, 255));
        foreach (int s in new[] { -1, 1 })
            foreach (float x in new[] { 6f, 11f })
            {
                C(s * x, 2.6f, 1, 1.6f, 1.6f, 4, new Color(70, 74, 90, 255), Tex.Metal);
                C(s * x, 2.6f, -1.6f, 1, 1, 1.6f, new Color(255, 160, 60, 255), Tex.Lava, true);
            }
    }

    static void Efectos(Partida p, Camera3D cam, Func<Vector3, float, bool> cerca)
    {
        float t = p.Tiempo;
        foreach (var pr in p.Proyectiles)
        {
            if (!cerca(pr.Pos, 5)) continue;
            if (pr.Tipo == TipoDisparo.Bala)
                Arte.Haz(pr.Pos, pr.Pos - Vector3.Normalize(pr.Vel) * MathF.Min(MathF.Min(2.6f, pr.Vel.Length() * 0.015f), MathF.Max(0.05f, pr.Recorrido)), 0.07f, pr.Color);
            else if (pr.Tipo == TipoDisparo.Llama)
            {
                float s = 0.3f + (0.45f - pr.Vida) * 3;
                Arte.Cubo(pr.Pos, new(s, s, s), Tex.Lava, new Color(255, 255, 255, 200), 0, true);
            }
            else Arte.Cubo(pr.Pos, new(0.35f, 0.35f, 0.35f), Tex.Luz, pr.Color, 0, true);
        }
        foreach (var g in p.Granadas) Arte.Cubo(g.Pos, new(0.28f, 0.28f, 0.28f), Tex.Luz, Datos.ColorGranada[g.Tipo], 0, true);
        foreach (var e in p.Estelas) Arte.Haz(e.A, e.B, e.Grosor, e.Color);
        foreach (var q in p.Particulas)
        {
            float s = q.Tam * (0.3f + 0.7f * q.Vida / q.Max);
            Arte.Cubo(q.Pos, new(s, s, s), Tex.Blanco, q.Color, 0, true);
        }
        foreach (var n in p.Nubes)
        {
            var az = new Random((int)(n.Pos.X * 100));
            if (n.Tipo == 2)
            {
                for (int i = 0; i < 24; i++)
                {
                    float g = i * MathF.Tau / 24;
                    Arte.Cubo(n.Pos + new Vector3(MathF.Cos(g) * n.Radio, 0.2f, MathF.Sin(g) * n.Radio), new(0.35f, 0.3f, 0.35f), Tex.Luz, new Color(100, 255, 140, 255), 0, true);
                }
                Arte.Cubo(n.Pos + new Vector3(0, 1, 0), new(0.5f, 2, 0.5f), Tex.Luz, new Color(100, 255, 140, 255), 0, true);
                continue;
            }
            int cuantos = n.Tipo == 0 ? 46 : 34;
            float crece = Math.Min(1, ((n.Tipo == 0 ? 11 : 8) - n.Vida) * 1.6f);
            for (int i = 0; i < cuantos; i++)
            {
                var d = new Vector3((float)az.NextDouble() * 2 - 1, (float)az.NextDouble(), (float)az.NextDouble() * 2 - 1);
                var q = n.Pos + d * new Vector3(n.Radio, n.Tipo == 0 ? 4 : 0.6f, n.Radio) * 0.75f * crece;
                float s = n.Tipo == 0 ? 2.4f : 0.5f + MathF.Abs(MathF.Sin(t * 9 + i)) * 0.6f;
                byte gris = (byte)(180 + i % 5 * 9);
                Arte.Cubo(q, new(s, s, s), n.Tipo == 0 ? Tex.Roca : Tex.Lava, n.Tipo == 0 ? new Color(gris, gris, gris, (byte)255) : Color.White, 0, true);
            }
        }
        foreach (var z in p.Peligros)
        {
            float k = 1 - z.Tiempo / z.Max;
            var rojo = MathF.Sin(t * 18) > 0 ? new Color(255, 80, 70, 255) : new Color(255, 215, 90, 255);
            for (int i = 0; i < 20; i++)
            {
                float a = i / 20f * MathF.Tau;
                Arte.Cubo(z.Pos + new Vector3(MathF.Cos(a) * z.Radio, 0.2f, MathF.Sin(a) * z.Radio), new(0.5f, 0.3f, 0.5f), Tex.Luz, rojo, 0, true);
            }
            Arte.Cubo(z.Pos + new Vector3(0, 0.5f + (1 - k) * 30, 0), new(0.6f, 1.6f, 0.6f), Tex.Luz, rojo, 0, true);
        }
    }

    /// Muro de gas: paneles traslucidos en el borde de la zona, solo los cercanos.
    static void Zona(Partida p, Vector3 ojo, float vision)
    {
        if (p.Entrenamiento || p.RadioZona > 470) return;
        var c = p.CentroZona; float r = MathF.Max(0.5f, p.RadioZona);
        int n = Math.Clamp((int)(r * MathF.Tau / 7), 24, 220);
        float paso = MathF.Tau / n;
        for (int i = 0; i < n; i++)
        {
            float a = i * paso, b = a + paso;
            var q0 = c + new Vector3(MathF.Cos(a) * r, 0, MathF.Sin(a) * r);
            var q1 = c + new Vector3(MathF.Cos(b) * r, 0, MathF.Sin(b) * r);
            var m = (q0 + q1) / 2;
            if (Vector2.DistanceSquared(new(m.X, m.Z), new(ojo.X, ojo.Z)) > (vision + 40) * (vision + 40)) continue;
            var lado = Vector3.Normalize(q1 - q0);
            float onda = MathF.Sin(p.Tiempo * 2 + i * 0.7f);
            var normal = new Vector3(lado.Z, 0, -lado.X);
            float ancho = Vector3.Distance(q0, q1);
            Arte.Caja(m + new Vector3(0, 14, 0), lado, Vector3.UnitY, normal, new(ancho, 28, 0.05f), Tex.Blanco, new Color(90, 120, 255, 55), 0, true);
            Arte.Caja(m + new Vector3(0, 4 + onda * 2, 0), lado, Vector3.UnitY, normal, new(ancho, 0.5f, 0.1f), Tex.Blanco, new Color(150, 200, 255, 140), 0, true);
        }
    }

    static void ArmaEnMano(Partida p, Camera3D cam, bool apuntando)
    {
        var a = p.Observado;
        var f = a.Frente;
        var r = new Vector3(-MathF.Cos(a.Yaw), 0, MathF.Sin(a.Yaw));
        var u = Vector3.Cross(r, f);
        // escala diminuta y pegada a la camara para que no atraviese paredes; se corrige con el fov
        float fov = MathF.Tan(cam.FovY * MathF.PI / 360) / MathF.Tan(40 * MathF.PI / 180);
        Vector3 P(float x, float y, float z) => cam.Position + (r * x * fov + u * y * fov + f * z) * 0.25f;
        void C(float x, float y, float z, float sx, float sy, float sz, Color c, Tex t = Tex.Blindaje, bool b = false)
            => Arte.Caja(P(x, y, z), r, u, f, new Vector3(sx * fov, sy * fov, sz) * 0.25f, t, c, 0, b);
        var negro = new Color(55, 58, 70, 255); var metal = new Color(120, 128, 145, 255);
        var traje = ColorPiloto(p, a);

        if (a.Veh is { } v)
        {
            if (!v.EsTitan) return;
            var c = Mechas.Lista[v.Clase];
            float bob = MathF.Sin(v.Anim * 2) * 0.02f;
            foreach (int s in new[] { -1, 1 })
            {
                var w = Datos.Armas[s < 0 ? c.A : c.B];
                C(s * 0.95f, -0.65f + bob, 1.3f, 0.36f, 0.34f, 0.8f, c.Color);
                C(s * 0.95f, -0.62f + bob, 1.95f, 0.16f, 0.16f, 0.8f, negro, Tex.Metal);
                C(s * 0.95f, -0.42f + bob, 1.3f, 0.1f, 0.05f, 0.6f, w.Color, Tex.Luz, true);
            }
            return;
        }
        var arma = a.Arma;
        float anda = a.EnSuelo ? MathF.Sin(a.Anim) * 0.018f : 0;
        float retro = a.Retroceso * a.Retroceso * 0.12f;
        if (arma == null)
        {
            float g = MathF.Max(0, a.Golpe - 0.3f) * 2.2f;
            C(0.45f - g, -0.45f + anda, 1.1f + g * 0.5f, 0.1f, 0.14f, 0.3f, traje);
            C(0.45f - g, -0.4f + anda, 1.45f + g * 0.5f, 0.04f, 0.12f, 0.5f, new Color(120, 230, 255, 255), Tex.Luz, true);
            return;
        }
        if (apuntando && arma.Def.Zoom >= 3) return;          // mira telescopica: la dibuja el HUD
        float x = apuntando ? 0 : 0.42f, y = (apuntando ? -0.235f : -0.42f) + (apuntando ? anda * 0.2f : anda);
        float k = a.Recargando > 0 ? MathF.Sin(Math.Clamp(1 - a.Recargando / arma.Recarga, 0, 1) * MathF.PI) : 0;
        float baja = MathF.Max(0, a.CambioArma) * 1.4f + k * 0.18f + (a.CuraEnUso >= 0 ? 0.5f : 0);
        y -= baja;
        var id = arma.Def.Id;
        var cuerpo = Raylib.ColorLerp(Datos.ColorRareza[(int)arma.Rareza], negro, 0.45f);
        var luz = arma.Def.Color;
        float z = 1.15f - retro;
        void Arma(float dx, float dy, float dz, float sx, float sy, float sz, Color c, Tex t = Tex.Metal, bool b = false) => C(x + dx, y + dy, z + dz, sx, sy, sz, c, t, b);
        void Mira() { Arma(0, 0.13f, -0.15f, 0.025f, 0.06f, 0.03f, negro); Arma(0, 0.16f, -0.15f, 0.012f, 0.012f, 0.012f, new Color(255, 70, 60, 255), Tex.Luz, true); Arma(0, 0.12f, 0.45f, 0.012f, 0.05f, 0.02f, negro); }
        switch (id)
        {
            case "pistola" or "magnum":
                Arma(0, 0.02f, 0, 0.1f, 0.13f, 0.42f, cuerpo, Tex.Blindaje); Arma(0, -0.14f, -0.13f, 0.09f, 0.2f, 0.11f, negro);
                if (id == "magnum") { Arma(0, 0, 0.04f, 0.14f, 0.14f, 0.14f, metal); Arma(0, 0.04f, 0.32f, 0.06f, 0.06f, 0.26f, metal); }
                Mira();
                break;
            case "escopeta":
                Arma(0, 0, -0.1f, 0.15f, 0.15f, 0.45f, cuerpo, Tex.Blindaje); Arma(0, 0.03f, 0.45f, 0.09f, 0.08f, 0.75f, negro);
                Arma(0, -0.06f, 0.4f + retro * 2, 0.11f, 0.08f, 0.28f, new Color(150, 100, 60, 255), Tex.Caja); Mira();
                break;
            case "sniper" or "dmr":
                Arma(0, 0, -0.1f, 0.12f, 0.16f, 0.6f, cuerpo, Tex.Blindaje); Arma(0, 0.02f, 0.62f, 0.05f, 0.05f, 0.95f, negro);
                Arma(0, 0.16f, -0.05f, 0.09f, 0.09f, 0.42f, negro); Arma(0, 0.16f, 0.17f, 0.11f, 0.11f, 0.03f, luz, Tex.Luz, true);
                Arma(0, -0.14f - k * 0.25f, 0, 0.07f, 0.14f, 0.12f, negro);
                break;
            case "cohete" or "lanzagranadas":
                Arma(0, 0.02f, 0.1f, 0.26f, 0.26f, 0.9f, cuerpo, Tex.Caja); Arma(0, 0.02f, 0.58f, 0.2f, 0.2f, 0.06f, negro);
                Arma(0, -0.2f, -0.1f, 0.09f, 0.2f, 0.11f, negro); Arma(0, 0.17f, 0.1f, 0.05f, 0.05f, 0.4f, luz, Tex.Luz, true);
                break;
            case "plasma" or "riel":
                Arma(0, 0, -0.1f, 0.14f, 0.15f, 0.55f, cuerpo, Tex.Blindaje);
                Arma(-0.05f, 0.01f, 0.45f, 0.035f, 0.1f, 0.6f, negro); Arma(0.05f, 0.01f, 0.45f, 0.035f, 0.1f, 0.6f, negro);
                float carga = arma.Balas / (float)Math.Max(1, arma.Cargador);
                Arma(0, 0.01f, 0.2f + carga * 0.25f, 0.03f, 0.04f, 0.1f + carga * 0.5f, luz, Tex.Luz, true); Mira();
                break;
            default:
                float gordo = id == "lmg" ? 1.25f : 1;
                Arma(0, 0, -0.05f, 0.13f * gordo, 0.15f * gordo, id == "smg" ? 0.45f : 0.62f, cuerpo, Tex.Blindaje);
                Arma(0, 0.02f, id == "smg" ? 0.34f : 0.5f, 0.07f, 0.07f, id == "smg" ? 0.3f : 0.55f, negro);
                if (id == "lmg") Arma(0, -0.15f - k * 0.2f, 0.02f, 0.2f, 0.16f, 0.2f, new Color(110, 120, 80, 255), Tex.Caja);
                else Arma(0, -0.16f - k * 0.3f, 0.05f, 0.07f, 0.2f, 0.1f, negro);
                Arma(0, -0.13f, -0.22f, 0.08f, 0.16f, 0.09f, negro); Arma(0, -0.01f, -0.45f, 0.1f, 0.12f, 0.22f, negro);
                Arma(0.075f, 0.01f, 0.05f, 0.012f, 0.035f, 0.3f, luz, Tex.Luz, true); Mira();
                break;
        }
        if (arma.Acc[(int)Acc.Silenciador]) Arma(0, 0.02f, id is "sniper" or "dmr" ? 1.14f : 0.82f, 0.09f, 0.09f, 0.26f, negro);
        if (!apuntando) { C(x + 0.02f, y - 0.19f, z - 0.3f, 0.13f, 0.13f, 0.3f, traje); C(x - 0.09f, y - 0.14f, z + 0.14f, 0.1f, 0.09f, 0.14f, traje); }
        else C(x, y - 0.24f, z - 0.3f, 0.13f, 0.13f, 0.3f, traje);
        if (a.Cadencia > 0.6f / arma.Def.Cadencia && a.Retroceso > 0.6f && !arma.Acc[(int)Acc.Silenciador])
            C(x, y + 0.02f, z + (id is "sniper" or "dmr" ? 1.15f : 0.85f), 0.1f, 0.1f, 0.06f, new Color(255, 225, 120, 255), Tex.Luz, true);
    }
}
