using System.Numerics;
using Raylib_cs;

namespace Titanes;

public static partial class Modelos
{
    public static (string, string, float, float)? Equipo;

    static void ArmaBrazo(ref Marco m, string id, float x, float y, float gz, float anim, float r)
    {
        var luz = Datos.Armas[id].Color;
        y -= MathF.Sin(r * MathF.PI) * 0.35f;
        float cae = MathF.Sin(r * MathF.PI) * 0.6f;
        m.C(x, y, 1.15f + gz, 0.48f, 0.46f, 0.5f, Metal, Tex.Metal);
        m.C(x, y + 0.26f, 1.15f + gz, 0.1f, 0.08f, 0.4f, luz, Tex.Luz, true);
        switch (id)
        {
            case "metra":
                for (int i = 0; i < 4; i++)
                {
                    float g = anim * 2 + i * MathF.PI / 2;
                    m.Cil(x + MathF.Cos(g) * 0.14f, y + MathF.Sin(g) * 0.14f, 1.85f + gz, 2, 0.065f, 0.95f, Negro);
                }
                m.C(x, y - 0.4f - cae, 1.1f + gz, 0.34f, 0.34f, 0.34f, Negro, Tex.Caja);
                break;
            case "auto":
                m.Cil(x, y, 1.9f + gz, 2, 0.16f, 1.1f, Negro); m.C(x, y, 2.5f + gz, 0.42f, 0.28f, 0.22f, Metal, Tex.Rejilla);
                m.C(x, y - 0.4f - cae, 1.2f + gz, 0.2f, 0.4f, 0.3f, luz, Tex.Caja);
                break;
            case "plasma":
                for (int i = -1; i <= 1; i++) m.Cil(x + i * 0.2f, y, 1.75f + gz, 2, 0.11f, 0.7f, Negro);
                m.C(x, y + 0.35f + cae, 1.1f + gz, 0.24f, 0.2f, 0.34f, luz, Tex.Luz, true);
                break;
            case "misil":
                m.C(x, y, 1.65f + gz, 0.68f, 0.6f, 0.6f, Negro, Tex.Caja);
                for (int i = 0; i < 6; i++)
                    if (r <= 0 || r * 6 > i) m.Cil(x + i % 3 * 0.2f - 0.2f, y - 0.12f + i / 3 * 0.24f, 1.98f + gz, 2, 0.075f, 0.1f, luz);
                break;
            case "riel":
            case "laser":
                float abre = 0.13f + MathF.Sin(r * MathF.PI) * 0.18f;
                m.C(x - abre, y, 2.1f + gz, 0.08f, 0.26f, 1.5f, Negro, Tex.Metal); m.C(x + abre, y, 2.1f + gz, 0.08f, 0.26f, 1.5f, Negro, Tex.Metal);
                m.Cil(x, y, 1.9f + gz, 2, 0.07f, 1.1f, luz, Tex.Luz, -1, 8, true);
                break;
            case "grana":
                m.Cil(x, y, 1.95f + gz, 2, 0.24f, 0.85f, Negro);
                for (int i = 0; i < 6; i++)
                {
                    float g = i * MathF.PI / 3 + r * MathF.PI * 4;
                    m.Cil(x + MathF.Cos(g) * 0.3f, y + MathF.Sin(g) * 0.3f, 1.35f + gz, 2, 0.1f, 0.45f, luz);
                }
                break;
            case "llama":
                m.Cil(x, y, 1.9f + gz, 2, 0.11f, 1.1f, Metal); m.C(x, y - 0.14f, 2.45f + gz, 0.1f, 0.1f, 0.1f, luz, Tex.Luz, true);
                m.Cil(x, y - 0.38f - cae, 1.2f + gz, 2, 0.2f, 0.75f, new Color(190, 60, 40, 255));
                break;
            default:
                m.Cil(x, y, 1.8f + gz, 2, 0.18f, 0.9f, Negro);
                break;
        }
    }
}
