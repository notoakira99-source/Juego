using System.Numerics;
using Raylib_cs;

namespace Titanes;

/// Modelos construidos con piezas texturizadas (cajas, troncos y cilindros).
/// Coordenadas locales: x derecha, y arriba, z frente.
public static partial class Modelos
{
    /// De 0 a 1 el modelo se va armando de abajo arriba; negativo = completo.
    public static float Ensamble = -1;
    /// Zona del mecha a resaltar: 0 ninguna, 1 cabeza, 2 torso, 3 brazo izquierdo, 4 brazo derecho, 5 piernas.
    public static int ZonaResaltada;
    /// El siguiente modelo de infanteria se dibuja tendido (derribado).
    public static bool Tumbado;

    partial struct Marco
    {
        public Vector3 O, R, U, F;
        public float E;
        public Color Tinte;
        public float Destello, Tiempo;
        public bool EsMecha;

        public Vector3 P(float x, float y, float z) => O + (R * x + U * y + F * z) * E;
        public Vector3 D(float x, float y, float z) => Vector3.Normalize(R * x + U * y + F * z);

        Color Mezclar(Color c)
        {
            float a = Tinte.A / 255f;
            c = new Color((byte)(c.R * Tinte.R / 255), (byte)(c.G * Tinte.G / 255), (byte)(c.B * Tinte.B / 255), (byte)(c.A * a));
            if (Destello > 0) c = new Color(255, 255, 255, (int)c.A);
            return c;
        }

        /// Aplica ensamblaje y resaltado a una pieza. Devuelve false si todavia no debe verse.
        bool Pieza(float x, float y, float z, ref Color c, ref bool brillo, out Vector3 desvio)
        {
            desvio = Vector3.Zero;
            c = Mezclar(c);
            if (Destello > 0) brillo = true;
            if (EsMecha && ZonaResaltada != 0 && Zona(x, y) == ZonaResaltada)
            {
                float k = 0.35f + 0.2f * MathF.Sin(Tiempo * 7);
                c = new Color((byte)(c.R + (255 - c.R) * k), (byte)(c.G + (230 - c.G) * k), (byte)(c.B + (90 - c.B) * k), c.A);
                brillo = true;
            }
            if (Ensamble < 0 || !EsMecha) return true;
            float azar = MathF.Abs(MathF.Sin(x * 12.9898f + y * 78.233f + z * 37.719f) * 43758.55f) % 1;
            float inicio = Math.Clamp(y / 5f, 0, 1) * 0.72f + azar * 0.08f;
            float p = (Ensamble - inicio) / 0.18f;
            if (p <= 0) return false;
            if (p >= 1) return true;
            float resto = (1 - p) * (1 - p);
            desvio = (R * (x >= 0 ? 1 : -1) * (3 + azar * 3) + U * (azar * 3 - 0.5f) + F * ((azar - 0.5f) * 8)) * resto * E;
            if (p > 0.82f) { c = new Color(255, 240, 180, (int)c.A); brillo = true; }   // chispazo al encajar
            return true;
        }

        static int Zona(float x, float y)
            => y < 2.15f && MathF.Abs(x) < 1.6f ? 5 : MathF.Abs(x) > 0.98f ? (x < 0 ? 3 : 4) : y > 3.9f ? 1 : 2;

        /// Caja alineada con el modelo.
        public void C(float x, float y, float z, float sx, float sy, float sz, Color c, Tex t = Tex.Blindaje, bool brillo = false)
        {
            if (!Pieza(x, y, z, ref c, ref brillo, out var d)) return;
            Arte.Caja(P(x, y, z) + d, R, U, F, new Vector3(sx, sy, sz) * E, t, c, 0, brillo);
        }

        /// Tronco de piramide: base (bx, bz), tapa (tx, tz), altura h; dz desplaza la tapa hacia delante.
        public void T(float x, float y, float z, float bx, float bz, float tx, float tz, float h, Color c, Tex t = Tex.Blindaje, float dz = 0, bool brillo = false)
        {
            if (!Pieza(x, y, z, ref c, ref brillo, out var d)) return;
            Arte.Tronco(P(x, y, z) + d, R, U, F, new Vector2(bx, bz) * E, new Vector2(tx, tz) * E, h * E, t, c, dz * E, brillo);
        }

        /// Cilindro. eje: 0 = x, 1 = y, 2 = z.
        public void Cil(float x, float y, float z, int eje, float r, float largo, Color c, Tex t = Tex.Metal, float r2 = -1, int lados = 8, bool brillo = false)
        {
            if (!Pieza(x, y, z, ref c, ref brillo, out var d)) return;
            var a = eje == 0 ? R : eje == 1 ? U : F;
            Arte.Cilindro(P(x, y, z) + d, a, r * E, (r2 < 0 ? r : r2) * E, largo * E, t, c, lados, brillo);
        }

        /// Segmento entre dos puntos locales, con grosor distinto en cada extremo.
        public void Seg(Vector3 a, Vector3 b, float wa, float da, float wb, float db, Color c, Tex t = Tex.Blindaje, bool brillo = false)
        {
            var m = (a + b) * 0.5f;
            if (!Pieza(m.X, m.Y, m.Z, ref c, ref brillo, out var d)) return;
            Vector3 wA = P(a.X, a.Y, a.Z) + d, wB = P(b.X, b.Y, b.Z) + d;
            var y = wB - wA; float l = y.Length();
            if (l < 0.001f) return;
            y /= l;
            var z = F - y * Vector3.Dot(F, y);
            z = z.LengthSquared() < 0.001f ? U : Vector3.Normalize(z);
            var x = Vector3.Cross(y, z);
            Arte.Tronco((wA + wB) * 0.5f, x, y, z, new Vector2(wa, da) * E, new Vector2(wb, db) * E, l, t, c, 0, brillo);
        }

        /// Rueda con llanta y marcas que giran.
        public void Rueda(float x, float y, float z, float r, float ancho, float giro)
        {
            Cil(x, y, z, 0, r, ancho, Negro, Tex.Rejilla, -1, 10);
            Cil(x + MathF.Sign(x) * ancho * 0.5f, y, z, 0, r * 0.5f, 0.12f, Metal, Tex.Metal, r * 0.35f);
            for (int i = 0; i < 3; i++)
            {
                float a = giro + i * MathF.Tau / 3;
                C(x + MathF.Sign(x) * (ancho * 0.5f + 0.09f), y + MathF.Sin(a) * r * 0.28f, z + MathF.Cos(a) * r * 0.28f, 0.05f, r * 0.14f, r * 0.14f, Negro, Tex.Metal);
            }
        }
    }

    static Color Osc(Color c, float k = 0.6f) => new((byte)Math.Min(255, c.R * k), (byte)Math.Min(255, c.G * k), (byte)Math.Min(255, c.B * k), c.A);
    static readonly Color Metal = new(125, 132, 148, 255), Negro = new(55, 58, 70, 255), Visor = new(90, 255, 230, 255), Rojo = new(255, 60, 60, 255), Fuego = new(255, 180, 60, 255),
        Claro = new(225, 230, 240, 255), Oro = new(245, 200, 70, 255);
    static Vector3 V(float x, float y, float z) => new(x, y, z);

    public static void Dibujar(Forma forma, Vector3 pos, float yaw, Color color, float anim, float altura, float destello, bool enemigo, byte alfa, float tiempo, int variante = 0)
    {
        var m = new Marco
        {
            O = pos,
            F = new(MathF.Sin(yaw), 0, MathF.Cos(yaw)),
            R = new(-MathF.Cos(yaw), 0, MathF.Sin(yaw)),
            U = Vector3.UnitY,
            E = 1,
            Tinte = new Color((byte)255, (byte)255, (byte)255, alfa),
            Destello = destello,
            Tiempo = tiempo,
        };
        var ojo = enemigo ? Rojo : Visor;
        var c = color; var o = Osc(color);

        switch (forma)
        {
            case Forma.Mecha:
            case Forma.Nemesis:
                m.E = altura / 4.6f; m.EsMecha = true; pintar = !enemigo;
                Mecha(ref m, forma, variante, c, o, ojo, anim, tiempo);
                break;
            case Forma.Piloto:
            case Forma.Soldado:
                if (Tumbado) { var f = m.F; m.F = -m.U; m.U = f; m.O += new Vector3(0, 0.35f, 0) - f * 0.9f; }
                else m.E = altura / 1.9f;
                Infanteria(ref m, c, o, ojo, anim);
                break;
            case Forma.Tanque: Tanque(ref m, c, o, ojo, anim); break;
            case Forma.Moto: Moto(ref m, c, o, tiempo); break;
            case Forma.Caza: Caza(ref m, c, o, tiempo); break;
            case Forma.Buggy: Buggy(ref m, c, o, anim); break;
            case Forma.Dron:
            case Forma.Kamikaze:
            case Forma.Reparador:
                Dron(ref m, forma, c, o, ojo, tiempo, pos);
                break;
            case Forma.Torreta: Torreta(ref m, c, o, ojo); break;
            case Forma.Artilleria: Artilleria(ref m, c, o, ojo, anim); break;
            case Forma.Helicoptero: Helicoptero(ref m, c, o, ojo, tiempo); break;
            case Forma.Bombardero: Bombardero(ref m, c, o, ojo, tiempo); break;
            case Forma.Arana: m.E = altura / 1.6f; Arana(ref m, c, o, ojo, anim, tiempo, altura > 3); break;
            case Forma.Coloso: Coloso(ref m, c, o, ojo, anim, tiempo); break;
            case Forma.Avispa: Avispa(ref m, c, o, ojo, tiempo); break;
            case Forma.Fortaleza: Fortaleza(ref m, c, o, ojo, anim, tiempo); break;
            case Forma.Escorpion: Escorpion(ref m, c, o, ojo, anim, tiempo); break;
            case Forma.Leviatan: Leviatan(ref m, c, o, ojo, tiempo); break;
            case Forma.Hidra: Hidra(ref m, c, o, ojo, anim, tiempo); break;
            case Forma.Camion: Camion(ref m, c, o, anim); break;
            case Forma.Generador: Generador(ref m, c, tiempo); break;
            case Forma.Base: Nucleo(ref m, c, tiempo); break;
        }
    }

