using System.Numerics;
using Raylib_cs;

namespace Titanes;

public class Bloque
{
    public Vector3 Min, Max;
    public Tex Tex;
    public Color Color;
    public int Marca;            // sello para no repetir pruebas de rayo
    public Vector3 Centro => (Min + Max) * 0.5f;
    public Vector3 Tam => Max - Min;
}

public class Adorno { public Vector3 Pos, Tam; public Tex Tex; public Color Color; public bool Brillo; }
public class Tirolina { public Vector3 A, B; }

/// La isla: bloques solidos en una rejilla, adornos, y puntos donde aparece cada cosa.
public class Mapa
{
    public readonly List<Bloque> Bloques = new();
    public readonly List<Adorno> Adornos = new();
    public readonly List<Tirolina> Tirolinas = new();
    public readonly List<Vector3> Saltadores = new();
    public readonly List<Vector3> PuntosBotin = new();
    public readonly List<Vector3> PuntosCofre = new();
    public readonly List<Vector3> Tiendas = new();
    public readonly List<Vector3> Balizas = new();
    public readonly List<Vector3> PuntosVehiculo = new();
    public readonly List<(float x0, float z0, float x1, float z1)> Caminos = new();
    public readonly List<(float x, float z, float r)> Lava = new();
    public Vector3 Gulag = new(0, 0, -520);

    const float Casilla = 12;
    const float Origen = -600;
    const int N = 100;
    readonly List<Bloque>[] rejilla = new List<Bloque>[N * N];
    int sello;
    readonly Random azar;

    static Color C(int r, int g, int b) => new(r, g, b, 255);
    static int I(float v) => Math.Clamp((int)((v - Origen) / Casilla), 0, N - 1);

    public Mapa(int semilla)
    {
        azar = new Random(semilla);
        float L = Datos.Lado;
        // muralla exterior
        Poner(-L - 4, -L - 4, L + 4, -L, 0, 30, Tex.Roca, C(110, 105, 100));
        Poner(-L - 4, L, L + 4, L + 4, 0, 30, Tex.Roca, C(110, 105, 100));
        Poner(-L - 4, -L, -L, L, 0, 30, Tex.Roca, C(110, 105, 100));
        Poner(L, -L, L + 4, L, 0, 30, Tex.Roca, C(110, 105, 100));

        // caminos en cuadricula que unen las regiones
        foreach (int k in new[] { -1, 0, 1 })
        {
            float c = k * Datos.Celda;
            Caminos.Add((c - 5, -L, c + 5, L));
            Caminos.Add((-L, c - 5, L, c + 5));
        }
        foreach (var r in Datos.Regiones) Region(r);
        Gulagear();

        foreach (var p in new[] { new Vector3(14, 0, 14), new(206, 0, -206), new(-206, 0, -14), new(14, 0, 234), new(-206, 0, 206), new(234, 0, 206), new(-14, 0, -234) })
            Tiendas.Add(Despejar(p, 3));
        foreach (var p in new[] { new Vector3(-14, 0, -14), new(234, 0, 14), new(-234, 0, -206), new(-14, 0, 206), new(206, 0, -234), new(-206, 0, 14) })
            Balizas.Add(Despejar(p, 3));
        for (int i = 0; i < 26; i++)
        {
            float linea = (i % 3 - 1) * Datos.Celda, t = -L + 30 + (float)azar.NextDouble() * (2 * L - 60);
            PuntosVehiculo.Add(Despejar(i % 2 == 0 ? new(linea, 0, t) : new(t, 0, linea), 3));
        }
    }

    Vector3 Despejar(Vector3 p, float radio)
    {
        for (int i = 0; i < 60 && Choca(p, radio, 3, 0.1f); i++)
            p += new Vector3(azar.Next(-6, 7), 0, azar.Next(-6, 7));
        return p;
    }

    public void Poner(float x0, float z0, float x1, float z1, float y0, float y1, Tex t, Color c)
    {
        var b = new Bloque { Min = new(x0, y0, z0), Max = new(x1, y1, z1), Tex = t, Color = c };
        Bloques.Add(b);
        for (int i = I(x0); i <= I(x1); i++)
            for (int k = I(z0); k <= I(z1); k++)
                (rejilla[i * N + k] ??= new()).Add(b);
    }

    void Caja(float x, float z, float w, float d, float h, Tex t, Color c, float y = 0) => Poner(x - w / 2, z - d / 2, x + w / 2, z + d / 2, y, y + h, t, c);
    void Deco(float x, float y, float z, float sx, float sy, float sz, Tex t, Color c, bool brillo = false)
        => Adornos.Add(new Adorno { Pos = new(x, y, z), Tam = new(sx, sy, sz), Tex = t, Color = c, Brillo = brillo });

