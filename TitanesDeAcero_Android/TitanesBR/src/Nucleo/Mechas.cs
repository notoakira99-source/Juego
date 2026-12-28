using Raylib_cs;
namespace Titanes;

// Via: 0 inicial, 1 clasificatoria (Coste = puntos), 2 cajas, 3 piezas (Coste), 4 evento
public record Mecha(string Nombre, float Vida, float Vel, int Variante, Color Color, string A, string B, int Hab, int Via, int Coste = 0);

public static class Mechas
{
    static Color C(int r, int g, int b) => new(r, g, b, 255);
    public static readonly string[] Hab = { "Impulso", "Escudo", "Reparación", "Descarga PEM", "Radar" };
    public static readonly Mecha[] Lista =
    {
        new("Vanguardia", 520, 11, 0, C(70,120,210), "metra", "auto", 1, 0),
        new("Colibrí",    380, 15, 1, C(235,190,50), "metra", "plasma", 0, 0),
        new("Goliat",     700,  9, 2, C(190,70,55),  "auto", "grana", 2, 0),
        new("Espectro",   420, 13, 3, C(120,80,180), "riel", "metra", 4, 1, 300),
        new("Centinela",  600, 10, 0, C(60,170,160), "laser", "riel", 1, 1, 900),
        new("Emperador",  760, 10, 2, C(215,175,60), "riel", "misil", 3, 1, 1800),
        new("Supernova",  560, 10, 4, C(230,110,40), "plasma", "misil", 4, 2),
        new("Avispón",    360, 16, 1, C(120,210,70), "laser", "metra", 3, 2),
        new("Fénix",      440, 13, 5, C(220,60,50),  "llama", "misil", 2, 3, 30),
        new("Coloso",     820,  8, 2, C(130,135,150),"grana", "misil", 1, 3, 60),
        new("Aurora",     500, 12, 4, C(120,200,255),"laser", "plasma", 2, 4),
        new("Ceniza",     540, 12, 5, C(90,80,90),   "llama", "auto", 0, 4),
    };
    public const int PuntosEvento = 8;
    // el evento cambia cada semana
    public static int Evento => 10 + (DateTime.Now.DayOfYear / 7) % 2;

    public static bool Tiene(Guardado g, int i) => Lista[i].Via == 0 || g.Mechas.Contains(i);
    public static void Dar(Guardado g, int i) { if (!Tiene(g, i)) g.Mechas.Add(i); }

    public static void FinDePartida(Guardado g, bool top5)
    {
        g.Piezas += top5 ? 4 : 2;
        if (g.EventoId != Evento) { g.EventoId = Evento; g.EventoPuntos = 0; }
        g.EventoPuntos += top5 ? 2 : 1;
        if (g.EventoPuntos >= PuntosEvento) Dar(g, Evento);
        for (int i = 0; i < Lista.Length; i++)
            if (Lista[i].Via == 1 && g.Rango >= Lista[i].Coste) Dar(g, i);
    }
}
