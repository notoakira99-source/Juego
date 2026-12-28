using System.Numerics;
using Raylib_cs;

namespace Titanes;

// Controles táctiles: cada botón simula una tecla del juego de PC
static class Tactil
{
    public static bool Activo = OperatingSystem.IsAndroid();
    public static Vector2 Mover, Mirada;
    // x, y en fracciones del alto; x negativa = desde la derecha
    static readonly (string n, KeyboardKey k, float x, float y, float r)[] juego =
    {
        ("FUEGO", KeyboardKey.J, -.22f, .70f, .11f), ("MIRA", KeyboardKey.K, -.20f, .46f, .07f),
        ("SALTO", KeyboardKey.Space, -.08f, .56f, .07f), ("AGACH", KeyboardKey.C, -.08f, .76f, .07f),
        ("RECAR", KeyboardKey.R, -.40f, .86f, .06f), ("USAR", KeyboardKey.E, -.40f, .62f, .07f),
        ("ARMA", KeyboardKey.Y, -.56f, .90f, .06f), ("GOLPE", KeyboardKey.X, -.08f, .92f, .06f),
        ("CURA", KeyboardKey.Four, .55f, .91f, .06f), ("OTRA", KeyboardKey.Three, .70f, .91f, .05f),
        ("GRAN", KeyboardKey.G, -.08f, .36f, .06f), ("TACT", KeyboardKey.Q, -.23f, .28f, .06f),
        ("TITAN", KeyboardKey.F, -.38f, .36f, .06f), ("PAUSA", KeyboardKey.P, .08f, .08f, .05f),
        ("MAPA", KeyboardKey.M, .21f, .08f, .05f), ("MOCH", KeyboardKey.Tab, .34f, .08f, .05f),
    };
    static readonly (string n, KeyboardKey k, float x, float y, float r)[] volver = { ("X", KeyboardKey.Escape, .07f, .07f, .05f) };
    static (string n, KeyboardKey k, float x, float y, float r)[] visibles = Array.Empty<(string, KeyboardKey, float, float, float)>();
    static HashSet<KeyboardKey> ahora = new(), antes = new();
    static Dictionary<int, Vector2> dedos = new();
    static int palanca = -1;
    static Vector2 origen;

    public static bool Mantenida(KeyboardKey k) => ahora.Contains(k);
    public static bool Pulsada(KeyboardKey k) => ahora.Contains(k) && !antes.Contains(k);

    static Vector2 Centro(float x, float y) => new((x < 0 ? Raylib.GetScreenWidth() : 0) + x * Raylib.GetScreenHeight(), y * Raylib.GetScreenHeight());

    public static void Actualizar(bool jugando, bool panel)
    {
        if (!Activo) return;
        (antes, ahora) = (ahora, antes); ahora.Clear();
        Mover = Mirada = Vector2.Zero;
        visibles = jugando ? juego : panel ? volver : Array.Empty<(string, KeyboardKey, float, float, float)>();
        float alto = Raylib.GetScreenHeight();
        var nuevos = new Dictionary<int, Vector2>();
        for (int i = 0; i < Raylib.GetTouchPointCount(); i++)
        {
            int id = Raylib.GetTouchPointId(i);
            var p = Raylib.GetTouchPosition(i);
            bool previo = dedos.TryGetValue(id, out var ant);
            nuevos[id] = p;
            if (jugando && !previo && p.X < Raylib.GetScreenWidth() * .4f && p.Y > alto * .3f) { palanca = id; origen = p; }
            if (jugando && id == palanca)
            {
                var d = (p - origen) / (alto * .15f);
                if (d.Length() > 1) d = Vector2.Normalize(d);
                Mover = new(d.X, -d.Y);
                continue;
            }
            bool boton = false;
            foreach (var b in visibles)
                if (Vector2.Distance(p, Centro(b.x, b.y)) < b.r * alto) { ahora.Add(b.k); boton = true; }
            // arrastrar mueve la cámara, incluso desde el botón de fuego
            if (jugando && previo && (!boton || ahora.Contains(KeyboardKey.J))) Mirada += (p - ant) * (720 / alto);
        }
        if (!nuevos.ContainsKey(palanca)) palanca = -1;
        dedos = nuevos;
    }

    public static void Dibujar()
    {
        if (!Activo) return;
        float alto = Raylib.GetScreenHeight();
        foreach (var b in visibles)
        {
            var c = Centro(b.x, b.y);
            Raylib.DrawCircleV(c, b.r * alto, new Color(255, 255, 255, ahora.Contains(b.k) ? 90 : 40));
            int t = (int)(alto * .025f);
            Raylib.DrawText(b.n, (int)c.X - Raylib.MeasureText(b.n, t) / 2, (int)c.Y - t / 2, t, Color.White);
        }
        if (palanca >= 0)
        {
            Raylib.DrawCircleV(origen, alto * .15f, new Color(255, 255, 255, 30));
            Raylib.DrawCircleV(origen + new Vector2(Mover.X, -Mover.Y) * alto * .15f, alto * .05f, new Color(255, 255, 255, 90));
        }
    }
}
