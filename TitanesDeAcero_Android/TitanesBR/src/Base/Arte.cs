using System.Numerics;
using Raylib_cs;

namespace Titanes;

public enum Tex { Blanco, Metal, Blindaje, Edificio, Ventanas, Suelo, Asfalto, Arena, Nieve, Roca, Lava, Caja, Franjas, Rejilla, Luz }

/// Texturas pixel art generadas por codigo y dibujo de cajas 3D con niebla y tramado.
public static class Arte
{
    static readonly Dictionary<Tex, Texture2D> texturas = new();
    static Shader shader;
    static int locCam, locNiebla, locColor;
    public static Vector3 Camara;

    static readonly string Cab = OperatingSystem.IsAndroid() ? "#version 300 es\nprecision highp float;\nprecision highp int;\n" : "#version 330\n";

    static readonly string VS = Cab + @"
in vec3 vertexPosition; in vec2 vertexTexCoord; in vec4 vertexColor;
uniform mat4 mvp; out vec2 uv; out vec4 col; out vec3 pos;
void main(){ uv=vertexTexCoord; col=vertexColor; pos=vertexPosition; gl_Position=mvp*vec4(vertexPosition,1.0); }";

    static readonly string FS = Cab + @"
in vec2 uv; in vec4 col; in vec3 pos; out vec4 final;
uniform sampler2D texture0; uniform vec4 colDiffuse;
uniform vec3 camPos; uniform vec3 fogColor; uniform float fogDist;
float bayer(vec2 p){ int x=int(mod(p.x,4.0)); int y=int(mod(p.y,4.0));
 int m[16]=int[16](0,8,2,10,12,4,14,6,3,11,1,9,15,7,13,5); return float(m[y*4+x])/16.0-0.5; }
void main(){
 vec4 t=texture(texture0,uv)*col*colDiffuse; if(t.a<0.1) discard;
 float f=clamp((distance(pos,camPos)-fogDist*0.25)/(fogDist*0.75),0.0,1.0);
 if(col.a<0.995) f*=0.3;
 vec3 c=mix(t.rgb,fogColor,f);
 c=floor(c*24.0+bayer(gl_FragCoord.xy)+0.5)/24.0;
 final=vec4(c,t.a);
}";

    public static void Cargar()
    {
        shader = Raylib.LoadShaderFromMemory(VS, FS);
        locCam = Raylib.GetShaderLocation(shader, "camPos");
        locColor = Raylib.GetShaderLocation(shader, "fogColor");
        locNiebla = Raylib.GetShaderLocation(shader, "fogDist");
        foreach (Tex t in Enum.GetValues<Tex>()) texturas[t] = Generar(t);
    }

    static Color Gris(int v, int a = 255) { v = Math.Clamp(v, 0, 255); return new Color(v, v, v, a); }

    static Texture2D Generar(Tex tipo)
    {
        const int N = 16;
        var r = new Random(100 + (int)tipo);
        Image img = Raylib.GenImageColor(N, N, Color.White);
        for (int y = 0; y < N; y++)
            for (int x = 0; x < N; x++)
            {
                int n = r.Next(-12, 13);
                Color c = Color.White;
                switch (tipo)
                {
                    case Tex.Metal:
                        c = Gris(205 + n + (y % 8 == 0 ? -60 : 0) + (x % 8 == 0 ? -40 : 0) + (y % 8 == 1 ? 40 : 0));
                        break;
                    case Tex.Blindaje:
                        c = Gris(215 + n / 2);
                        if (x == 0 || y == 15) c = Gris(120);
                        if (x == 15 || y == 0) c = Gris(255);
                        if ((x == 2 || x == 13) && (y == 2 || y == 13)) c = Gris(110);
                        if (y == 9 && x > 4 && x < 11) c = Gris(150);
                        break;
                    case Tex.Edificio:
                        c = Gris(180 + n + (y % 4 == 0 ? -45 : 0) + ((x + (y / 4) * 4) % 8 == 0 ? -40 : 0));
                        break;
                    case Tex.Ventanas:
                        {
                            bool marco = x % 8 < 2 || y % 8 < 2;
                            bool encendida = ((x / 8) + (y / 8) * 3) % 3 == 0;
                            c = marco ? Gris(165 + n) : encendida ? new Color(255, 225, 130, 255) : new Color(55, 75 + y % 8 * 6, 120, 255);
                        }
                        break;
                    case Tex.Suelo: c = Gris(200 + n * 2 + (x == 0 || y == 0 ? -30 : 0)); break;
                    case Tex.Asfalto: c = Gris(150 + n * 2); if (x == 7 && y % 8 < 4) c = Gris(230); break;
                    case Tex.Arena: c = Gris(215 + n + (int)(Math.Sin((x + y * 2) * 0.8) * 14)); break;
                    case Tex.Nieve: c = Gris(238 + n / 2 - (r.Next(20) == 0 ? 30 : 0)); break;
                    case Tex.Roca: c = Gris(165 + n * 3); break;
                    case Tex.Lava:
                        {
                            double v = Math.Sin(x * Math.PI / 4) + Math.Cos(y * Math.PI / 4) + r.NextDouble();
                            c = v > 1 ? new Color(255, 220, 60, 255) : v > -0.2 ? new Color(245, 110, 20, 255) : new Color(150, 30, 15, 255);
                        }
                        break;
                    case Tex.Caja:
                        c = Gris(200 + n);
                        if (x < 2 || y < 2 || x > 13 || y > 13 || x == y || x == 15 - y) c = Gris(130 + n);
                        break;
                    case Tex.Franjas: c = (x + y) % 8 < 4 ? new Color(250, 200, 30, 255) : new Color(35, 35, 40, 255); break;
                    case Tex.Rejilla: c = Gris(y % 3 == 0 ? 80 : 180 + n); break;
                    case Tex.Luz: c = Gris(x > 2 && x < 13 && y > 2 && y < 13 ? 255 : 220); break;
                }
                Raylib.ImageDrawPixel(ref img, x, y, c);
            }
        var tex = Raylib.LoadTextureFromImage(img);
        Raylib.UnloadImage(img);
        Raylib.SetTextureFilter(tex, TextureFilter.Point);
        Raylib.SetTextureWrap(tex, TextureWrap.Repeat);
        return tex;
    }