    bool Ocupado(float x, float z, float w, float d, float margen = 2)
    {
        foreach (var c in Caminos) if (x + w / 2 > c.x0 - 1 && x - w / 2 < c.x1 + 1 && z + d / 2 > c.z0 - 1 && z - d / 2 < c.z1 + 1) return true;
        for (int i = I(x - w / 2 - margen); i <= I(x + w / 2 + margen); i++)
            for (int k = I(z - d / 2 - margen); k <= I(z + d / 2 + margen); k++)
                if (rejilla[i * N + k] is { } l)
                    foreach (var b in l)
                        if (x + w / 2 + margen > b.Min.X && x - w / 2 - margen < b.Max.X && z + d / 2 + margen > b.Min.Z && z - d / 2 - margen < b.Max.Z) return true;
        return Lava.Any(l => MathF.Abs(x - l.x) < l.r + w / 2 && MathF.Abs(z - l.z) < l.r + d / 2);
    }

    /// Casa con dos puertas; "pisos" 2 añade entrepiso y escalera exterior hasta la azotea.
    void Casa(float x, float z, float w, float d, Color color, Tex tex, bool azotea)
    {
        const float h = 4.2f, g = 0.6f, puerta = 3.2f;
        float x0 = x - w / 2, x1 = x + w / 2, z0 = z - d / 2, z1 = z + d / 2;
        // frente y fondo con puerta centrada
        foreach (var zz in new[] { z0, z1 - g })
        {
            Poner(x0, zz, x - puerta / 2, zz + g, 0, h, tex, color);
            Poner(x + puerta / 2, zz, x1, zz + g, 0, h, tex, color);
            Poner(x - puerta / 2, zz, x + puerta / 2, zz + g, 3.1f, h, tex, color);
        }
        // laterales con ventana
        foreach (var xx in new[] { x0, x1 - g })
        {
            Poner(xx, z0 + g, xx + g, z - 1.2f, 0, h, tex, color);
            Poner(xx, z + 1.2f, xx + g, z1 - g, 0, h, tex, color);
            Poner(xx, z - 1.2f, xx + g, z + 1.2f, 0, 1.0f, tex, color);
            Poner(xx, z - 1.2f, xx + g, z + 1.2f, 2.6f, h, tex, color);
        }
        Poner(x0, z0, x1, z1, h, h + 0.4f, Tex.Metal, Osc(color, 0.6f));
        if (azotea)
        {
            // escalera lateral de 5 peldaños
            for (int i = 0; i < 5; i++) Poner(x1, z0 + i * 1.3f, x1 + 1.8f, z0 + (i + 1) * 1.3f, 0, (i + 1) * 0.92f, Tex.Rejilla, C(150, 150, 165));
            Poner(x0, z0, x1, z0 + 0.3f, h + 0.4f, h + 1.4f, tex, color);
            Poner(x0, z1 - 0.3f, x1, z1, h + 0.4f, h + 1.4f, tex, color);
            PuntosBotin.Add(new(x, h + 0.4f, z));
        }
        PuntosBotin.Add(new(x - w * 0.25f, 0, z - d * 0.2f));
        PuntosBotin.Add(new(x + w * 0.25f, 0, z + d * 0.2f));
        if (azar.Next(3) != 0) PuntosCofre.Add(new(x + (azar.Next(2) == 0 ? -1 : 1) * (w / 2 - 1.8f), 0, z + d / 2 - 1.8f));
    }

    static Color Osc(Color c, float k) => new((byte)(c.R * k), (byte)(c.G * k), (byte)(c.B * k), (byte)255);

    /// Torre alta con tirolina hacia abajo y plataforma de salto al pie.
    void Mirador(float x, float z, Color color, float alto)
    {
        Caja(x, z, 4, 4, alto, Tex.Edificio, color);
        Caja(x, z, 7, 7, 0.5f, Tex.Metal, C(110, 110, 125), alto);
        PuntosBotin.Add(new(x + 1.5f, alto + 0.5f, z + 1.5f));
        PuntosCofre.Add(new(x - 1.8f, alto + 0.5f, z - 1.8f));
        Saltadores.Add(new(x + 5.5f, 0, z));
        float dx = azar.Next(2) == 0 ? -45 : 45, dz = azar.Next(2) == 0 ? -45 : 45;
        Tirolinas.Add(new Tirolina { A = new(x, alto + 2.8f, z), B = new(x + dx, 2.4f, z + dz) });
        Deco(x, alto + 2.2f, z, 0.25f, 3.4f, 0.25f, Tex.Metal, Color.White);
        Deco(x + dx, 1.4f, z + dz, 0.3f, 2.8f, 0.3f, Tex.Metal, Color.White);
    }

