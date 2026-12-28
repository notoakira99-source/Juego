using System.Text.Json;

namespace Titanes;

public class Guardado
{
    // perfil y progreso
    public int Xp { get; set; }
    public int Creditos { get; set; } = 500;
    public int Nucleos { get; set; }                       // moneda premium: solo se gana jugando
    public int PaseCobrado { get; set; }
    public int Rango { get; set; }                         // puntos de clasificatoria
    public List<int> Pinturas { get; set; } = new() { 0 };
    public List<int> Estelas { get; set; } = new() { 0 };
    public List<int> Titulos { get; set; } = new() { 0 };
    public int Pintura { get; set; }
    public int Estela { get; set; }
    public int Titulo { get; set; }

    public List<int> Mechas { get; set; } = new();
    public int Mecha { get; set; }
    public int Piezas { get; set; }
    public int EventoId { get; set; }
    public int EventoPuntos { get; set; }

    // estadisticas
    public int Partidas { get; set; }
    public int Victorias { get; set; }
    public int Top5 { get; set; }
    public int Bajas { get; set; }
    public int Muertes { get; set; }
    public int MejorBajas { get; set; }
    public float DanoTotal { get; set; }

    // desafios diarios
    public string FechaDesafios { get; set; } = "";
    public int[] Desafios { get; set; } = new int[3];
    public int[] Avance { get; set; } = new int[3];
    public bool[] Cumplido { get; set; } = new bool[3];

    // preferencias de partida
    public int Clase { get; set; }
    public int Modo { get; set; }
    public int Jugadores { get; set; } = 60;
    public int Dificultad { get; set; } = 1;
    public string CajaPrincipal { get; set; } = "fusil";
    public string CajaSecundaria { get; set; } = "sniper";

    // opciones
    public float Sensibilidad { get; set; } = 1f;
    public bool InvertirY { get; set; }
    public float VolSfx { get; set; } = 0.7f;
    public float VolMusica { get; set; } = 0.35f;
    public bool TerceraPersona { get; set; }
    public float Fov { get; set; } = 80;
    public bool AyudaApuntado { get; set; }
    public bool NumerosDano { get; set; } = true;
    public bool VioTutorial { get; set; }

    public int Nivel => 1 + Xp / 1000;

    static string Ruta => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "TitanesDeAceroBR", "perfil.json");

    public static Guardado Cargar()
    {
        try
        {
            if (File.Exists(Ruta))
            {
                var g = JsonSerializer.Deserialize<Guardado>(File.ReadAllText(Ruta)) ?? new Guardado();
                g.Sanear();
                return g;
            }
        }
        catch (Exception e) { Console.WriteLine($"No se pudo leer el perfil: {e.Message}"); }
        return new Guardado();
    }

    public void Sanear()
    {
        Mechas ??= new();
        if (Mecha < 0 || Mecha >= Titanes.Mechas.Lista.Length || !Titanes.Mechas.Tiene(this, Mecha)) Mecha = 0;
        Clase = Math.Clamp(Clase, 0, Datos.Clases.Length - 1);
        Modo = Math.Clamp(Modo, 0, Datos.Modos.Length - 1);
        Jugadores = Math.Clamp(Jugadores, 24, 100);
        Dificultad = Math.Clamp(Dificultad, 0, 2);
        if (!Datos.ArmasPie.ContainsKey(CajaPrincipal ?? "")) CajaPrincipal = "fusil";
        if (!Datos.ArmasPie.ContainsKey(CajaSecundaria ?? "")) CajaSecundaria = "sniper";
        Pinturas ??= new() { 0 }; Estelas ??= new() { 0 }; Titulos ??= new() { 0 };
        if (Desafios is not { Length: 3 }) Desafios = new int[3];
        if (Avance is not { Length: 3 }) Avance = new int[3];
        if (Cumplido is not { Length: 3 }) Cumplido = new bool[3];
        Pintura = Math.Clamp(Pintura, 0, Progreso.NombrePintura.Length - 1);
        Estela = Math.Clamp(Estela, 0, Progreso.NombreEstela.Length - 1);
        Titulo = Math.Clamp(Titulo, 0, Progreso.NombreTitulo.Length - 1);
    }

    public void Guardar()
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Ruta));
            File.WriteAllText(Ruta, JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true }));
        }
        catch (Exception e) { Console.WriteLine($"No se pudo guardar el perfil: {e.Message}"); }
    }
}

public record Desafio(string Texto, int Meta, int Xp, int Creditos);
public record Premio(string Texto, int Tipo, int Valor);   // 0 creditos, 1 nucleos, 2 pintura, 3 estela, 4 titulo