    // ----------------------------------------------------------------- mecha
    public static int[] Pintura;            // piernas, torso, cabeza, brazos (0 = original)
    static bool pintar;
    public static readonly Color[] Paleta = { new(0,0,0,0), new(220,50,50,255), new(240,140,30,255), new(240,210,50,255), new(60,180,80,255), new(40,190,200,255), new(60,100,220,255), new(150,70,200,255), new(235,235,235,255), new(45,45,55,255) };
    static void Pintar(int parte, Color baseC, ref Color c, ref Color o, ref Color claro)
    {
        int i = pintar && Pintura != null ? Pintura[parte] : 0;
        c = i > 0 && i < Paleta.Length ? Paleta[i] : baseC;
        o = Osc(c); claro = Osc(c, 1.3f);
    }

    static void Mecha(ref Marco m, Forma forma, int v, Color c, Color o, Color ojo, float anim, float tiempo)
    {
        bool pesado = v == 2, ligero = v == 1 || v == 7, invertido = v is 1 or 5;     // piernas de ave
        float ancho = pesado ? 1.3f : ligero ? 0.82f : 1;
        float paso = MathF.Sin(anim);
        float bob = MathF.Abs(MathF.Cos(anim)) * 0.1f + MathF.Sin(tiempo * 2) * 0.015f;
        var claro = Osc(c, 1.3f); var baseC = c;

        Pintar(0, baseC, ref c, ref o, ref claro);
        // piernas articuladas
        foreach (int s in new[] { -1, 1 })
        {
            float f = paso * s, alza = MathF.Max(0, MathF.Cos(anim) * s) * 0.28f;
            var cadera = V(s * 0.55f * ancho, 2.18f + bob, 0);
            var tobillo = V(s * 0.72f * ancho, 0.38f + alza, f * 0.65f);
            var rodilla = V(s * 0.72f * ancho, 1.25f + alza * 0.5f + bob * 0.5f, f * 0.3f + (invertido ? -0.6f : 0.42f));
            m.Cil(cadera.X, cadera.Y, cadera.Z, 0, 0.27f * ancho, 0.5f, Metal);
            m.Seg(cadera, rodilla, 0.42f * ancho, 0.5f, 0.52f * ancho, 0.55f, o);
            m.Cil(rodilla.X, rodilla.Y, rodilla.Z, 0, 0.23f, 0.66f * ancho, Negro);
            m.T(rodilla.X, rodilla.Y + 0.05f, rodilla.Z + (invertido ? -0.22f : 0.27f), 0.42f * ancho, 0.14f, 0.3f * ancho, 0.1f, 0.5f, claro);
            m.Seg(rodilla, tobillo, 0.46f * ancho, 0.52f, 0.74f * ancho, 0.82f, c);
            m.Seg(Vector3.Lerp(cadera, rodilla, 0.25f) - V(0, 0, 0.36f), Vector3.Lerp(rodilla, tobillo, 0.55f) - V(0, 0, 0.36f), 0.11f, 0.11f, 0.11f, 0.11f, Metal, Tex.Metal);
            m.Cil(tobillo.X, tobillo.Y, tobillo.Z, 0, 0.17f, 0.82f * ancho, Metal);
            m.T(tobillo.X, 0.17f + alza, tobillo.Z + 0.14f, 0.86f * ancho, 1.25f, 0.66f * ancho, 0.75f, 0.34f, Negro, Tex.Metal, -0.14f);
            foreach (int d in new[] { -1, 1 })
                m.T(tobillo.X + d * 0.23f * ancho, 0.12f + alza, tobillo.Z + 0.86f, 0.3f * ancho, 0.42f, 0.22f * ancho, 0.16f, 0.24f, o, Tex.Blindaje, -0.1f);
        }

        Pintar(1, baseC, ref c, ref o, ref claro);
        // cintura y faldones
        m.T(0, 2.18f + bob, 0, 0.62f * ancho, 0.55f, 1.15f * ancho, 0.82f, 0.42f, Metal, Tex.Metal);
        m.T(0, 2.0f + bob, 0.45f, 0.32f, 0.12f, 0.5f, 0.16f, 0.62f, c);
        foreach (int s in new[] { -1, 1 }) m.T(s * 0.68f * ancho, 2.08f + bob, 0, 0.34f, 0.92f, 0.16f, 0.72f, 0.55f, o);
        m.Cil(0, 2.52f + bob, 0, 1, 0.34f * ancho, 0.3f, Negro, Tex.Rejilla);

        // torso: pecho ancho arriba
        m.T(0, 3.15f + bob, 0, 0.95f * ancho, 0.9f, 1.95f * ancho, 1.28f, 1.0f, c);
        m.T(0, 3.79f + bob, -0.04f, 1.95f * ancho, 1.28f, 1.35f * ancho, 0.9f, 0.28f, o);
        m.T(0, 3.32f + bob, 0.68f, 0.56f * ancho, 0.2f, 0.95f * ancho, 0.28f, 0.55f, claro, Tex.Blindaje, 0.05f);
        m.Cil(0, 3.3f + bob, 0.86f, 2, 0.2f, 0.1f, Metal);
        m.Cil(0, 3.3f + bob, 0.93f, 2, 0.12f + MathF.Sin(tiempo * 4) * 0.015f, 0.06f, ojo, Tex.Luz, -1, 8, true);
        foreach (int s in new[] { -1, 1 })
        {
            m.C(s * 0.62f * ancho, 3.34f + bob, 0.66f, 0.34f * ancho, 0.3f, 0.1f, Negro, Tex.Rejilla);
            m.C(s * 0.62f * ancho, 3.6f + bob, 0.64f, 0.34f * ancho, 0.07f, 0.1f, Color.White, Tex.Franjas);
            m.Seg(V(s * 0.3f, 2.45f + bob, 0.42f), V(s * 0.66f * ancho, 2.86f + bob, 0.5f), 0.1f, 0.1f, 0.1f, 0.1f, Metal, Tex.Metal);
        }

        // mochila y propulsores
        m.T(0, 3.25f + bob, -0.83f, 0.9f * ancho, 0.5f, 1.25f * ancho, 0.62f, 0.95f, Negro, Tex.Caja);
        foreach (int s in new[] { -1, 1 })
        {
            m.Cil(s * 0.42f * ancho, 2.82f + bob, -1.05f, 1, 0.24f, 0.45f, Metal, Tex.Metal, 0.16f);
            float llama = 0.22f + MathF.Abs(MathF.Sin(tiempo * 14 + s)) * 0.16f + MathF.Abs(paso) * 0.1f;
            m.Cil(s * 0.42f * ancho, 2.58f - llama * 0.5f + bob, -1.05f, 1, 0.02f, llama, Fuego, Tex.Luz, 0.14f, 6, true);
            m.Cil(s * 0.3f * ancho, 3.95f + bob, -0.85f, 1, 0.09f, 0.5f, Metal);
        }

        Pintar(2, baseC, ref c, ref o, ref claro);
        // cabeza
        m.Cil(0, 4.0f + bob, 0.05f, 1, 0.2f, 0.22f, Metal);
        m.T(0, 4.28f + bob, 0.12f, 0.66f, 0.72f, 0.82f, 0.78f, 0.34f, o);
        m.T(0, 4.57f + bob, 0.08f, 0.82f, 0.78f, 0.44f, 0.5f, 0.24f, c, Tex.Blindaje, -0.06f);
        m.C(0, 4.34f + bob, 0.52f, 0.62f, 0.13f, 0.06f, ojo, Tex.Luz, true);
        m.T(0, 4.14f + bob, 0.5f, 0.28f, 0.12f, 0.46f, 0.18f, 0.18f, Metal, Tex.Metal);
        foreach (int s in new[] { -1, 1 }) m.Cil(s * 0.45f, 4.34f + bob, 0.1f, 0, 0.14f, 0.12f, Negro);
        m.Seg(V(0.34f, 4.55f + bob, -0.1f), V(0.5f, 5.15f + bob, -0.3f), 0.07f, 0.07f, 0.03f, 0.03f, Metal, Tex.Metal);

        Pintar(3, baseC, ref c, ref o, ref claro);
        // brazos y armas
        foreach (int s in new[] { -1, 1 })
        {
            float ax = s * (1.32f * ancho + 0.05f), balanceo = -paso * s * 0.07f;
            m.Cil(s * 1.07f * ancho, 3.52f + bob, 0, 0, 0.3f, 0.45f, Negro);
            float hw = pesado ? 1.2f : ligero ? 0.66f : 0.92f;
            m.T(ax + s * 0.08f, 3.74f + bob, 0, hw, 1.18f, hw * 0.62f, 0.82f, 0.52f, c);
            m.T(ax + s * 0.08f, 4.07f + bob, 0, hw * 0.62f, 0.82f, hw * 0.3f, 0.45f, 0.16f, o);
            m.C(ax + s * 0.08f, 3.5f + bob, 0, hw + 0.05f, 0.1f, 1.22f, claro);
            m.C(ax + s * 0.08f, 3.82f + bob, 0.53f, hw * 0.45f, 0.16f, 0.08f, Color.White, Tex.Franjas);
            var codo = V(ax + s * 0.12f, 2.72f + bob, balanceo - 0.08f);
            m.Seg(V(ax, 3.45f + bob, 0), codo, 0.34f, 0.38f, 0.3f, 0.32f, Metal, Tex.Metal);
            m.Cil(codo.X, codo.Y, codo.Z, 0, 0.21f, 0.48f, Negro);
            float gz = balanceo;
            m.T(codo.X, 2.38f + bob, 0.5f + gz, 0.5f * ancho, 1.25f, 0.66f * ancho, 1.05f, 0.52f, o);
            m.C(codo.X, 2.69f + bob, 0.45f + gz, 0.22f, 0.1f, 0.85f, claro);
            m.C(codo.X + s * 0.31f * ancho, 2.42f + bob, 0.5f + gz, 0.06f, 0.1f, 0.8f, ojo, Tex.Luz, true);
            m.C(codo.X, 2.02f + bob, 0.38f + gz, 0.3f, 0.3f, 0.5f, Negro, Tex.Caja);
            if (Equipo is (var izq, var der, var pi, var pd)) ArmaBrazo(ref m, s < 0 ? izq : der, codo.X, 2.38f + bob, gz, anim, s < 0 ? pi : pd);
            else
            {
            if (s < 0)
            {
                // cañon rotativo
                m.Cil(codo.X, 2.36f + bob, 1.3f + gz, 2, 0.26f, 0.3f, Metal);
                for (int i = 0; i < 4; i++)
                {
                    float g = anim * 2 + i * MathF.PI / 2;
                    m.Cil(codo.X + MathF.Cos(g) * 0.14f, 2.36f + bob + MathF.Sin(g) * 0.14f, 1.85f + gz, 2, 0.065f, 0.85f, Negro);
                }
                m.Cil(codo.X, 2.36f + bob, 2.15f + gz, 2, 0.22f, 0.08f, Metal);
            }
            else
            {
                // cañon pesado con freno de boca
                m.Cil(codo.X, 2.38f + bob, 1.55f + gz, 2, 0.18f, 0.95f, Negro);
                m.Cil(codo.X, 2.38f + bob, 1.3f + gz, 2, 0.25f, 0.18f, Metal);
                m.C(codo.X, 2.38f + bob, 2.12f + gz, 0.46f, 0.3f, 0.26f, Metal, Tex.Rejilla);
                m.Cil(codo.X, 2.38f + bob, 2.27f + gz, 2, 0.11f, 0.05f, Negro);
            }
            }
        }
        Pintar(1, baseC, ref c, ref o, ref claro);
        // lanzamisiles de hombro
        m.T(-0.88f * ancho, 4.3f + bob, -0.3f, 0.62f, 0.85f, 0.62f, 0.95f, 0.46f, Negro, Tex.Caja);
        for (int i = 0; i < 4; i++)
            m.Cil(-0.88f * ancho + (i % 2 * 0.26f - 0.13f), 4.2f + i / 2 * 0.21f + bob, 0.18f, 2, 0.085f, 0.12f, Rojo);

        switch (v)
        {
            case 1:                                             // Colibri: alas y aletas
                foreach (int s in new[] { -1, 1 })
                {
                    float aleteo = MathF.Sin(tiempo * 3) * 0.08f;
                    m.Seg(V(s * 0.6f, 3.6f + bob, -1.05f), V(s * 2.9f, 4.5f + bob + aleteo, -1.35f), 0.6f, 0.14f, 0.2f, 0.05f, c);
                    m.Seg(V(s * 0.6f, 3.2f + bob, -1.05f), V(s * 2.4f, 2.9f + bob - aleteo, -1.4f), 0.4f, 0.1f, 0.12f, 0.04f, claro);
                    m.Seg(V(s * 0.35f, 4.6f + bob, 0), V(s * 0.6f, 5.25f + bob, -0.45f), 0.1f, 0.34f, 0.04f, 0.1f, c);
                }
                break;
            case 2:                                             // Goliat: escudos y cañones dorsales
                foreach (int s in new[] { -1, 1 })
                {
                    m.T(s * 2.45f, 3.2f + bob, 0.1f, 0.22f, 1.0f, 0.34f, 1.45f, 1.8f, c);
                    m.C(s * 2.64f, 3.2f + bob, 0.1f, 0.08f, 1.2f, 0.3f, Color.White, Tex.Franjas);
                    m.Cil(s * 0.55f, 4.55f + bob, -0.15f, 2, 0.2f, 2.2f, Negro);
                    m.Cil(s * 0.55f, 4.55f + bob, 0.95f, 2, 0.27f, 0.25f, Metal);
                    m.T(s * 0.94f, 0.95f, 0.42f, 0.66f, 0.24f, 0.46f, 0.16f, 0.85f, claro);
                }
                m.T(0, 4.1f + bob, -0.85f, 1.9f, 0.8f, 1.3f, 0.6f, 0.55f, o, Tex.Caja);
                break;
            case 3:                                             // Espectro: capucha, capa y cuchillas
                m.T(0, 4.7f + bob, -0.02f, 1.15f, 1.05f, 0.3f, 0.45f, 0.34f, Negro, Tex.Blindaje, -0.2f);
                foreach (int s in new[] { -1, 1 })
                {
                    m.Seg(V(s * 0.5f, 3.9f + bob, -0.75f), V(s * (0.8f + MathF.Sin(tiempo * 2 + s) * 0.1f), 1.5f + bob, -1.5f), 0.55f, 0.08f, 0.2f, 0.04f, o);
                    float bx = s * (1.32f + 0.05f + 0.55f);
                    m.Seg(V(bx, 2.35f + bob, 0.5f), V(bx + s * 0.15f, 2.0f + bob, 2.9f), 0.07f, 0.36f, 0.02f, 0.04f, new Color(210, 130, 255, 255), Tex.Luz, true);
                }
                break;
            case 4:                                             // Supernova: anillo y reactores
                m.Cil(0, 3.3f + bob, 0.82f, 2, 0.4f, 0.1f, Negro);
                m.Cil(0, 3.3f + bob, 0.9f, 2, 0.26f + MathF.Sin(tiempo * 6) * 0.03f, 0.1f, Fuego, Tex.Luz, -1, 10, true);
                for (int i = 0; i < 10; i++)
                {
                    float g = tiempo * 1.5f + i * MathF.Tau / 10;
                    m.C(MathF.Cos(g) * 1.15f, 3.7f + bob + MathF.Sin(g) * 1.15f, -1.3f, 0.2f, 0.2f, 0.12f, Fuego, Tex.Luz, true);
                }
                foreach (int s in new[] { -1, 1 }) m.Cil(s * 1.45f, 4.3f + bob, -0.1f, 1, 0.25f, 0.3f, Fuego, Tex.Luz, 0.12f, 8, true);
                break;
            case 5:                                             // Fenix: alas de energia
                foreach (int s in new[] { -1, 1 })
                    for (int i = 0; i < 4; i++)
                    {
                        float onda = MathF.Sin(tiempo * 4 + i * 0.7f) * 0.15f;
                        m.Seg(V(s * 0.55f, 3.7f + bob - i * 0.12f, -1.15f), V(s * (2.9f - i * 0.35f), 5.1f - i * 0.75f + bob + onda, -1.5f), 0.26f, 0.08f, 0.04f, 0.03f,
                            i % 2 == 0 ? Fuego : new Color(255, 100, 40, 255), Tex.Luz, true);
                    }
                m.Seg(V(0, 4.65f + bob, 0.3f), V(0, 5.2f + bob, -0.4f), 0.14f, 0.4f, 0.04f, 0.08f, Oro);
                break;
            case 6:                                             // Escudero: muro portatil al frente
                m.T(-1.5f, 2.5f + bob, 1.55f, 1.9f, 0.18f, 2.2f, 0.18f, 3.0f, c);
                m.C(-1.5f, 3.3f + bob, 1.66f, 1.3f, 0.16f, 0.06f, ojo, Tex.Luz, true);
                m.C(-1.5f, 1.6f + bob, 1.67f, 1.9f, 0.3f, 0.05f, Color.White, Tex.Franjas);
                break;
            case 7:                                             // Verdugo: dos sierras de energia
                foreach (int s in new[] { -1, 1 })
                {
                    float bx = s * 1.55f;
                    m.Seg(V(bx, 2.4f + bob, 1.0f), V(bx + s * 0.35f, 2.9f + bob, 2.9f), 0.1f, 0.55f, 0.03f, 0.08f, new Color(255, 80, 60, 255), Tex.Luz, true);
                    m.Seg(V(s * 0.3f, 4.6f + bob, 0.2f), V(s * 0.85f, 5.1f + bob, 0.55f), 0.14f, 0.2f, 0.03f, 0.03f, Claro);
                }
                break;
            case 8:                                             // Incendiario: tanques de combustible
                foreach (int s in new[] { -1, 1 })
                {
                    m.Cil(s * 0.52f, 3.4f + bob, -1.38f, 1, 0.38f, 1.35f, new Color(230, 90, 30, 255), Tex.Blindaje);
                    m.Cil(s * 0.52f, 4.15f + bob, -1.38f, 1, 0.38f, 0.18f, Metal, Tex.Metal, 0.14f);
                    m.C(s * 1.5f, 2.38f + bob, 2.42f, 0.14f, 0.14f, 0.14f, Fuego, Tex.Luz, true);
                }
                break;
        }

        if (forma == Forma.Nemesis)
        {
            foreach (int s in new[] { -1, 1 })
            {
                m.Seg(V(s * 0.3f, 4.7f + bob, 0.1f), V(s * 0.95f, 5.6f + bob, -0.15f), 0.22f, 0.26f, 0.03f, 0.03f, Rojo, Tex.Luz, true);
                for (int i = 0; i < 3; i++)
                    m.Seg(V(s * 0.7f, 3.8f - i * 0.25f + bob, -1.15f), V(s * (3.2f - i * 0.4f), 4.9f - i * 0.95f + bob + MathF.Sin(tiempo * 2 + i) * 0.12f, -1.6f), 0.45f, 0.14f, 0.05f, 0.04f, i == 1 ? Rojo : o, i == 1 ? Tex.Luz : Tex.Blindaje, i == 1);
                m.Seg(V(s * 1.5f, 4.1f + bob, 0), V(s * 2.25f, 4.65f + bob, -0.2f), 0.3f, 0.5f, 0.04f, 0.06f, o);
            }
        }
    }