    void Region(Region r)
    {
        float cx = r.Centro.X, cz = r.Centro.Z;
        var (tex, pared) = r.Bioma switch
        {
            0 => (Tex.Ventanas, C(215, 215, 200)), 1 => (Tex.Metal, C(120, 170, 210)), 2 => (Tex.Metal, C(190, 130, 90)),
            3 => (Tex.Edificio, C(165, 140, 125)), 4 => (Tex.Edificio, C(235, 200, 140)), 5 => (Tex.Caja, C(150, 130, 80)),
            6 => (Tex.Blindaje, C(150, 170, 200)), 7 => (Tex.Ventanas, C(150, 110, 200)), _ => (Tex.Blindaje, C(140, 90, 85)),
        };
        // estructura principal de cada region (antes que las casas)
        switch (r.Bioma)
        {
            case 0:
                Mirador(cx + 26, cz + 26, C(120, 130, 160), 16);
                foreach (int s in new[] { -1, 1 })
                {
                    Caja(cx + s * 40, cz - 40, 16, 1.2f, 4, Tex.Blindaje, C(110, 130, 170));
                    Deco(cx + s * 40, 7, cz - 40, 0.3f, 6, 0.3f, Tex.Metal, Color.White);
                    Deco(cx + s * 40 + 1.6f, 9, cz - 40, 3, 1.8f, 0.2f, Tex.Luz, C(80, 160, 255), true);
                }
                break;
            case 1:
                foreach (int k in new[] { -1, 1 })
                {
                    Mirador(cx + k * 45, cz - 45, C(200, 170, 60), 18);
                    for (int i = 0; i < 9; i++)
                    {
                        float x = cx + k * (18 + i % 3 * 14), z = cz + 20 + i / 3 * 12;
                        var col = azar.Next(3) switch { 0 => C(200, 80, 60), 1 => C(70, 130, 180), _ => C(90, 160, 100) };
                        Caja(x, z, 10, 4, 3, Tex.Rejilla, col);
                        if (azar.Next(3) == 0) Caja(x, z, 10, 4, 3, Tex.Rejilla, col, 3);
                        if (azar.Next(3) == 0) PuntosBotin.Add(new(x, 0, z + 4));
                    }
                }
                break;
            case 2:
                for (int i = 0; i < 6; i++)
                {
                    float x = cx + (i % 3 - 1) * 34, z = cz + (i / 3 == 0 ? -42 : 42);
                    Caja(x, z, 9, 9, 10 + azar.Next(5), Tex.Metal, C(190, 140, 100));
                    Deco(x, 17, z, 2, 6, 2, Tex.Franjas, Color.White);
                }
                Mirador(cx + 14, cz + 14, C(150, 120, 90), 14);
                break;
            case 3:
                for (int i = 0; i < 22; i++)
                {
                    float x = cx + azar.Next(-60, 60), z = cz + azar.Next(-60, 60), w = azar.Next(2) == 0 ? 2 : 10;
                    if (!Ocupado(x, z, w, 12 - w)) Caja(x, z, w, 12 - w, azar.Next(2, 9), Tex.Edificio, C(150, 130, 120));
                }
                Mirador(cx - 20, cz + 30, C(150, 130, 120), 20);
                break;
            case 4:
                Mirador(cx + 30, cz - 30, C(200, 150, 90), 15);
                for (int i = 0; i < 16; i++)
                {
                    float x = cx + azar.Next(-90, 90), z = cz + azar.Next(-90, 90);
                    if (!Ocupado(x, z, 8, 8)) Caja(x, z, azar.Next(4, 9), azar.Next(4, 9), azar.Next(2, 10), Tex.Roca, C(200, 120, 75));
                }
                break;
            case 7:
                foreach (int x in new[] { -52, -26, 26, 52 })
                    foreach (int z in new[] { -52, 52 })
                    {
                        float h = azar.Next(12, 24);
                        Caja(cx + x, cz + z, 10, 10, h, Tex.Ventanas, C(100, 80, 160));
                        var luz = azar.Next(3) switch { 0 => C(255, 60, 200), 1 => C(60, 240, 255), _ => C(255, 220, 60) };
                        Deco(cx + x, h * 0.6f, cz + z, 10.4f, 0.6f, 10.4f, Tex.Luz, luz, true);
                        Deco(cx + x, h + 1.5f, cz + z, 0.4f, 3, 0.4f, Tex.Luz, luz, true);
                    }
                Mirador(cx + 18, cz + 18, C(100, 80, 160), 18);
                break;
            case 8:
                for (int i = 0; i < 7; i++)
                {
                    float x = cx + azar.Next(-70, 70), z = cz + azar.Next(-70, 70);
                    if (!Ocupado(x, z, 12, 12, 1)) Lava.Add((x, z, azar.Next(4, 8)));
                }
                for (int i = 0; i < 6; i++) Caja(cx - 62, cz - 62, 24 - i * 4, 24 - i * 4, 1.1f, Tex.Roca, C(110, 70, 68), i * 1.0f);
                PuntosCofre.Add(new(cx - 62, 6.1f, cz - 62));
                Mirador(cx + 34, cz + 34, C(120, 80, 80), 14);
                break;
        }

        // pueblo central: casas en anillo
        for (int i = 0, puestas = 0; i < 90 && puestas < 9; i++)
        {
            float w = azar.Next(10, 15), d = azar.Next(10, 14);
            float x = cx + azar.Next(-62, 62), z = cz + azar.Next(-62, 62);
            if (Ocupado(x, z, w + 4, d, 3)) continue;
            Casa(x, z, w, d, pared, tex, azar.Next(2) == 0);
            puestas++;
        }
        // relleno exterior: cabañas, cajas, rocas y arboles
        for (int i = 0, puestos = 0; i < 400 && puestos < 58; i++)
        {
            float x = cx + azar.Next(-106, 106), z = cz + azar.Next(-106, 106);
            if (MathF.Abs(x) > Datos.Lado - 6 || MathF.Abs(z) > Datos.Lado - 6) continue;
            int tipo = azar.Next(12);
            if (Ocupado(x, z, 9, 9)) continue;
            puestos++;
            if (tipo == 0) { Casa(x, z, 9, 9, pared, tex, false); continue; }
            if (tipo < 4)
            {
                Caja(x, z, 2.5f, 2.5f, 1.8f, Tex.Caja, C(200, 150, 90));
                if (azar.Next(2) == 0) Caja(x + 2.5f, z, 2.5f, 2.5f, 1.1f, Tex.Caja, C(190, 140, 85));
                if (azar.Next(3) == 0) PuntosBotin.Add(new(x, 0, z + 2.5f));
                continue;
            }
            bool arbol = r.Bioma is 5 or 6 ? tipo > 5 : r.Bioma is 0 or 3 && tipo > 9;
            if (arbol)
            {
                float h = azar.Next(6, 11);
                Caja(x, z, 1.4f, 1.4f, h, Tex.Edificio, C(120, 80, 50));
                var hoja = r.Bioma == 6 ? C(150, 200, 190) : C(70, 140, 60);
                Deco(x, h + 0.8f, z, 6, 2.6f, 6, Tex.Roca, hoja);
                Deco(x, h + 3, z, 3.5f, 2.2f, 3.5f, Tex.Roca, hoja);
            }
            else
            {
                var roca = r.Bioma switch { 4 => C(200, 120, 75), 6 => C(190, 215, 240), 8 => C(100, 70, 75), 7 => C(100, 90, 130), _ => C(140, 135, 125) };
                float w = azar.Next(3, 8), d = azar.Next(3, 8);
                Caja(x, z, w, d, azar.Next(1, 5) + 0.5f, Tex.Roca, roca);
            }
        }
    }