    public static void Inicio3D(Camera3D cam, Color niebla, float distancia)
    {
        Camara = cam.Position;
        Raylib.BeginMode3D(cam);
        Raylib.SetShaderValue(shader, locCam, cam.Position, ShaderUniformDataType.Vec3);
        Raylib.SetShaderValue(shader, locColor, new Vector3(niebla.R / 255f, niebla.G / 255f, niebla.B / 255f), ShaderUniformDataType.Vec3);
        Raylib.SetShaderValue(shader, locNiebla, distancia, ShaderUniformDataType.Float);
        Raylib.BeginShaderMode(shader);
        Rlgl.DisableBackfaceCulling();
    }

    public static void Fin3D()
    {
        Raylib.EndShaderMode();
        Raylib.EndMode3D();
        Rlgl.EnableBackfaceCulling();
    }

    static Color Sombra(Color c, float k) => new((byte)Math.Min(255, c.R * k), (byte)Math.Min(255, c.G * k), (byte)Math.Min(255, c.B * k), c.A);

    static readonly Vector3 Sol = Vector3.Normalize(new(0.35f, 0.85f, 0.4f));

    /// Cara de cuatro puntos con luz calculada segun su normal (hacia fuera del centro de la pieza).
    static void CaraLuz(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 centro, float u, float v, Color col, bool brillo)
    {
        if (!brillo)
        {
            var n = Vector3.Cross(c - a, d - b);
            float l = n.Length();
            if (l > 1e-7f)
            {
                n /= l;
                if (Vector3.Dot(n, (a + b + c + d) * 0.25f - centro) < 0) n = -n;
                col = Sombra(col, 0.72f + 0.28f * Vector3.Dot(n, Sol));
            }
        }
        Cara(a, b, c, d, u, v, col);
    }

    static void Cara(Vector3 a, Vector3 b, Vector3 c, Vector3 d, float u, float v, Color col)
    {
        Rlgl.Color4ub(col.R, col.G, col.B, col.A);
        Rlgl.TexCoord2f(0, v); Rlgl.Vertex3f(a.X, a.Y, a.Z);
        Rlgl.TexCoord2f(u, v); Rlgl.Vertex3f(b.X, b.Y, b.Z);
        Rlgl.TexCoord2f(u, 0); Rlgl.Vertex3f(c.X, c.Y, c.Z);
        Rlgl.TexCoord2f(0, 0); Rlgl.Vertex3f(d.X, d.Y, d.Z);
    }

    /// Caja orientada. ax, ay, az son los ejes unitarios; tam el tamano total. escalaUV = unidades por repeticion (0 = una por cara).
    public static void Caja(Vector3 centro, Vector3 ax, Vector3 ay, Vector3 az, Vector3 tam, Tex tex, Color col, float escalaUV = 0, bool brillo = false)
    {
        Vector3 x = ax * tam.X * 0.5f, y = ay * tam.Y * 0.5f, z = az * tam.Z * 0.5f;
        Vector3 p000 = centro - x - y - z, p100 = centro + x - y - z, p110 = centro + x + y - z, p010 = centro - x + y - z;
        Vector3 p001 = centro - x - y + z, p101 = centro + x - y + z, p111 = centro + x + y + z, p011 = centro - x + y + z;
        float ux = 1, uy = 1, uz = 1;
        if (escalaUV > 0) { ux = tam.X / escalaUV; uy = tam.Y / escalaUV; uz = tam.Z / escalaUV; }
        Rlgl.SetTexture(texturas[tex].Id);
        Rlgl.Begin(DrawMode.Quads);
        CaraLuz(p001, p101, p111, p011, centro, ux, uy, col, brillo);
        CaraLuz(p100, p000, p010, p110, centro, ux, uy, col, brillo);
        CaraLuz(p101, p100, p110, p111, centro, uz, uy, col, brillo);
        CaraLuz(p000, p001, p011, p010, centro, uz, uy, col, brillo);
        CaraLuz(p011, p111, p110, p010, centro, ux, uz, col, brillo);
        CaraLuz(p000, p100, p101, p001, centro, ux, uz, col, brillo);
        Rlgl.End();
        Rlgl.SetTexture(0);
    }