    static void Infanteria(ref Marco m, Color c, Color o, Color ojo, float anim)
    {
        float paso = MathF.Sin(anim);
        foreach (int s in new[] { -1, 1 })
        {
            var cadera = V(s * 0.17f, 0.85f, 0);
            var rodilla = V(s * 0.19f, 0.48f, paso * s * 0.18f + 0.06f);
            var pie = V(s * 0.2f, 0.1f + MathF.Max(0, MathF.Cos(anim) * s) * 0.1f, paso * s * 0.36f);
            m.Seg(cadera, rodilla, 0.25f, 0.28f, 0.2f, 0.22f, Negro);
            m.Seg(rodilla, pie, 0.2f, 0.22f, 0.18f, 0.2f, o);
            m.C(pie.X, pie.Y, pie.Z + 0.08f, 0.24f, 0.16f, 0.4f, Negro, Tex.Metal);
            m.Seg(V(s * 0.4f, 1.48f, 0), V(s * 0.43f, 1.14f, 0.12f), 0.19f, 0.19f, 0.15f, 0.15f, c);
            m.Seg(V(s * 0.43f, 1.14f, 0.12f), V(s * 0.24f, 1.1f, 0.48f), 0.15f, 0.15f, 0.12f, 0.12f, o);
            m.T(s * 0.42f, 1.55f, 0, 0.26f, 0.36f, 0.16f, 0.26f, 0.16f, o);
        }
        m.T(0, 1.2f, 0, 0.46f, 0.32f, 0.72f, 0.44f, 0.66f, c);
        m.T(0, 1.26f, 0.2f, 0.36f, 0.1f, 0.5f, 0.12f, 0.4f, o);
        m.C(0, 0.86f, 0, 0.6f, 0.14f, 0.4f, Negro, Tex.Metal);
        m.C(0, 1.68f, 0, 0.36f, 0.34f, 0.36f, o);
        m.T(0, 1.89f, 0, 0.5f, 0.52f, 0.28f, 0.34f, 0.2f, c);
        m.C(0, 1.7f, 0.2f, 0.32f, 0.11f, 0.05f, ojo, Tex.Luz, true);
        m.C(0, 1.22f, -0.32f, 0.44f, 0.55f, 0.24f, Negro, Tex.Caja);
        m.Cil(0.16f, 1.55f, -0.34f, 1, 0.025f, 0.6f, Metal);
        m.C(0.16f, 1.1f, 0.55f, 0.13f, 0.18f, 0.62f, Negro, Tex.Metal);
        m.Cil(0.16f, 1.13f, 1.0f, 2, 0.04f, 0.4f, Metal);
        m.C(0.16f, 0.95f, 0.5f, 0.08f, 0.22f, 0.12f, o);
    }