    void Gulagear()
    {
        var o = Gulag;
        var gris = C(90, 90, 100);
        Caja(o.X, o.Z - 22, 46, 2, 10, Tex.Blindaje, gris); Caja(o.X, o.Z + 22, 46, 2, 10, Tex.Blindaje, gris);
        Caja(o.X - 22, o.Z, 2, 42, 10, Tex.Blindaje, gris); Caja(o.X + 22, o.Z, 2, 42, 10, Tex.Blindaje, gris);
        Caja(o.X, o.Z, 9, 1.5f, 3, Tex.Caja, C(180, 140, 90));
        foreach (int s in new[] { -1, 1 })
        {
            Caja(o.X + s * 10, o.Z + s * 6, 2.5f, 6, 2.2f, Tex.Caja, C(180, 140, 90));
            Caja(o.X + s * 9, o.Z - s * 9, 4, 2, 1.1f, Tex.Rejilla, C(150, 150, 165));
        }
    }

    // ------------------------------------------------------------- consultas
    public bool Choca(Vector3 pos, float radio, float altura, float escalon)
    {
        for (int i = I(pos.X - radio); i <= I(pos.X + radio); i++)
            for (int k = I(pos.Z - radio); k <= I(pos.Z + radio); k++)
                if (rejilla[i * N + k] is { } l)
                    foreach (var b in l)
                        if (pos.X + radio > b.Min.X && pos.X - radio < b.Max.X && pos.Z + radio > b.Min.Z && pos.Z - radio < b.Max.Z
                            && pos.Y + escalon < b.Max.Y && pos.Y + altura > b.Min.Y) return true;
        return false;
    }

