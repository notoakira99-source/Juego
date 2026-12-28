using System.Numerics;
using Raylib_cs;

namespace Titanes;

/// "--capturas carpeta": recorre las pantallas y guarda imagenes (util para revisar cambios).
static partial class Program
{
    static void Capturar(RenderTexture2D lienzo, string carpeta)
    {
        Directory.CreateDirectory(carpeta);
        var reloj = new System.Diagnostics.Stopwatch();
        void Foto(string nombre)
        {
            for (int i = 0; i < 2; i++)
            {
                Raylib.BeginTextureMode(lienzo);
                DibujarPantalla();
                Raylib.EndTextureMode();
                Raylib.BeginDrawing();
                Raylib.DrawTexturePro(lienzo.Texture, new Rectangle(0, 0, W, -H), new Rectangle(0, 0, W * 2, H * 2), Vector2.Zero, 0, Color.White);
                Raylib.EndDrawing();
            }
            var img = Raylib.LoadImageFromTexture(lienzo.Texture);
            Raylib.ImageFlipVertical(ref img);
            Raylib.ImageResizeNN(ref img, W * 2, H * 2);
            Raylib.ExportImage(img, Path.Combine(carpeta, nombre + ".png"));
            Raylib.UnloadImage(img);
        }
        void Simular(float segundos, Mando m = default)
        {
            for (int i = 0; i < (int)(segundos * 60); i++) partida.Actualizar(1f / 60, m);
        }

        foreach (var p in new[] { Pantalla.Lobby, Pantalla.Pilotos, Pantalla.Armamento, Pantalla.Pase, Pantalla.Tienda, Pantalla.Carrera, Pantalla.Opciones, Pantalla.Ayuda })
        { pantalla = p; Foto("menu_" + p.ToString().ToLower()); }

        G.Jugadores = 60; G.Modo = 3;
        partida = new Partida(G, G.Modo, 11) { Automatica = true };
        pantalla = Pantalla.Jugando;
        Simular(4); Foto("01_avion");
        for (int i = 0; i < 60 * 40 && partida.Yo.Estado != Estado.Caida; i++) partida.Actualizar(1f / 60, default);
        Simular(1.5f); Foto("02_caida");
        for (int i = 0; i < 60 * 40 && partida.Yo.Estado == Estado.Caida; i++) partida.Actualizar(1f / 60, default);
        Simular(12); Foto("03_suelo");
        tercera = true; Foto("04_tercera"); tercera = false;
        pantalla = Pantalla.Mapa; Foto("07_mapa");
        pantalla = Pantalla.Inventario; Foto("08_mochila");
        partida.Yo.Dinero = 9000; pantalla = Pantalla.Compras; Foto("09_tienda");
        pantalla = Pantalla.Jugando;

        // rendimiento del dibujado en el peor momento
        reloj.Start();
        for (int i = 0; i < 60; i++) { Raylib.BeginTextureMode(lienzo); DibujarPantalla(); Raylib.EndTextureMode(); Raylib.BeginDrawing(); Raylib.EndDrawing(); }
        Console.WriteLine($"dibujado: {reloj.Elapsed.TotalMilliseconds / 60:0.0} ms por fotograma");

        // campo de tiro: armas en primera persona
        G.Modo = Datos.Modos.Length - 1;
        partida = new Partida(G, G.Modo, 3);
        tercera = false;
        Simular(0.5f); Foto("10_campo_fusil");
        apuntando = true; Foto("11_campo_mira"); apuntando = false;
        Simular(0.5f, new Mando { Ranura2 = true }); apuntando = true; Foto("12_campo_sniper"); apuntando = false;
        Simular(0.5f, new Mando { Ranura1 = true }); Simular(0.1f, new Mando { Fuego = true, FuegoNuevo = true }); Foto("13_disparo");
        partida.Automatica = false; partida.Yo.Pos = new(14, 0, -20); partida.Yo.Yaw = 0; partida.Yo.Pitch = 0;
        Simular(0.1f, new Mando { Titan = true }); Simular(3);
        tercera = true; Foto("05_titan"); tercera = false; Foto("06_titan_cabina");

        // fin de partida
        G.Modo = 2;
        partida = new Partida(G, G.Modo, 21) { Automatica = true };
        for (int i = 0; i < 60 * 900 && partida.Fin == FinPartida.Jugando; i++)
        {
            partida.Actualizar(1f / 60, default);
            if (i == 60 * 100) { pantalla = Pantalla.Jugando; Foto("14_media_partida"); }
        }
        pantalla = Pantalla.Resultado; Foto("15_resultado");
        salir = true;
    }
}