    // ----------------------------------------------------------------- vehiculos
    static void Tanque(ref Marco m, Color c, Color o, Color ojo, float anim)
    {
        foreach (int s in new[] { -1, 1 })
        {
            m.T(s * 1.55f, 0.55f, 0, 0.75f, 3.8f, 0.75f, 4.8f, 0.9f, Negro, Tex.Rejilla);
            for (int z = -2; z <= 2; z++) m.Rueda(s * 1.82f, 0.45f, z * 0.9f, 0.42f, 0.3f, anim * 2);
            m.T(s * 1.55f, 1.16f, 0, 0.95f, 4.7f, 0.8f, 4.2f, 0.26f, o);
            m.C(s * 0.85f, 1.22f, 2.12f, 0.3f, 0.2f, 0.1f, new Color(255, 245, 190, 255), Tex.Luz, true);
            m.Cil(s * 0.8f, 1.2f, -2.2f, 2, 0.2f, 0.5f, Negro);
        }
        m.T(0, 0.95f, 0, 2.3f, 3.6f, 2.5f, 4.3f, 0.8f, c);
        m.T(0, 1.45f, 0.1f, 2.45f, 4.1f, 2.0f, 3.0f, 0.25f, o);
        m.T(0, 2.0f, -0.35f, 2.3f, 2.4f, 1.55f, 1.6f, 0.9f, c, Tex.Blindaje, -0.15f);
        m.C(0, 1.97f, 0.85f, 0.8f, 0.6f, 0.4f, Metal, Tex.Metal);
        m.Cil(0, 2.0f, 2.3f, 2, 0.19f, 2.8f, o);
        m.Cil(0, 2.0f, 2.4f, 2, 0.26f, 0.5f, c, Tex.Blindaje);
        m.C(0, 2.0f, 3.8f, 0.55f, 0.32f, 0.45f, Negro, Tex.Metal);
        m.Cil(-0.45f, 2.55f, -0.65f, 1, 0.42f, 0.22f, o, Tex.Blindaje);
        m.C(-0.45f, 2.72f, -0.3f, 0.12f, 0.14f, 0.7f, Negro, Tex.Metal);
        m.C(0.5f, 2.1f, 0.62f, 0.35f, 0.18f, 0.1f, ojo, Tex.Luz, true);
        m.Cil(-0.7f, 3.0f, -1.1f, 1, 0.025f, 1.2f, Metal);
        m.C(0, 1.55f, -1.95f, 1.7f, 0.4f, 0.45f, Negro, Tex.Caja);
        foreach (int s in new[] { -1, 1 }) m.T(s * 1.15f, 2.0f, -0.35f, 0.3f, 1.7f, 0.14f, 1.2f, 0.55f, o);
    }

    static void Moto(ref Marco m, Color c, Color o, float tiempo)
    {
        float f = 0.65f + MathF.Sin(tiempo * 6) * 0.08f;
        m.T(0, f, -0.1f, 0.55f, 2.2f, 0.85f, 2.6f, 0.55f, c);
        m.Seg(V(0, f + 0.05f, 1.1f), V(0, f - 0.05f, 2.35f), 0.7f, 0.5f, 0.1f, 0.1f, o);
        m.T(0, f + 0.48f, 0.55f, 0.68f, 0.75f, 0.3f, 0.2f, 0.42f, Visor, Tex.Luz, -0.2f);
        m.C(0, f + 0.36f, -0.55f, 0.5f, 0.2f, 1.0f, Negro, Tex.Caja);
        foreach (int s in new[] { -1, 1 })
        {
            m.Cil(s * 0.85f, f - 0.1f, -0.65f, 2, 0.32f, 1.35f, Metal, Tex.Metal, 0.24f);
            m.Cil(s * 0.85f, f - 0.1f, -1.4f, 2, 0.24f, 0.12f, Fuego, Tex.Luz, -1, 8, true);
            m.C(s * 0.85f, f - 0.43f, -0.65f, 0.36f, 0.08f, 1.0f, Visor, Tex.Luz, true);
            m.Seg(V(s * 0.3f, f, -0.6f), V(s * 0.8f, f - 0.08f, -0.6f), 0.2f, 0.5f, 0.16f, 0.4f, o);
            m.Cil(s * 0.55f, f + 0.05f, 1.35f, 2, 0.08f, 1.25f, Negro);
            m.Seg(V(s * 0.3f, f + 0.2f, -1.2f), V(s * 0.95f, f + 0.85f, -1.75f), 0.1f, 0.55f, 0.04f, 0.2f, c);
        }
    }

    static void Caza(ref Marco m, Color c, Color o, float tiempo)
    {
        m.Cil(0, 1, -0.1f, 2, 0.52f, 3.2f, c, Tex.Blindaje);
        m.Cil(0, 1, 2.15f, 2, 0.52f, 1.35f, o, Tex.Blindaje, 0.08f);
        m.T(0, 1.55f, 0.85f, 0.66f, 1.5f, 0.24f, 0.55f, 0.45f, Visor, Tex.Luz, -0.25f);
        foreach (int s in new[] { -1, 1 })
        {
            m.Seg(V(s * 0.45f, 0.95f, -0.45f), V(s * 3.1f, 0.85f, -1.15f), 0.14f, 1.9f, 0.08f, 0.75f, c);
            m.Cil(s * 3.1f, 0.85f, -0.7f, 2, 0.13f, 1.8f, o, Tex.Franjas);
            m.Cil(s * 3.1f, 0.85f, 0.28f, 2, 0.13f, 0.28f, Rojo, Tex.Metal, 0.02f);
            m.Seg(V(s * 0.45f, 1.25f, -1.5f), V(s * 0.95f, 2.4f, -2.15f), 0.12f, 0.85f, 0.06f, 0.35f, o);
            m.Cil(s * 0.5f, 0.85f, -1.75f, 2, 0.32f, 1.0f, Negro, Tex.Rejilla, 0.36f);
            float llama = 0.45f + MathF.Abs(MathF.Sin(tiempo * 20 + s)) * 0.4f;
            m.Cil(s * 0.5f, 0.85f, -2.25f - llama * 0.5f, 2, 0.03f, llama, Fuego, Tex.Luz, 0.24f, 6, true);
            m.C(s * 0.72f, 0.95f, 0.2f, 0.3f, 0.45f, 1.1f, o, Tex.Rejilla);
        }
    }

    static void Buggy(ref Marco m, Color c, Color o, float anim)
    {
        foreach (int s in new[] { -1, 1 })
        {
            foreach (int z in new[] { -1, 1 })
            {
                m.Rueda(s * 1.38f, 0.6f, z * 1.3f, 0.6f, 0.55f, anim * 3);
                m.Seg(V(s * 0.8f, 0.95f, z * 1.1f), V(s * 1.15f, 0.62f, z * 1.3f), 0.14f, 0.14f, 0.14f, 0.14f, Metal, Tex.Metal);
                m.T(s * 1.38f, 1.28f, z * 1.3f, 0.6f, 1.4f, 0.55f, 0.8f, 0.18f, o);
            }
            m.Seg(V(s * 0.85f, 1.15f, 0.55f), V(s * 0.75f, 2.3f, -0.05f), 0.12f, 0.12f, 0.12f, 0.12f, Metal, Tex.Metal);
            m.Seg(V(s * 0.85f, 1.15f, -1.45f), V(s * 0.75f, 2.3f, -0.75f), 0.12f, 0.12f, 0.12f, 0.12f, Metal, Tex.Metal);
            m.C(s * 0.55f, 1.0f, 1.83f, 0.3f, 0.2f, 0.1f, new Color(255, 245, 190, 255), Tex.Luz, true);
        }
        m.T(0, 0.9f, 0, 1.6f, 3.4f, 2.0f, 3.6f, 0.55f, c);
        m.T(0, 1.34f, 1.2f, 1.8f, 1.35f, 1.3f, 0.7f, 0.38f, o, Tex.Blindaje, -0.2f);
        m.C(0, 2.34f, -0.4f, 1.75f, 0.12f, 0.95f, o);
        for (int i = -1; i <= 1; i++) m.C(i * 0.5f, 2.48f, 0.02f, 0.25f, 0.18f, 0.14f, new Color(255, 245, 190, 255), Tex.Luz, true);
        m.Cil(0, 1.45f, -1.05f, 1, 0.34f, 0.5f, Negro);
        m.C(0, 1.92f, -0.85f, 0.4f, 0.38f, 0.65f, Negro, Tex.Metal);
        foreach (int s in new[] { -1, 1 }) m.Cil(s * 0.1f, 1.95f, -0.05f, 2, 0.06f, 1.15f, Metal);
        m.Cil(0, 0.95f, 1.95f, 0, 0.1f, 2.1f, Metal);
    }