    public float Piso(Vector3 pos, float radio, float escalon = 1.1f)
    {
        float y = 0;
        for (int i = I(pos.X - radio); i <= I(pos.X + radio); i++)
            for (int k = I(pos.Z - radio); k <= I(pos.Z + radio); k++)
                if (rejilla[i * N + k] is { } l)
                    foreach (var b in l)
                        if (pos.X + radio > b.Min.X && pos.X - radio < b.Max.X && pos.Z + radio > b.Min.Z && pos.Z - radio < b.Max.Z
                            && b.Max.Y <= pos.Y + escalon && b.Max.Y > y) y = b.Max.Y;
        return y;
    }

    /// Distancia del rayo a la caja, o -1 si no la toca.
    public static float RayoCaja(Vector3 o, Vector3 d, Vector3 min, Vector3 max)
    {
        float t0 = 0, t1 = float.MaxValue;
        for (int i = 0; i < 3; i++)
        {
            float oi = i == 0 ? o.X : i == 1 ? o.Y : o.Z, di = i == 0 ? d.X : i == 1 ? d.Y : d.Z;
            float a = i == 0 ? min.X : i == 1 ? min.Y : min.Z, b = i == 0 ? max.X : i == 1 ? max.Y : max.Z;
            if (MathF.Abs(di) < 1e-6f) { if (oi < a || oi > b) return -1; continue; }
            float ta = (a - oi) / di, tb = (b - oi) / di;
            if (ta > tb) (ta, tb) = (tb, ta);
            t0 = MathF.Max(t0, ta); t1 = MathF.Min(t1, tb);
            if (t0 > t1) return -1;
        }
        return t0;
    }

    /// Distancia hasta el primer solido (o el suelo) a lo largo de d, como mucho max.
    public float Rayo(Vector3 o, Vector3 d, float max)
    {
        float mejor = max;
        if (d.Y < -1e-4f) { float t = -o.Y / d.Y; if (t >= 0 && t < mejor) mejor = t; }
        sello++;
        // recorrido DDA por la rejilla
        int i = I(o.X), k = I(o.Z);
        int si = d.X > 0 ? 1 : -1, sk = d.Z > 0 ? 1 : -1;
        float dx = MathF.Abs(d.X) < 1e-6f ? 1e9f : Casilla / MathF.Abs(d.X), dz = MathF.Abs(d.Z) < 1e-6f ? 1e9f : Casilla / MathF.Abs(d.Z);
        float nx = MathF.Abs(d.X) < 1e-6f ? 1e9f : (Origen + (i + (d.X > 0 ? 1 : 0)) * Casilla - o.X) / d.X;
        float nz = MathF.Abs(d.Z) < 1e-6f ? 1e9f : (Origen + (k + (d.Z > 0 ? 1 : 0)) * Casilla - o.Z) / d.Z;
        float entrada = 0;
        while (entrada <= mejor && i >= 0 && i < N && k >= 0 && k < N)
        {
            if (rejilla[i * N + k] is { } l)
                foreach (var b in l)
                {
                    if (b.Marca == sello) continue;
                    b.Marca = sello;
                    float t = RayoCaja(o, d, b.Min, b.Max);
                    if (t >= 0 && t < mejor) mejor = t;
                }
            if (nx < nz) { entrada = nx; nx += dx; i += si; } else { entrada = nz; nz += dz; k += sk; }
        }
        return mejor;
    }

    public bool Ve(Vector3 a, Vector3 b)
    {
        var d = b - a; float l = d.Length();
        return l < 0.1f || Rayo(a, d / l, l) >= l - 0.2f;
    }

    public bool Quema(float x, float z)
    {
        foreach (var c in Lava) if (MathF.Abs(x - c.x) < c.r && MathF.Abs(z - c.z) < c.r) return true;
        return false;
    }
}