public static class Progreso
{
    public static readonly string[] NombrePintura = { "Original", "Carmesí", "Ámbar", "Solar", "Esmeralda", "Turquesa", "Cobalto", "Amatista", "Glaciar", "Sombra" };
    public static readonly string[] NombreEstela = { "Blanca", "Cian", "Fuego", "Toxina", "Neón", "Oro" };
    public static readonly string[] NombreTitulo = { "Recluta", "Piloto", "Cazador", "Superviviente", "Titán", "Leyenda de Acero", "Imparable" };
    public static readonly int[] PrecioPintura = { 0, 800, 800, 1000, 1000, 1200, 1200, 1500, 2000, 2500 };
    public static readonly int[] PrecioEstela = { 0, 600, 900, 900, 1500, 3000 };
    public const int XpNivelPase = 750, NivelesPase = 30;

    public static readonly Premio[] Pase = CrearPase();
    static Premio[] CrearPase()
    {
        var p = new Premio[NivelesPase];
        for (int i = 0; i < NivelesPase; i++)
            p[i] = i % 3 == 2 ? new Premio("50 núcleos", 1, 50) : new Premio($"{200 + i * 20} créditos", 0, 200 + i * 20);
        p[3] = new("Pintura Carmesí", 2, 1); p[6] = new("Estela Cian", 3, 1); p[9] = new("Título Cazador", 4, 2);
        p[12] = new("Pintura Turquesa", 2, 5); p[15] = new("Estela Fuego", 3, 2); p[18] = new("Título Superviviente", 4, 3);
        p[21] = new("Pintura Amatista", 2, 7); p[24] = new("Estela Neón", 3, 4); p[27] = new("Pintura Sombra", 2, 9);
        p[29] = new("Título Leyenda de Acero", 4, 5);
        return p;
    }

    public static int NivelPase(Guardado g) => Math.Min(NivelesPase, g.Xp / XpNivelPase);

    public static bool Cobrar(Guardado g)
    {
        if (g.PaseCobrado >= NivelPase(g)) return false;
        var p = Pase[g.PaseCobrado++];
        switch (p.Tipo)
        {
            case 0: g.Creditos += p.Valor; break;
            case 1: g.Nucleos += p.Valor; break;
            case 2: if (!g.Pinturas.Contains(p.Valor)) g.Pinturas.Add(p.Valor); else g.Creditos += 500; break;
            case 3: if (!g.Estelas.Contains(p.Valor)) g.Estelas.Add(p.Valor); else g.Creditos += 500; break;
            case 4: if (!g.Titulos.Contains(p.Valor)) g.Titulos.Add(p.Valor); else g.Creditos += 500; break;
        }
        return true;
    }

    public static readonly Desafio[] Desafios =
    {
        new("Elimina 5 enemigos", 5, 600, 200),          // 0 bajas
        new("Inflige 1500 de daño", 1500, 600, 200),     // 1 daño
        new("Abre 8 cofres", 8, 400, 150),               // 2 cofres
        new("Juega 3 partidas", 3, 500, 150),            // 3 partidas
        new("Termina entre los 5 mejores", 1, 800, 300), // 4 top5
        new("Completa 2 contratos", 2, 600, 250),        // 5 contratos
        new("Reanima o recupera 2 compañeros", 2, 500, 200), // 6 reanimar
        new("Llama a tu Titán 2 veces", 2, 500, 200),    // 7 titan
    };

    public static void RenovarDiarios(Guardado g)
    {
        var hoy = DateTime.Now.ToString("yyyy-MM-dd");
        if (g.FechaDesafios == hoy) return;
        g.FechaDesafios = hoy;
        var r = new Random(hoy.GetHashCode());
        var ids = Enumerable.Range(0, Desafios.Length).OrderBy(_ => r.Next()).Take(3).ToArray();
        g.Desafios = ids;
        g.Avance = new int[3];
        g.Cumplido = new bool[3];
    }

    public static void Sumar(Guardado g, int tipo, int cantidad)
    {
        for (int i = 0; i < 3; i++)
        {
            if (g.Desafios[i] != tipo || g.Cumplido[i]) continue;
            var d = Desafios[tipo];
            g.Avance[i] = Math.Min(d.Meta, g.Avance[i] + cantidad);
            if (g.Avance[i] >= d.Meta) { g.Cumplido[i] = true; g.Xp += d.Xp; g.Creditos += d.Creditos; }
        }
    }

    static readonly string[] rangos = { "Bronce", "Plata", "Oro", "Platino", "Diamante", "Maestro", "Depredador" };
    public static string NombreRango(int puntos)
    {
        int t = Math.Min(puntos / 600, rangos.Length - 1);
        return t >= 5 ? rangos[t] : $"{rangos[t]} {new[] { "III", "II", "I" }[puntos % 600 / 200]}";
    }
}