    // ----------------------------------------------------------------- enemigos aereos y fijos
    static void Dron(ref Marco m, Forma forma, Color c, Color o, Color ojo, float tiempo, Vector3 pos)
    {
        float y = 0.5f + MathF.Sin(tiempo * 4 + pos.X) * 0.15f;
        m.T(0, y - 0.14f, 0, 0.45f, 0.55f, 0.95f, 1.05f, 0.28f, o);
        m.T(0, y + 0.14f, 0, 0.95f, 1.05f, 0.45f, 0.55f, 0.28f, c);
        m.Cil(0, y, 0.52f, 2, 0.2f, 0.12f, Negro);
        m.Cil(0, y, 0.59f, 2, 0.11f, 0.05f, ojo, Tex.Luz, -1, 8, true);
        float giro = tiempo * 28;
        foreach (int s in new[] { -1, 1 })
            foreach (int z in new[] { -1, 1 })
            {
                m.Seg(V(s * 0.3f, y, z * 0.3f), V(s * 0.75f, y + 0.12f, z * 0.75f), 0.13f, 0.13f, 0.1f, 0.1f, Metal, Tex.Metal);
                m.Cil(s * 0.75f, y + 0.14f, z * 0.75f, 1, 0.13f, 0.22f, Negro);
                m.C(s * 0.75f, y + 0.3f, z * 0.75f, 0.12f + MathF.Abs(MathF.Cos(giro)) * 0.55f, 0.03f, 0.12f + MathF.Abs(MathF.Sin(giro)) * 0.55f, Claro, Tex.Rejilla);
            }
        if (forma == Forma.Kamikaze)
        {
            m.Cil(0, y - 0.45f, 0, 1, 0.34f, 0.34f, Color.White, Tex.Franjas, 0.22f);
            m.C(0, y + 0.36f, 0, 0.16f, 0.16f, 0.16f, MathF.Sin(tiempo * 16) > 0 ? Rojo : Negro, Tex.Luz, true);
        }
        else if (forma == Forma.Reparador)
        {
            m.C(0, y + 0.45f, 0, 0.55f, 0.16f, 0.18f, new Color(110, 255, 130, 255), Tex.Luz, true);
            m.C(0, y + 0.45f, 0, 0.18f, 0.16f, 0.55f, new Color(110, 255, 130, 255), Tex.Luz, true);
            foreach (int s in new[] { -1, 1 }) m.Seg(V(s * 0.25f, y - 0.25f, 0.2f), V(s * 0.12f, y - 0.6f, 0.65f), 0.1f, 0.1f, 0.05f, 0.05f, Metal, Tex.Metal);
        }
        else m.Cil(0, y - 0.36f, 0.3f, 2, 0.08f, 0.7f, Negro);
    }

    static void Torreta(ref Marco m, Color c, Color o, Color ojo)
    {
        m.Cil(0, 0.25f, 0, 1, 1.45f, 0.5f, Negro, Tex.Franjas, 1.15f);
        m.Cil(0, 0.95f, 0, 1, 0.55f, 0.9f, Metal);
        m.T(0, 1.85f, 0, 1.8f, 1.7f, 1.2f, 1.1f, 0.9f, c);
        foreach (int s in new[] { -1, 1 })
        {
            m.C(s * 1.0f, 1.8f, 0.1f, 0.35f, 0.65f, 1.1f, o, Tex.Caja);
            m.Cil(s * 0.4f, 1.8f, 1.4f, 2, 0.12f, 1.5f, Negro);
            m.Cil(s * 0.4f, 1.8f, 2.15f, 2, 0.18f, 0.2f, Metal);
        }
        m.C(0, 2.08f, 0.72f, 0.7f, 0.14f, 0.1f, ojo, Tex.Luz, true);
        m.Cil(0, 2.45f, -0.2f, 1, 0.3f, 0.3f, o, Tex.Blindaje, 0.14f);
    }

    static void Artilleria(ref Marco m, Color c, Color o, Color ojo, float anim)
    {
        foreach (int s in new[] { -1, 1 })
        {
            m.T(s * 1.4f, 0.5f, 0, 0.75f, 3.2f, 0.75f, 4.0f, 0.85f, Negro, Tex.Rejilla);
            for (int z = -1; z <= 1; z++) m.Rueda(s * 1.7f, 0.42f, z * 1.1f, 0.4f, 0.25f, anim * 2);
        }
        m.T(0, 1.15f, 0, 2.4f, 3.6f, 1.9f, 3.0f, 0.8f, c);
        m.Cil(0, 1.7f, -0.6f, 1, 0.8f, 0.4f, Metal);
        m.Seg(V(0, 1.7f, -0.7f), V(0, 3.7f, 1.2f), 0.75f, 0.75f, 0.5f, 0.5f, o, Tex.Metal);
        m.Seg(V(0, 3.45f, 0.96f), V(0, 3.95f, 1.44f), 0.68f, 0.68f, 0.68f, 0.68f, Negro, Tex.Metal);
        foreach (int s in new[] { -1, 1 }) m.Seg(V(s * 0.55f, 1.4f, 0.4f), V(s * 0.3f, 2.6f, 0.15f), 0.16f, 0.16f, 0.12f, 0.12f, Metal, Tex.Metal);
        m.T(0.85f, 1.9f, 0.9f, 0.65f, 0.85f, 0.5f, 0.6f, 0.7f, o);
        m.C(0.85f, 1.95f, 1.3f, 0.3f, 0.15f, 0.06f, ojo, Tex.Luz, true);
        m.C(0, 1.45f, -1.85f, 1.8f, 0.55f, 0.35f, Negro, Tex.Caja);
    }

    static void Helicoptero(ref Marco m, Color c, Color o, Color ojo, float tiempo)
    {
        m.T(0, 0.85f, 0.2f, 0.9f, 2.0f, 1.5f, 2.9f, 0.6f, o);
        m.T(0, 1.5f, 0.2f, 1.5f, 2.9f, 0.9f, 2.0f, 0.7f, c);
        m.T(0, 1.4f, 1.85f, 1.0f, 0.7f, 0.6f, 0.2f, 0.65f, ojo, Tex.Luz, -0.2f);
        m.Seg(V(0, 1.45f, -1.2f), V(0, 1.7f, -3.5f), 0.55f, 0.55f, 0.22f, 0.22f, o);
        m.Seg(V(0, 1.7f, -3.3f), V(0, 2.6f, -3.8f), 0.12f, 0.7f, 0.08f, 0.3f, c);
        float g = tiempo * 30;
        m.C(0.2f, 1.75f, -3.5f, 0.05f, 0.12f + MathF.Abs(MathF.Cos(g)) * 1.1f, 0.12f + MathF.Abs(MathF.Sin(g)) * 1.1f, Claro, Tex.Rejilla);
        m.Cil(0, 2.05f, 0.1f, 1, 0.14f, 0.45f, Metal);
        for (int i = 0; i < 4; i++)
        {
            float a = tiempo * 18 + i * MathF.PI / 2;
            m.Seg(V(0, 2.28f, 0.1f), V(MathF.Cos(a) * 3.4f, 2.3f, 0.1f + MathF.Sin(a) * 3.4f), 0.14f, 0.08f, 0.32f, 0.05f, Metal, Tex.Metal);
        }
        foreach (int s in new[] { -1, 1 })
        {
            m.Seg(V(s * 0.6f, 1.2f, 0.2f), V(s * 1.6f, 1.0f, 0.2f), 0.25f, 0.8f, 0.18f, 0.5f, o);
            m.Cil(s * 1.55f, 0.75f, 0.35f, 2, 0.28f, 1.3f, Negro, Tex.Caja);
            m.Cil(s * 1.55f, 0.75f, 1.05f, 2, 0.2f, 0.12f, Rojo);
            m.Cil(s * 0.85f, 0.1f, 0.3f, 2, 0.08f, 2.4f, Metal);
            m.Seg(V(s * 0.85f, 0.12f, 0.3f), V(s * 0.5f, 0.7f, 0.3f), 0.1f, 0.1f, 0.1f, 0.1f, Metal, Tex.Metal);
        }
        m.Cil(0, 0.55f, 1.6f, 2, 0.1f, 0.8f, Negro);
    }

    static void Bombardero(ref Marco m, Color c, Color o, Color ojo, float tiempo)
    {
        m.Cil(0, 1.2f, 0, 2, 0.85f, 3.6f, c, Tex.Blindaje);
        m.Cil(0, 1.2f, 2.4f, 2, 0.85f, 1.2f, o, Tex.Blindaje, 0.3f);
        m.C(0, 1.5f, 2.85f, 0.8f, 0.3f, 0.25f, ojo, Tex.Luz, true);
        m.Cil(0, 1.2f, -2.6f, 2, 0.35f, 1.6f, o, Tex.Blindaje, 0.85f);
        foreach (int s in new[] { -1, 1 })
        {
            m.Seg(V(s * 0.6f, 1.35f, 0.2f), V(s * 4.4f, 1.55f, -0.9f), 0.3f, 2.0f, 0.12f, 0.9f, c);
            m.Cil(s * 2.2f, 1.05f, 0.1f, 2, 0.45f, 1.6f, Metal, Tex.Metal, 0.38f);
            float g = tiempo * 26 + s;
            m.C(s * 2.2f, 1.05f, 0.98f, 0.1f + MathF.Abs(MathF.Cos(g)) * 1.3f, 0.1f + MathF.Abs(MathF.Sin(g)) * 1.3f, 0.04f, Claro, Tex.Rejilla);
            m.Seg(V(s * 0.3f, 1.3f, -2.9f), V(s * 1.8f, 2.1f, -3.4f), 0.14f, 0.9f, 0.08f, 0.45f, o);
        }
        m.C(0, 0.35f, -0.2f, 0.9f, 0.3f, 2.0f, Negro, Tex.Franjas);
        for (int i = -1; i <= 1; i++) m.Cil(0, 0.12f, i * 0.65f - 0.2f, 2, 0.2f, 0.5f, Negro, Tex.Metal);
    }