    /// Tronco de piramide: base y tapa rectangulares de distinto tamano; "desvio" desplaza la tapa sobre az.
    public static void Tronco(Vector3 centro, Vector3 ax, Vector3 ay, Vector3 az, Vector2 baja, Vector2 alta, float alto, Tex tex, Color col, float desvio = 0, bool brillo = false)
    {
        Vector3 y = ay * alto * 0.5f;
        Vector3 b = centro - y - az * desvio * 0.5f, t = centro + y + az * desvio * 0.5f;
        Vector3 bx = ax * baja.X * 0.5f, bz = az * baja.Y * 0.5f, tx = ax * alta.X * 0.5f, tz = az * alta.Y * 0.5f;
        Vector3 p000 = b - bx - bz, p100 = b + bx - bz, p001 = b - bx + bz, p101 = b + bx + bz;
        Vector3 p010 = t - tx - tz, p110 = t + tx - tz, p011 = t - tx + tz, p111 = t + tx + tz;
        Rlgl.SetTexture(texturas[tex].Id);
        Rlgl.Begin(DrawMode.Quads);
        CaraLuz(p001, p101, p111, p011, centro, 1, 1, col, brillo);
        CaraLuz(p100, p000, p010, p110, centro, 1, 1, col, brillo);
        CaraLuz(p101, p100, p110, p111, centro, 1, 1, col, brillo);
        CaraLuz(p000, p001, p011, p010, centro, 1, 1, col, brillo);
        CaraLuz(p011, p111, p110, p010, centro, 1, 1, col, brillo);
        CaraLuz(p000, p100, p101, p001, centro, 1, 1, col, brillo);
        Rlgl.End();
        Rlgl.SetTexture(0);
    }

    /// Cilindro o cono de "lados" caras a lo largo de "eje" (unitario).
    public static void Cilindro(Vector3 centro, Vector3 eje, float radioA, float radioB, float largo, Tex tex, Color col, int lados = 8, bool brillo = false)
    {
        var u = Vector3.Normalize(Vector3.Cross(MathF.Abs(eje.Y) > 0.9f ? Vector3.UnitX : Vector3.UnitY, eje));
        var v = Vector3.Cross(eje, u);
        Vector3 a = centro - eje * largo * 0.5f, b = centro + eje * largo * 0.5f;
        Rlgl.SetTexture(texturas[tex].Id);
        Rlgl.Begin(DrawMode.Quads);
        var previo = u;
        for (int i = 1; i <= lados; i++)
        {
            float g = i * MathF.Tau / lados;
            var d = u * MathF.Cos(g) + v * MathF.Sin(g);
            CaraLuz(a + previo * radioA, a + d * radioA, b + d * radioB, b + previo * radioB, centro, 1, 1, col, brillo);
            CaraLuz(a, a, a + d * radioA, a + previo * radioA, centro, 1, 1, col, brillo);
            CaraLuz(b, b, b + previo * radioB, b + d * radioB, centro, 1, 1, col, brillo);
            previo = d;
        }
        Rlgl.End();
        Rlgl.SetTexture(0);
    }

    public static void Cubo(Vector3 centro, Vector3 tam, Tex tex, Color col, float escalaUV = 0, bool brillo = false)
        => Caja(centro, Vector3.UnitX, Vector3.UnitY, Vector3.UnitZ, tam, tex, col, escalaUV, brillo);

    /// Plano horizontal dividido en baldosas para que la niebla sea correcta.
    public static void Plano(float x0, float z0, float x1, float z1, float y, Tex tex, Color col, float escalaUV)
    {
        Rlgl.SetTexture(texturas[tex].Id);
        Rlgl.Begin(DrawMode.Quads);
        float u = (x1 - x0) / escalaUV, v = (z1 - z0) / escalaUV;
        Cara(new(x0, y, z1), new(x1, y, z1), new(x1, y, z0), new(x0, y, z0), u, v, col);
        Rlgl.End();
        Rlgl.SetTexture(0);
    }

    /// Haz o trazador entre dos puntos.
    public static void Haz(Vector3 a, Vector3 b, float grosor, Color col)
    {
        var d = b - a; float l = d.Length();
        if (l < 0.01f) return;
        var z = d / l;
        var x = Vector3.Normalize(Vector3.Cross(MathF.Abs(z.Y) > 0.99f ? Vector3.UnitX : Vector3.UnitY, z));
        var y = Vector3.Cross(z, x);
        Caja((a + b) * 0.5f, x, y, z, new(grosor, grosor, l), Tex.Blanco, col, 0, true);
    }
}
