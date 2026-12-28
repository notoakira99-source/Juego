using Raylib_cs;
namespace Titanes;

static partial class Program
{
    static int visto;
    static void Hangar()
    {
        Cuadro(200, 34, 432, 318);
        for (int i = 0; i < Mechas.Lista.Length; i++)
        {
            int x = 210 + i % 3 * 140, y = 44 + i / 3 * 34;
            if (Boton(Mechas.Lista[i].Nombre, x, y, 132, true, visto == i, 26)) { visto = i; if (Mechas.Tiene(G, i)) { G.Mecha = i; G.Guardar(); } }
            if (!Mechas.Tiene(G, i)) Raylib.DrawRectangle(x + 5, y + 10, 6, 6, Hud.Rojo);
        }
        var m = Mechas.Lista[visto];
        bool tiene = Mechas.Tiene(G, visto);
        Texto(m.Nombre, 210, 192, Hud.Amarillo, 20);
        Texto($"Blindaje {m.Vida}    Velocidad {m.Vel}", 210, 222, Hud.Blanco);
        Texto($"Brazos: {Datos.Armas[m.A].Nombre} y {Datos.Armas[m.B].Nombre}", 210, 240, Hud.Blanco);
        Texto($"Habilidad (Q): {Mechas.Hab[m.Hab]}", 210, 258, Hud.Cian);
        var como = tiene ? (G.Mecha == visto ? "Equipado" : "Desbloqueado") : m.Via switch
        {
            1 => $"Llega a {m.Coste} puntos en Clasificatoria ({G.Rango})",
            2 => "Sale en las cajas de la tienda",
            3 => $"Canjea {m.Coste} piezas (tienes {G.Piezas})",
            _ => visto == Mechas.Evento ? $"Evento semanal: {(G.EventoId == visto ? G.EventoPuntos : 0)}/{Mechas.PuntosEvento} puntos" : "Vuelve en el próximo evento",
        };
        Texto(como, 210, 286, tiene ? Hud.Verde : Hud.Gris);
        if (!tiene && m.Via == 3 && Boton("Canjear piezas", 210, 308, 150, G.Piezas >= m.Coste, false, 28)) { G.Piezas -= m.Coste; Mechas.Dar(G, visto); G.Mecha = visto; G.Guardar(); }
    }
}