    static void Arana(ref Marco m, Color c, Color o, Color ojo, float anim, float tiempo, bool reina)
    {
        float y = 0.85f + MathF.Sin(tiempo * 5) * 0.03f;
        m.T(0, y, 0.15f, 0.7f, 0.9f, 1.0f, 1.0f, 0.34f, o);
        m.T(0, y + 0.3f, 0.15f, 1.0f, 1.0f, 0.45f, 0.55f, 0.28f, c);
        // abdomen
        m.T(0, y + 0.1f, -0.85f, 0.7f, 0.8f, 1.25f, 1.2f, 0.45f, c);
        m.T(0, y + 0.52f, -0.85f, 1.25f, 1.2f, 0.45f, 0.45f, 0.4f, c);
        m.C(0, y + 0.74f, -0.85f, 0.2f, 0.06f, 0.8f, ojo, Tex.Luz, true);
        for (int i = -1; i <= 1; i += 2)
        {
            m.C(i * 0.2f, y + 0.12f, 0.67f, 0.2f, 0.15f, 0.08f, ojo, Tex.Luz, true);
            m.C(i * 0.4f, y + 0.3f, 0.6f, 0.11f, 0.1f, 0.08f, ojo, Tex.Luz, true);
            m.Seg(V(i * 0.25f, y - 0.05f, 0.65f), V(i * 0.12f, y - 0.35f, 1.05f), 0.16f, 0.16f, 0.03f, 0.03f, Claro, Tex.Metal);
        }
        for (int k = 0; k < 4; k++)
            foreach (int s in new[] { -1, 1 })
            {
                float fase = anim * 2 + k * MathF.PI * 0.5f + (s > 0 ? MathF.PI : 0);
                float alza = MathF.Max(0, MathF.Sin(fase)) * 0.22f, adel = MathF.Cos(fase) * 0.22f;
                float z = 0.5f - k * 0.36f;
                var raiz = V(s * 0.45f, y, z);
                var codo = V(s * 1.05f, y + 0.55f + alza, z + (1.5f - k) * 0.28f + adel * 0.5f);
                var pie = V(s * 1.55f, alza, z + (1.5f - k) * 0.55f + adel);
                m.Seg(raiz, codo, 0.17f, 0.17f, 0.14f, 0.14f, Metal, Tex.Metal);
                m.Seg(codo, pie, 0.17f, 0.17f, 0.04f, 0.04f, o);
                m.C(codo.X, codo.Y, codo.Z, 0.2f, 0.2f, 0.2f, c);
            }
        if (reina)
        {
            foreach (int s in new[] { -1, 1 })
            {
                m.Seg(V(s * 0.25f, y + 0.4f, 0.4f), V(s * 0.65f, y + 1.0f, 0.55f), 0.12f, 0.12f, 0.02f, 0.02f, Oro);
                m.Cil(s * 0.35f, y + 0.75f, -0.85f, 1, 0.12f, 0.3f, new Color(150, 255, 90, 255), Tex.Luz, 0.02f, 6, true);
            }
        }
    }

    // ----------------------------------------------------------------- jefes
    static void Coloso(ref Marco m, Color c, Color o, Color ojo, float anim, float tiempo)
    {
        float paso = MathF.Sin(anim * 0.6f), bob = MathF.Abs(MathF.Cos(anim * 0.6f)) * 0.25f;
        foreach (int s in new[] { -1, 1 })
        {
            float f = paso * s, alza = MathF.Max(0, MathF.Cos(anim * 0.6f) * s) * 0.7f;
            var cadera = V(s * 1.8f, 5.6f + bob, 0);
            var rodilla = V(s * 2.4f, 3.1f + alza * 0.5f, f * 0.8f + 0.9f);
            var tobillo = V(s * 2.4f, 0.8f + alza, f * 1.5f);
            m.Cil(cadera.X, cadera.Y, cadera.Z, 0, 0.75f, 1.4f, Metal);
            m.Seg(cadera, rodilla, 1.3f, 1.5f, 1.6f, 1.7f, o);
            m.Cil(rodilla.X, rodilla.Y, rodilla.Z, 0, 0.65f, 2.0f, Negro);
            m.T(rodilla.X, rodilla.Y + 0.2f, rodilla.Z + 0.85f, 1.3f, 0.45f, 0.9f, 0.3f, 1.4f, c);
            m.Seg(rodilla, tobillo, 1.4f, 1.6f, 2.2f, 2.5f, c);
            m.T(tobillo.X, 0.4f + alza, tobillo.Z + 0.4f, 2.7f, 3.8f, 2.0f, 2.4f, 0.8f, Negro, Tex.Metal);
            foreach (int d in new[] { -1, 0, 1 }) m.T(tobillo.X + d * 0.85f, 0.3f + alza, tobillo.Z + 2.6f, 0.65f, 1.1f, 0.45f, 0.4f, 0.6f, o);
            // brazos: cañon y mazo
            m.Cil(s * 3.4f, 8.9f + bob, 0, 0, 0.85f, 1.2f, Negro);
            m.T(s * 4.4f, 9.3f + bob, 0, 2.5f, 3.0f, 1.5f, 2.0f, 1.5f, c);
            m.C(s * 4.4f, 9.3f + bob, 1.45f, 1.4f, 0.35f, 0.12f, Color.White, Tex.Franjas);
            m.Seg(V(s * 4.4f, 8.6f + bob, 0), V(s * 4.6f, 6.9f + bob, 0.2f), 0.9f, 0.9f, 1.0f, 1.0f, Metal, Tex.Metal);
            m.T(s * 4.6f, 6.6f + bob, 1.0f, 1.5f, 2.8f, 1.8f, 2.4f, 1.4f, o);
            if (s > 0)
                for (int i = 0; i < 3; i++)
                    m.Cil(s * 4.6f + (i - 1) * 0.42f, 6.6f + bob + (i == 1 ? 0.3f : 0), 3.3f, 2, 0.24f, 2.2f, Negro);
            else { m.Cil(s * 4.6f, 6.6f + bob, 3.0f, 2, 0.55f, 1.6f, Negro); m.Cil(s * 4.6f, 6.6f + bob, 3.9f, 2, 0.75f, 0.35f, Metal); }
            // chimeneas
            m.Cil(s * 2.0f, 11.0f + bob, -1.2f, 1, 0.5f, 1.8f, Negro, Tex.Rejilla);
            m.Cil(s * 2.0f, 12.0f + bob, -1.2f, 1, 0.38f, 0.2f + MathF.Abs(MathF.Sin(tiempo * 7 + s)) * 0.5f, Fuego, Tex.Luz, 0.1f, 8, true);
        }
        m.T(0, 5.7f + bob, 0, 2.6f, 2.2f, 4.0f, 3.0f, 1.3f, Metal, Tex.Metal);
        m.T(0, 8.0f + bob, 0, 4.0f, 3.2f, 6.6f, 4.2f, 3.3f, c);
        m.T(0, 9.95f + bob, -0.1f, 6.6f, 4.2f, 4.2f, 3.0f, 0.65f, o);
        m.Cil(0, 7.9f + bob, 2.05f, 2, 1.25f, 0.5f, Negro);
        m.Cil(0, 7.9f + bob, 2.35f, 2, 0.8f + MathF.Sin(tiempo * 4) * 0.1f, 0.2f, Fuego, Tex.Luz, -1, 10, true);
        m.T(0, 10.7f + bob, 0.7f, 2.4f, 2.2f, 1.4f, 1.3f, 1.0f, o);
        m.C(0, 10.65f + bob, 1.75f, 1.6f, 0.3f, 0.25f, ojo, Tex.Luz, true);
        foreach (int s in new[] { -1, 1 })
        {
            m.C(s * 2.0f, 8.8f + bob, 2.0f, 1.2f, 0.9f, 0.2f, Negro, Tex.Rejilla);
            m.Seg(V(s * 0.9f, 11.0f + bob, 0.6f), V(s * 2.0f, 12.2f + bob, 0.2f), 0.45f, 0.45f, 0.05f, 0.05f, Claro, Tex.Metal);
        }
    }

    static void Avispa(ref Marco m, Color c, Color o, Color ojo, float tiempo)
    {
        float y = 2.2f + MathF.Sin(tiempo * 2) * 0.4f;
        m.T(0, y - 0.6f, 0.4f, 2.0f, 2.8f, 4.0f, 4.2f, 1.2f, o);
        m.T(0, y + 0.6f, 0.4f, 4.0f, 4.2f, 2.2f, 2.6f, 1.2f, c);
        // abdomen rayado que se estrecha
        float[] radios = { 1.5f, 1.9f, 1.75f, 1.4f, 0.9f };
        for (int i = 0; i < 5; i++)
        {
            float z = -2.4f - i * 1.15f, dy = -i * i * 0.09f + MathF.Sin(tiempo * 2 + i * 0.5f) * 0.1f * i;
            m.Cil(0, y + dy, z, 2, i < 4 ? radios[i + 1] : 0.45f, 1.1f, i % 2 == 0 ? Negro : c, i % 2 == 0 ? Tex.Franjas : Tex.Blindaje, radios[i], 10);
        }
        m.Cil(0, y - 2.0f, -8.4f, 2, 0.05f, 1.6f, Claro, Tex.Metal, 0.4f);
        m.T(0, y + 0.2f, 3.2f, 2.6f, 1.6f, 1.8f, 1.0f, 1.9f, o);
        foreach (int s in new[] { -1, 1 })
        {
            m.T(s * 0.85f, y + 0.55f, 4.0f, 0.9f, 0.45f, 0.5f, 0.3f, 0.8f, ojo, Tex.Luz, 0, true);
            m.Seg(V(s * 0.6f, y - 0.5f, 3.9f), V(s * 0.15f, y - 1.3f, 4.8f), 0.4f, 0.4f, 0.05f, 0.05f, Claro, Tex.Metal);
            m.Seg(V(s * 0.6f, y + 1.1f, 3.8f), V(s * 1.8f, y + 2.6f, 4.8f), 0.14f, 0.14f, 0.06f, 0.06f, Negro, Tex.Metal);
            float ala = MathF.Sin(tiempo * 22) * 0.9f;
            var ala1 = new Color(200, 240, 255, 255);
            m.Seg(V(s * 1.6f, y + 1.1f, 0.6f), V(s * 8.4f, y + 1.8f + ala, -0.6f), 0.08f, 0.9f, 0.05f, 2.8f, ala1, Tex.Rejilla);
            m.Seg(V(s * 1.6f, y + 0.8f, -0.8f), V(s * 6.4f, y + 0.6f - ala, -3.2f), 0.07f, 0.7f, 0.04f, 1.9f, ala1, Tex.Rejilla);
            m.Cil(s * 2.7f, y - 0.9f, 0.9f, 2, 0.6f, 2.8f, Metal, Tex.Metal, 0.5f);
            m.Cil(s * 2.7f, y - 0.9f, 2.4f, 2, 0.32f, 0.3f, Negro);
            for (int k = 0; k < 3; k++)
                m.Seg(V(s * 1.4f, y - 1.0f, 1.6f - k * 1.3f), V(s * 2.3f, y - 2.5f, 2.0f - k * 1.6f), 0.3f, 0.3f, 0.08f, 0.08f, Negro, Tex.Metal);
        }
    }

    static void Fortaleza(ref Marco m, Color c, Color o, Color ojo, float anim, float tiempo)
    {
        foreach (int s in new[] { -1, 1 })
        {
            m.T(s * 4.6f, 1.2f, 0, 2.2f, 10.2f, 2.2f, 12.4f, 2.4f, Negro, Tex.Rejilla);
            for (int z = -3; z <= 3; z++) m.Rueda(s * 5.6f, 1.0f, z * 1.55f, 0.85f, 0.45f, anim);
            m.T(s * 4.6f, 2.7f, 0, 2.9f, 12.2f, 2.2f, 10.6f, 0.7f, o);
            for (int z = -1; z <= 1; z++)
            {
                m.Cil(s * 3.9f, 4.2f, z * 2.6f, 0, 0.45f, 1.2f, Metal);
                m.Cil(s * 4.9f, 4.2f, z * 2.6f, 0, 0.18f, 1.4f, Negro);
            }
            m.T(s * 3.2f, 6.4f, -2.5f, 2.3f, 2.8f, 1.5f, 1.9f, 1.4f, c);
            foreach (int d in new[] { -1, 1 }) m.Cil(s * 3.2f + d * 0.3f, 6.5f, 0.4f, 2, 0.18f, 3.0f, Negro);
            m.Cil(s * 2.1f, 7.6f, -3.6f, 1, 0.42f, 2.2f, Negro, Tex.Rejilla);
        }
        m.T(0, 2.6f, 0, 6.6f, 9.0f, 7.4f, 10.4f, 2.4f, c);
        m.T(0, 4.5f, -0.4f, 6.6f, 8.6f, 4.6f, 6.0f, 1.5f, o);
        m.T(0, 5.9f, -0.2f, 4.6f, 5.6f, 3.4f, 3.8f, 1.3f, c);
        m.T(0, 7.1f, 0.4f, 3.0f, 3.0f, 2.2f, 2.2f, 1.1f, o);
        m.Cil(0, 6.9f, 3.6f, 2, 0.6f, 4.2f, Negro);
        m.Cil(0, 6.9f, 5.6f, 2, 0.85f, 0.5f, Metal);
        m.C(0, 7.4f, 1.6f, 1.7f, 0.3f, 0.35f, ojo, Tex.Luz, true);
        m.C(0, 2.8f, 5.2f, 3.2f, 1.3f, 0.2f, Fuego, Tex.Rejilla, true);
        foreach (int s in new[] { -1, 1 }) m.Seg(V(s * 2.0f, 2.0f, 5.0f), V(s * 2.6f, 0.4f, 6.6f), 0.7f, 0.7f, 0.1f, 0.1f, Claro, Tex.Metal);
        m.Cil(0, 8.9f, -2.5f, 1, 0.16f, 3.6f, Metal);
        float g = tiempo * 2;
        m.Seg(V(-MathF.Cos(g) * 1.3f, 10.2f, -2.5f - MathF.Sin(g) * 1.3f), V(MathF.Cos(g) * 1.3f, 10.2f, -2.5f + MathF.Sin(g) * 1.3f), 0.2f, 0.7f, 0.2f, 0.7f, Claro, Tex.Rejilla);
        m.C(0, 10.9f, -2.5f, 0.6f, 0.6f, 0.6f, MathF.Sin(tiempo * 6) > 0 ? Rojo : Negro, Tex.Luz, true);
    }

    static void Escorpion(ref Marco m, Color c, Color o, Color ojo, float anim, float tiempo)
    {
        m.T(0, 1.9f, 0.3f, 3.0f, 5.0f, 4.6f, 6.0f, 1.1f, o);
        m.T(0, 2.95f, 0.3f, 4.6f, 6.0f, 2.4f, 3.6f, 1.0f, c);
        for (int i = 0; i < 3; i++) m.C(0, 3.5f, 1.6f - i * 1.5f, 1.8f - i * 0.2f, 0.18f, 0.35f, Negro, Tex.Rejilla);
        m.T(0, 2.4f, 3.7f, 3.0f, 1.6f, 2.0f, 1.0f, 1.3f, c);
        foreach (int s in new[] { -1, 1 })
        {
            m.C(s * 0.55f, 2.8f, 4.45f, 0.55f, 0.3f, 0.15f, ojo, Tex.Luz, true);
            m.C(s * 1.1f, 2.55f, 4.3f, 0.25f, 0.2f, 0.15f, ojo, Tex.Luz, true);
            // pinzas
            var hombro = V(s * 2.0f, 2.4f, 2.8f);
            var codo = V(s * 4.4f, 3.0f, 3.6f);
            var muneca = V(s * 3.8f, 2.2f, 5.8f);
            m.Seg(hombro, codo, 0.9f, 0.9f, 0.8f, 0.8f, o);
            m.Cil(codo.X, codo.Y, codo.Z, 1, 0.65f, 0.9f, Metal);
            m.Seg(codo, muneca, 0.85f, 0.85f, 1.3f, 1.2f, c);
            float abre = 0.35f + MathF.Abs(MathF.Sin(tiempo * 2 + s)) * 0.45f;
            foreach (int d in new[] { -1, 1 })
                m.Seg(muneca, V(s * 3.8f + d * abre * 1.6f, 2.0f, 8.3f), 0.7f, 0.8f, 0.08f, 0.12f, Claro, Tex.Metal);
            for (int k = 0; k < 3; k++)
            {
                float fase = anim * 1.4f + k * 2.1f + (s > 0 ? MathF.PI : 0);
                float alza = MathF.Max(0, MathF.Sin(fase)) * 0.7f, adel = MathF.Cos(fase) * 0.6f;
                float z = 1.6f - k * 1.8f;
                var raiz = V(s * 2.0f, 2.2f, z);
                var rod = V(s * 4.3f, 3.7f + alza, z - k * 0.3f + adel * 0.5f);
                var pie = V(s * 5.6f, alza, z + (1 - k) * 0.9f + adel);
                m.Seg(raiz, rod, 0.65f, 0.65f, 0.55f, 0.55f, Metal, Tex.Metal);
                m.Seg(rod, pie, 0.7f, 0.7f, 0.15f, 0.15f, o);
                m.T(rod.X, rod.Y, rod.Z, 0.9f, 0.9f, 0.45f, 0.45f, 0.8f, c);
            }
        }
        // cola en arco con aguijon-cañon
        Vector3[] cola = { V(0, 3.0f, -2.6f), V(0, 4.8f, -4.6f), V(0, 7.0f, -4.8f), V(0, 8.6f, -3.0f), V(0, 8.8f, -0.6f), V(0, 8.0f, 1.2f) };
        for (int i = 0; i + 1 < cola.Length; i++)
        {
            var bamboleo = V(MathF.Sin(tiempo * 1.5f + i * 0.5f) * 0.12f * i, 0, 0);
            var sig = V(MathF.Sin(tiempo * 1.5f + (i + 1) * 0.5f) * 0.12f * (i + 1), 0, 0);
            float w = 1.7f - i * 0.18f;
            m.Seg(cola[i] + bamboleo, cola[i + 1] + sig, w, w, w * 0.8f, w * 0.8f, i % 2 == 0 ? c : o);
            m.Cil(cola[i + 1].X + sig.X, cola[i + 1].Y, cola[i + 1].Z, 0, w * 0.36f, w * 1.05f, Negro);
        }
        float punta = MathF.Sin(tiempo * 1.5f + 2.5f) * 0.6f;
        m.T(punta, 7.9f, 1.8f, 1.1f, 1.2f, 1.5f, 1.6f, 1.2f, c);
        m.Seg(V(punta, 7.7f, 2.3f), V(punta, 6.4f, 4.2f), 0.6f, 0.6f, 0.08f, 0.08f, new Color(255, 90, 200, 255), Tex.Luz, true);
    }

    static void Leviatan(ref Marco m, Color c, Color o, Color ojo, float tiempo)
    {
        float y = 3 + MathF.Sin(tiempo * 0.8f) * 0.35f;
        m.T(0, y - 1.3f, 0, 3.0f, 14.0f, 6.0f, 18.0f, 1.8f, o);
        m.T(0, y + 0.4f, 0, 6.0f, 18.0f, 4.6f, 15.0f, 1.6f, c);
        m.Seg(V(0, y - 0.2f, 8.6f), V(0, y - 0.8f, 13.5f), 4.6f, 2.8f, 0.4f, 0.4f, c);
        // puente de mando
        m.T(0, y + 1.9f, -3.0f, 3.4f, 5.0f, 2.2f, 3.2f, 1.6f, o);
        m.T(0, y + 3.3f, -3.0f, 2.4f, 2.4f, 1.4f, 1.6f, 1.2f, c);
        m.C(0, y + 3.3f, -1.75f, 1.8f, 0.4f, 0.3f, ojo, Tex.Luz, true);
        m.Cil(0, y + 4.8f, -3.6f, 1, 0.12f, 2.0f, Metal);
        foreach (int s in new[] { -1, 1 })
        {
            for (int i = 0; i < 3; i++)
            {
                float z = 4.5f - i * 3.6f;
                m.Cil(s * 2.4f, y + 1.35f, z, 1, 0.9f, 0.5f, Metal);
                m.T(s * 2.4f, y + 1.8f, z, 1.4f, 1.6f, 1.0f, 1.1f, 0.6f, o);
                m.Cil(s * 2.4f, y + 1.85f, z + 1.5f, 2, 0.16f, 1.8f, Negro);
                m.C(s * 3.05f, y - 0.2f, z, 0.2f, 0.45f, 1.6f, new Color(255, 225, 130, 255), Tex.Luz, true);
            }
            m.Seg(V(s * 2.8f, y - 0.3f, -2.5f), V(s * 8.5f, y - 0.6f, -5.0f), 0.6f, 4.5f, 0.3f, 2.2f, c);
            m.Cil(s * 8.5f, y - 0.6f, -4.8f, 2, 1.25f, 5.0f, o, Tex.Blindaje, 1.05f, 10);
            float g = tiempo * 16 + s;
            m.C(s * 8.5f, y - 0.6f, -2.2f, 0.2f + MathF.Abs(MathF.Cos(g)) * 2.0f, 0.2f + MathF.Abs(MathF.Sin(g)) * 2.0f, 0.06f, Claro, Tex.Rejilla);
            m.Cil(s * 1.7f, y - 0.5f, -9.4f, 2, 1.0f, 1.2f, Negro, Tex.Rejilla, 0.8f);
            float llama = 1.2f + MathF.Abs(MathF.Sin(tiempo * 18 + s)) * 0.8f;
            m.Cil(s * 1.7f, y - 0.5f, -10.0f - llama * 0.5f, 2, 0.05f, llama, new Color(120, 200, 255, 255), Tex.Luz, 0.8f, 8, true);
        }
        m.Cil(0, y - 2.45f, 1.0f, 1, 1.6f, 0.6f, Negro, Tex.Franjas);
        m.Cil(0, y - 2.85f, 1.0f, 1, 0.9f, 0.25f, Rojo, Tex.Luz, -1, 10, true);
    }

    static void Hidra(ref Marco m, Color c, Color o, Color ojo, float anim, float tiempo)
    {
        foreach (int s in new[] { -1, 1 })
            foreach (int z in new[] { -1, 1 })
            {
                float fase = anim + (s * z > 0 ? 0 : MathF.PI);
                float alza = MathF.Max(0, MathF.Sin(fase)) * 0.6f;
                var cadera = V(s * 2.2f, 3.2f, z * 2.0f);
                var rod = V(s * 4.2f, 3.6f + alza, z * 3.2f);
                var pie = V(s * 4.6f, 0.4f + alza, z * 3.8f + MathF.Cos(fase) * 0.5f);
                m.Seg(cadera, rod, 1.3f, 1.3f, 1.1f, 1.1f, o);
                m.Cil(rod.X, rod.Y, rod.Z, 0, 0.7f, 1.3f, Metal);
                m.Seg(rod, pie, 1.1f, 1.1f, 1.6f, 1.6f, c);
                m.T(pie.X, pie.Y - 0.15f, pie.Z, 2.4f, 2.4f, 1.6f, 1.6f, 0.6f, Negro, Tex.Metal);
            }
        m.T(0, 2.9f, 0, 3.4f, 4.6f, 5.4f, 6.6f, 1.4f, o);
        m.T(0, 4.3f, 0, 5.4f, 6.6f, 3.2f, 4.0f, 1.4f, c);
        m.Cil(0, 4.3f, 3.0f, 2, 0.9f, 0.6f, Negro);
        m.Cil(0, 4.3f, 3.35f, 2, 0.6f + MathF.Sin(tiempo * 5) * 0.08f, 0.15f, new Color(90, 255, 190, 255), Tex.Luz, -1, 10, true);
        for (int i = -1; i <= 1; i++) m.Seg(V(i * 1.2f, 4.7f, -2.4f), V(i * 2.0f, 6.6f, -4.2f), 0.5f, 0.5f, 0.05f, 0.05f, Claro, Tex.Metal);
        // tres cuellos serpenteantes
        for (int h = -1; h <= 1; h++)
        {
            var previo = V(h * 1.5f, 4.8f, 1.4f);
            float alto = h == 0 ? 1.25f : 1;
            for (int i = 1; i <= 5; i++)
            {
                float t = i / 5f;
                float onda = MathF.Sin(tiempo * 2 + h * 2 + t * 3.5f) * t;
                var p = V(h * (1.5f + t * 3.0f) + onda * 0.9f, 4.8f + MathF.Sin(t * MathF.PI * 0.62f) * 5.4f * alto, 1.4f + t * t * 4.4f);
                float w = 1.3f - t * 0.5f;
                m.Seg(previo, p, w + 0.1f, w + 0.1f, w, w, i % 2 == 0 ? c : o);
                m.Cil(p.X, p.Y, p.Z, 0, w * 0.42f, w * 1.15f, Negro);
                previo = p;
            }
            var cab = previo;
            m.T(cab.X, cab.Y + 0.1f, cab.Z + 0.6f, 1.3f, 1.9f, 0.9f, 1.2f, 0.9f, c);
            m.Seg(V(cab.X, cab.Y - 0.45f, cab.Z + 0.4f), V(cab.X, cab.Y - 0.85f, cab.Z + 2.0f), 1.0f, 0.3f, 0.4f, 0.15f, o);
            foreach (int s in new[] { -1, 1 })
            {
                m.C(cab.X + s * 0.38f, cab.Y + 0.3f, cab.Z + 1.52f, 0.3f, 0.18f, 0.15f, ojo, Tex.Luz, true);
                m.Seg(V(cab.X + s * 0.4f, cab.Y + 0.5f, cab.Z + 0.2f), V(cab.X + s * 0.8f, cab.Y + 1.3f, cab.Z - 0.7f), 0.25f, 0.25f, 0.03f, 0.03f, Claro, Tex.Metal);
            }
            m.Cil(cab.X, cab.Y - 0.1f, cab.Z + 1.8f, 2, 0.24f, 0.9f, Negro);
        }
    }

    // ----------------------------------------------------------------- objetivos
    static void Camion(ref Marco m, Color c, Color o, float anim)
    {
        foreach (int s in new[] { -1, 1 })
        {
            foreach (int z in new[] { -2, 0, 2 }) m.Rueda(s * 1.5f, 0.65f, z, 0.65f, 0.55f, anim * 2);
            m.C(s * 0.8f, 1.6f, 2.98f, 0.35f, 0.25f, 0.1f, new Color(255, 245, 190, 255), Tex.Luz, true);
        }
        m.C(0, 1.3f, 0, 2.5f, 0.45f, 6, Metal, Tex.Metal);
        m.Cil(0, 2.45f, -0.9f, 2, 1.35f, 3.8f, c, Tex.Caja, -1, 10);
        for (int i = 0; i < 3; i++) m.Cil(0, 2.45f, -2.4f + i * 1.5f, 2, 1.43f, 0.18f, Negro, Tex.Metal, -1, 10);
        m.T(0, 2.2f, 2.2f, 2.5f, 1.55f, 2.1f, 1.0f, 1.45f, new Color(90, 130, 200, 255), Tex.Blindaje, -0.2f);
        m.C(0, 2.5f, 2.82f, 1.9f, 0.45f, 0.1f, Visor, Tex.Luz, true);
        m.C(0, 1.35f, 3.1f, 2.6f, 0.45f, 0.3f, Negro, Tex.Franjas);
    }

    static void Generador(ref Marco m, Color c, float tiempo)
    {
        m.Cil(0, 0.4f, 0, 1, 3.0f, 0.8f, Negro, Tex.Franjas, 2.6f);
        foreach (int s in new[] { -1, 1 })
            foreach (int z in new[] { -1, 1 })
                m.Seg(V(s * 2.0f, 0.8f, z * 2.0f), V(s * 1.3f, 4.8f, z * 1.3f), 0.6f, 0.6f, 0.4f, 0.4f, Metal, Tex.Metal);
        float y = 2.7f + MathF.Sin(tiempo * 3) * 0.3f;
        m.T(0, y - 0.65f, 0, 0.1f, 0.1f, 2.0f, 2.0f, 1.3f, c, Tex.Luz, 0, true);
        m.T(0, y + 0.65f, 0, 2.0f, 2.0f, 0.1f, 0.1f, 1.3f, c, Tex.Luz, 0, true);
        for (int i = 0; i < 8; i++)
        {
            float a = tiempo * 2 + i * MathF.Tau / 8;
            m.C(MathF.Cos(a) * 1.7f, y, MathF.Sin(a) * 1.7f, 0.25f, 0.25f, 0.25f, Claro, Tex.Luz, true);
        }
        m.Cil(0, 4.9f, 0, 1, 2.1f, 0.5f, Negro, Tex.Metal, 1.4f);
    }

    static void Nucleo(ref Marco m, Color c, float tiempo)
    {
        m.Cil(0, 0.6f, 0, 1, 5.4f, 1.2f, Metal, Tex.Franjas, 4.8f, 10);
        m.T(0, 2.6f, 0, 6.4f, 6.4f, 4.4f, 4.4f, 2.8f, c);
        m.Cil(0, 4.3f, 0, 1, 2.0f, 0.6f, Negro, Tex.Metal);
        m.Cil(0, 5.4f, 0, 1, 1.3f + MathF.Sin(tiempo * 3) * 0.12f, 1.8f, new Color(150, 240, 255, 255), Tex.Luz, 0.4f, 8, true);
        foreach (int s in new[] { -1, 1 })
            foreach (int z in new[] { -1, 1 })
            {
                m.Seg(V(s * 3.8f, 1.2f, z * 3.8f), V(s * 2.6f, 6.4f, z * 2.6f), 0.9f, 0.9f, 0.45f, 0.45f, Negro, Tex.Metal);
                m.C(s * 2.6f, 6.6f, z * 2.6f, 0.6f, 0.6f, 0.6f, new Color(150, 240, 255, 255), Tex.Luz, true);
            }
    }
}
