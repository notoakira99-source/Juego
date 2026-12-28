using System.Numerics;
using Raylib_cs;

namespace Titanes;

static partial class Program
{
    const int W = Escena.W, H = Escena.H;
    static int cajaRanura, pagina;

    static void Texto(string s, int x, int y, Color c, int tam = 10) => Hud.Texto(s, x, y, c, tam);
    static void Centrado(string s, int y, Color c, int tam = 10) => Hud.Centrado(s, y, c, tam);
    static void Cuadro(int x, int y, int w, int h) => Raylib.DrawRectangle(x, y, w, h, Hud.Panel);

    static bool Boton(string texto, int x, int y, int w, bool activo = true, bool marcado = false, int h = 20)
    {
        var r = new Rectangle(x, y, w, h);
        bool encima = activo && Raylib.CheckCollisionPointRec(raton, r);
        Raylib.DrawRectangleRec(r, marcado ? new Color(60, 90, 160, 240) : encima ? new Color(45, 60, 100, 240) : new Color(16, 22, 40, 220));
        Raylib.DrawRectangleLinesEx(r, 1, marcado ? Hud.Amarillo : encima ? Hud.Cian : new Color(70, 80, 110, 255));
        Texto(texto, x + (w - Hud.Ancho(texto)) / 2, y + (h - 10) / 2 + 1, activo ? Hud.Blanco : new Color(110, 112, 130, 255));
        if (!encima || cambio || !Raylib.IsMouseButtonPressed(MouseButton.Left)) return false;
        Audio.Sfx("menu");
        return true;
    }

    /// Selector "< valor >": devuelve -1, 0 o 1.
    static int Selector(string etiqueta, string valor, int x, int y, int w)
    {
        Texto(etiqueta, x, y + 6, Hud.Gris);
        int d = 0;
        if (Boton("<", x + 80, y, 18)) d = -1;
        Cuadro(x + 100, y, w - 120, 20);
        Texto(valor, x + 100 + (w - 120 - Hud.Ancho(valor)) / 2, y + 6, Hud.Blanco);
        if (Boton(">", x + w - 18, y, 18)) d = 1;
        return d;
    }

    static int Girar(int v, int d, int n) => (v + d + n) % n;

    static void DibujarPantalla()
    {
        switch (pantalla)
        {
            case Pantalla.Jugando: DibujarJuego(); break;
            case Pantalla.Mapa: DibujarJuego(); MapaGrande(); break;
            case Pantalla.Inventario: DibujarJuego(); Inventario(); break;
            case Pantalla.Compras: DibujarJuego(); Compras(); break;
            case Pantalla.Pausa: DibujarJuego(); Pausa(); break;
            case Pantalla.Resultado: Resultados(); break;
            default:
                if (pantalla == Pantalla.Opciones && opcionesDesdePausa) { DibujarJuego(); Raylib.DrawRectangle(0, 0, W, H, new Color(0, 0, 0, 180)); Opciones(); break; }
                Fondo();
                if (pantalla != Pantalla.Ayuda) Barra();
                switch (pantalla)
                {
                    case Pantalla.Lobby: Lobby(); break;
                    case Pantalla.Pilotos: Pilotos(); break;
                    case Pantalla.Mechas: Hangar(); break;
                    case Pantalla.Armamento: Armamento(); break;
                    case Pantalla.Pase: PaseBatalla(); break;
                    case Pantalla.Tienda: Cosmeticos(); break;
                    case Pantalla.Carrera: Carrera(); break;
                    case Pantalla.Opciones: Opciones(); break;
                    case Pantalla.Ayuda: Ayuda(); break;
                }
                break;
        }
    }

    static void DibujarJuego()
    {
        if (partida == null) return;
        bool primera = PrimeraPersona();
        camara = Escena.Camara(partida, !primera, apuntando, G.Fov);
        Escena.Dibujar(partida, camara, primera, apuntando);
        if (pantalla is Pantalla.Jugando) Hud.Dibujar(partida, camara, apuntando, primera);
        if (partida.Fin != FinPartida.Jugando)
        {
            Raylib.DrawRectangle(0, 130, W, 70, new Color(0, 0, 0, 190));
            Centrado(partida.Fin == FinPartida.Victoria ? "VICTORIA" : "ELIMINADO", 140, partida.Fin == FinPartida.Victoria ? Hud.Amarillo : Hud.Rojo, 30);
            Centrado($"Puesto {partida.Puesto} de {partida.EquiposTotales}", 178, Hud.Blanco);
        }
    }

    // ------------------------------------------------------------- lobby
    static void Fondo()
    {
        var c = Datos.Clases[G.Clase];
        var mk = Mechas.Lista[pantalla == Pantalla.Mechas ? visto : G.Mecha];
        Raylib.ClearBackground(new Color(14, 18, 34, 255));
        Raylib.DrawRectangleGradientV(0, 0, W, 250, new Color(20, 26, 52, 255), new Color(120, 80, 110, 255));
        var azar = new Random(3);
        for (int i = 0; i < 90; i++) Raylib.DrawRectangle(azar.Next(W), azar.Next(150), 1, 1, new Color(255, 255, 255, 80 + (int)(60 * MathF.Sin(tiempo + i))));
        var cam = new Camera3D(new(0, 4.2f, 13), new(0, 2.6f, 0), Vector3.UnitY, 40, CameraProjection.Perspective);
        // el mecha se coloca a la izquierda desplazando la camara
        float lado = pantalla == Pantalla.Lobby ? 1.4f : 4.6f;
        cam.Position.X += lado; cam.Target.X += lado;
        Arte.Inicio3D(cam, new Color(120, 80, 110, 255), 90);
        Arte.Plano(-40, -40, 40, 20, 0, Tex.Suelo, new Color(90, 90, 115, 255), 4);
        for (int i = -5; i <= 5; i++)
            Arte.Cubo(new(i * 7, 2 + Math.Abs(i * 37 % 5), -26 - Math.Abs(i % 3) * 4), new(5, 4 + Math.Abs(i * 37 % 5) * 2, 4), Tex.Ventanas, new Color(80, 70, 110, 255), 4);
        Arte.Cubo(new(0, 0.1f, 0), new(7, 0.25f, 7), Tex.Franjas, Color.White, 2);
        float giro = 0.45f + MathF.Sin(tiempo * 0.4f) * 0.5f;
        Modelos.Pintura = G.Pintura > 0 ? new[] { G.Pintura, G.Pintura, G.Pintura, G.Pintura } : null;
        Modelos.Equipo = (mk.A, mk.B, 0, 0);
        Modelos.Dibujar(Forma.Mecha, new(0, 0.2f, 0), giro, mk.Color, 0, 4.8f, 0, false, 255, tiempo, mk.Variante);
        Modelos.Equipo = null; Modelos.Pintura = null;
        Modelos.Dibujar(Forma.Piloto, new(-2.9f, 0.2f, 2.4f), 0.35f, G.Pintura > 0 ? Modelos.Paleta[G.Pintura] : c.Color, 0, 1.9f, 0, false, 255, tiempo);
        Arte.Fin3D();
    }

    static void Barra()
    {
        Cuadro(0, 0, W, 26);
        var tabs = new (string, Pantalla)[] { ("JUGAR", Pantalla.Lobby), ("PILOTOS", Pantalla.Pilotos), ("MECHAS", Pantalla.Mechas), ("ARMAS", Pantalla.Armamento), ("PASE", Pantalla.Pase), ("TIENDA", Pantalla.Tienda), ("CARRERA", Pantalla.Carrera), ("OPCIONES", Pantalla.Opciones), ("AYUDA", Pantalla.Ayuda) };
        int x = 6;
        foreach (var (n, p) in tabs)
        {
            int w = Hud.Ancho(n) + 8;
            if (Boton(n, x, 3, w, true, pantalla == p)) { opcionesDesdePausa = false; pagina = 0; Ir(p); }
            x += w + 3;
        }
        var s = $"Nv {G.Nivel}   {G.Creditos} cr   {G.Nucleos} nu";
        Texto(s, W - Hud.Ancho(s) - 8, 9, Hud.Amarillo);
    }

    static void Lobby()
    {
        Texto("TITANES DE ACERO", 18, 44, Hud.Blanco, 30);
        Texto("BATTLE ROYALE", 20, 78, Hud.Amarillo, 20);
        Texto($"{Datos.Clases[G.Clase].Nombre}, a los mandos de {Mechas.Lista[G.Mecha].Nombre}", 20, 108, Hud.Cian);

        int x = 408;
        var modo = Datos.Modos[G.Modo];
        Cuadro(x - 10, 36, 234, 314);
        int d = Selector("Modo", "", x, 46, 214);
        if (d != 0) G.Modo = Girar(G.Modo, d, Datos.Modos.Length);
        Texto(modo.Nombre, x, 78, Hud.Amarillo, 20);
        Parrafo(modo.Desc, x, 106, 214, Hud.Blanco);
        if (!modo.Entrenamiento)
        {
            d = Selector("Rivales", G.Jugadores.ToString(), x, 158, 214);
            if (d != 0) G.Jugadores = Math.Clamp(G.Jugadores + d * 20, 40, 100);
            d = Selector("Bots", new[] { "Recluta", "Veterano", "Élite" }[G.Dificultad], x, 188, 214);
            if (d != 0) G.Dificultad = Girar(G.Dificultad, d, 3);
        }
        if (modo.Clasificatoria) Texto($"{Progreso.NombreRango(G.Rango)}, {G.Rango} pts", x, 226, Hud.Amarillo);
        if (Boton(modo.Entrenamiento ? "ENTRENAR" : "DESPLEGAR", x, 296, 214, true, true, 42)) Comenzar();

        Cuadro(12, 262, 300, 66);
        for (int i = 0; i < 3; i++)
        {
            var ds = Progreso.Desafios[G.Desafios[i]];
            Texto(ds.Texto, 20, 270 + i * 20, G.Cumplido[i] ? Hud.Verde : Hud.Blanco);
            Texto(G.Cumplido[i] ? "Listo" : $"{G.Avance[i]}/{ds.Meta}", 274, 270 + i * 20, Hud.Gris);
        }
        if (Boton("Salir", 12, H - 24, 60)) salir = true;
    }

    static int Parrafo(string s, int x, int y, int ancho, Color c)
    {
        var linea = "";
        foreach (var palabra in s.Split(' '))
        {
            var t = linea == "" ? palabra : linea + " " + palabra;
            if (Hud.Ancho(t) > ancho && linea != "") { Texto(linea, x, y, c); y += 12; linea = palabra; }
            else linea = t;
        }
        Texto(linea, x, y, c);
        return y + 12;
    }

    static void Pilotos()
    {
        Cuadro(270, 34, 362, 318);
        for (int i = 0; i < Datos.Clases.Length; i++)
        {
            var c = Datos.Clases[i];
            if (Boton(c.Nombre, 278 + i % 2 * 174, 42 + i / 2 * 24, 170, true, G.Clase == i)) G.Clase = i;
            Raylib.DrawRectangle(280 + i % 2 * 174, 44 + i / 2 * 24, 3, 16, c.Color);
        }
        var s = Datos.Clases[G.Clase];
        int y = 122;
        Texto($"Táctica (Q): {s.Tactica}", 278, y, Hud.Cian); y = Parrafo(s.DescTactica, 278, y + 13, 346, Hud.Blanco) + 6;
        Texto("Pasiva", 278, y, Hud.Cian); y = Parrafo(s.Pasiva, 278, y + 13, 346, Hud.Blanco) + 6;
        Texto($"El mecha se elige en MECHAS", 278, y, Hud.Amarillo); y += 14;
        Parrafo("El mecha se llama una vez por partida (F). Se carga con el tiempo, el daño y las bajas. Cae del cielo delante de ti. En él: clic y clic derecho disparan, Q impulso, C pisotón.", 278, y, 346, Hud.Gris);
    }

    static void Armamento()
    {
        Cuadro(230, 34, 402, 318);
        Texto("Caja de armamento: se compra en las tiendas de la isla ($5000)", 238, 40, Hud.Amarillo);
        if (Boton($"Principal: {Datos.ArmasPie[G.CajaPrincipal].Nombre}", 238, 54, 192, true, cajaRanura == 0)) cajaRanura = 0;
        if (Boton($"Secundaria: {Datos.ArmasPie[G.CajaSecundaria].Nombre}", 434, 54, 192, true, cajaRanura == 1)) cajaRanura = 1;
        for (int i = 0; i < Datos.ListaArmas.Length; i++)
        {
            var a = Datos.ListaArmas[i];
            bool sel = (cajaRanura == 0 ? G.CajaPrincipal : G.CajaSecundaria) == a.Id;
            if (Boton(a.Nombre, 238 + i % 3 * 130, 80 + i / 3 * 22, 128, true, sel))
                if (cajaRanura == 0) G.CajaPrincipal = a.Id; else G.CajaSecundaria = a.Id;
        }
        var w = Datos.ArmasPie[cajaRanura == 0 ? G.CajaPrincipal : G.CajaSecundaria];
        int y = 196;
        Texto(w.Nombre, 238, y, w.Color, 20);
        Stat("Daño", w.Dano * w.Perdigones / 115f, $"{w.Dano}{(w.Perdigones > 1 ? $" x{w.Perdigones}" : "")}", y + 26);
        Stat("Cadencia", w.Cadencia / 13f, $"{w.Cadencia:0.#}/s", y + 40);
        Stat("Alcance", Math.Min(1, w.Caida / 250f), w.Explosion > 0 ? "explosivo" : $"{w.Caida} m", y + 54);
        Stat("Precisión", 1 - w.Dispersion / 0.07f, "", y + 68);
        Texto($"Cargador {w.Cargador}   Recarga {w.Recarga:0.0} s   Munición {Datos.NombreMunicion[(int)w.Municion]}", 238, y + 86, Hud.Blanco);
        Parrafo("En la isla cada arma aparece en 5 rarezas. Cuanto más alta, más daño y recarga más rápida, y puede traer mira, cargador, empuñadura o silenciador.", 238, y + 104, 388, Hud.Gris);

        static void Stat(string n, float k, string v, int y)
        {
            Texto(n, 238, y, Hud.Gris);
            Raylib.DrawRectangle(310, y + 2, 200, 6, new Color(40, 45, 65, 255));
            Raylib.DrawRectangle(310, y + 2, (int)(200 * Math.Clamp(k, 0.02f, 1)), 6, Hud.Cian);
            Texto(v, 518, y, Hud.Blanco);
        }
    }

    static void PaseBatalla()
    {
        Cuadro(150, 34, 482, 318);
        int nivel = Progreso.NivelPase(G);
        Texto($"Pase de temporada: nivel {nivel}/{Progreso.NivelesPase}", 158, 40, Hud.Amarillo);
        float k = nivel >= Progreso.NivelesPase ? 1 : G.Xp % Progreso.XpNivelPase / (float)Progreso.XpNivelPase;
        Raylib.DrawRectangle(158, 54, 300, 6, new Color(40, 45, 65, 255)); Raylib.DrawRectangle(158, 54, (int)(300 * k), 6, Hud.Cian);
        Texto($"{G.Xp} XP totales", 466, 52, Hud.Gris);
        for (int i = 0; i < Progreso.NivelesPase; i++)
        {
            int x = 158 + i % 5 * 94, y = 66 + i / 5 * 42;
            bool cobrado = i < G.PaseCobrado, listo = !cobrado && i < nivel;
            Raylib.DrawRectangle(x, y, 92, 40, cobrado ? new Color(30, 70, 45, 230) : listo ? new Color(90, 75, 25, 230) : new Color(20, 26, 44, 230));
            Raylib.DrawRectangleLines(x, y, 92, 40, listo ? Hud.Amarillo : new Color(70, 80, 110, 255));
            Texto($"{i + 1}", x + 3, y + 2, Hud.Gris);
            Parrafo(Progreso.Pase[i].Texto, x + 4, y + 13, 86, cobrado ? Hud.Verde : Hud.Blanco);
        }
        if (Boton("Cobrar recompensas", 300, 324, 180, G.PaseCobrado < nivel, G.PaseCobrado < nivel))
        {
            while (Progreso.Cobrar(G)) { }
            Audio.Sfx("subir");
            G.Guardar();
        }
    }

    static void Cosmeticos()
    {
        Cuadro(230, 34, 402, 318);
        Texto("Pinturas (piloto y Titán)", 238, 40, Hud.Amarillo);
        for (int i = 0; i < Progreso.NombrePintura.Length; i++)
        {
            bool tiene = G.Pinturas.Contains(i);
            int x = 238 + i % 3 * 130, y = 54 + i / 3 * 24;
            var etiqueta = tiene ? Progreso.NombrePintura[i] : $"{Progreso.NombrePintura[i]} {Progreso.PrecioPintura[i]}";
            if (Boton(etiqueta, x, y, 126, tiene || G.Creditos >= Progreso.PrecioPintura[i], G.Pintura == i))
            {
                if (!tiene) { G.Creditos -= Progreso.PrecioPintura[i]; G.Pinturas.Add(i); }
                G.Pintura = i; G.Guardar();
            }
            if (i > 0) Raylib.DrawRectangle(x + 3, y + 3, 4, 14, Modelos.Paleta[i]);
        }
        Texto("Estelas de planeo", 238, 156, Hud.Amarillo);
        for (int i = 0; i < Progreso.NombreEstela.Length; i++)
        {
            bool tiene = G.Estelas.Contains(i);
            int x = 238 + i % 3 * 130, y = 170 + i / 3 * 24;
            if (Boton(tiene ? Progreso.NombreEstela[i] : $"{Progreso.NombreEstela[i]} {Progreso.PrecioEstela[i]}", x, y, 126, tiene || G.Creditos >= Progreso.PrecioEstela[i], G.Estela == i))
            {
                if (!tiene) { G.Creditos -= Progreso.PrecioEstela[i]; G.Estelas.Add(i); }
                G.Estela = i; G.Guardar();
            }
            Raylib.DrawRectangle(x + 3, y + 3, 4, 14, Escena.ColorEstela(i));
        }
        Texto("Caja de suministros (núcleos ganados jugando)", 238, 228, Hud.Amarillo);
        Parrafo("80 núcleos: un mecha, pintura o estela al azar que no tengas, o créditos si ya tienes todo. No hay pagos con dinero real.", 238, 242, 388, Hud.Gris);
        if (Boton("Abrir caja (80 núcleos)", 238, 272, 180, G.Nucleos >= 80)) AbrirCaja();
        if (premio != "") Texto(premio, 238, 300, Hud.Verde);
    }

    static string premio = "";
    static void AbrirCaja()
    {
        G.Nucleos -= 80;
        var faltan = Enumerable.Range(0, Progreso.NombrePintura.Length).Where(i => !G.Pinturas.Contains(i)).Select(i => (tipo: 0, i))
            .Concat(Enumerable.Range(0, Progreso.NombreEstela.Length).Where(i => !G.Estelas.Contains(i)).Select(i => (tipo: 1, i))).Concat(Enumerable.Range(0, Mechas.Lista.Length).Where(i => Mechas.Lista[i].Via == 2 && !Mechas.Tiene(G, i)).Select(i => (tipo: 2, i))).ToList();
        if (faltan.Count == 0) { G.Creditos += 700; premio = "Has recibido 700 créditos"; }
        else
        {
            var (tipo, i) = faltan[Random.Shared.Next(faltan.Count)];
            if (tipo == 2) { Mechas.Dar(G, i); premio = $"Nuevo mecha: {Mechas.Lista[i].Nombre}"; }
            else if (tipo == 0) { G.Pinturas.Add(i); premio = $"Nueva pintura: {Progreso.NombrePintura[i]}"; }
            else { G.Estelas.Add(i); premio = $"Nueva estela: {Progreso.NombreEstela[i]}"; }
        }
        Audio.Sfx("cofre");
        G.Guardar();
    }

    static void Carrera()
    {
        Cuadro(270, 34, 362, 318);
        Texto("Tu carrera", 280, 42, Hud.Amarillo, 20);
        var filas = new (string, string)[]
        {
            ("Nivel", $"{G.Nivel}  ({G.Xp % 1000}/1000 XP)"), ("Rango clasificatorio", $"{Progreso.NombreRango(G.Rango)}  ({G.Rango} pts)"),
            ("Partidas", $"{G.Partidas}"), ("Victorias", $"{G.Victorias}"), ("Entre los 5 mejores", $"{G.Top5}"),
            ("Eliminaciones", $"{G.Bajas}"), ("Muertes", $"{G.Muertes}"), ("Bajas por muerte", $"{G.Bajas / (float)Math.Max(1, G.Muertes):0.00}"),
            ("Récord de bajas", $"{G.MejorBajas}"), ("Daño total", $"{(int)G.DanoTotal}"),
        };
        for (int i = 0; i < filas.Length; i++) { Texto(filas[i].Item1, 280, 72 + i * 16, Hud.Gris); Texto(filas[i].Item2, 440, 72 + i * 16, Hud.Blanco); }
        Texto("Título", 280, 244, Hud.Amarillo);
        for (int i = 0; i < Progreso.NombreTitulo.Length; i++)
            if (Boton(Progreso.NombreTitulo[i], 280 + i % 3 * 116, 258 + i / 3 * 23, 113, G.Titulos.Contains(i), G.Titulo == i)) G.Titulo = i;
    }

    static void Opciones()
    {
        Cuadro(150, 34, 340, 312);
        Centrado("OPCIONES", 42, Hud.Amarillo, 20);
        int x = 170, y = 68, w = 300, d;
        if ((d = Selector("Sensibilidad", $"{G.Sensibilidad:0.0}", x, y, w)) != 0) G.Sensibilidad = Math.Clamp(G.Sensibilidad + d * 0.1f, 0.2f, 3);
        if ((d = Selector("Campo visual", $"{G.Fov:0}", x, y += 24, w)) != 0) G.Fov = Math.Clamp(G.Fov + d * 5, 60, 105);
        if ((d = Selector("Efectos", $"{(int)MathF.Round(G.VolSfx * 10)}", x, y += 24, w)) != 0) G.VolSfx = Math.Clamp(G.VolSfx + d * 0.1f, 0, 1);
        if ((d = Selector("Música", $"{(int)MathF.Round(G.VolMusica * 10)}", x, y += 24, w)) != 0) G.VolMusica = Math.Clamp(G.VolMusica + d * 0.1f, 0, 1);
        if ((d = Selector("Cámara", tercera ? "Tercera persona" : "Primera persona", x, y += 24, w)) != 0) G.TerceraPersona = tercera = !tercera;
        if ((d = Selector("Invertir Y", G.InvertirY ? "Sí" : "No", x, y += 24, w)) != 0) G.InvertirY = !G.InvertirY;
        if ((d = Selector("Asistencia", G.AyudaApuntado ? "Sí" : "No", x, y += 24, w)) != 0) G.AyudaApuntado = !G.AyudaApuntado;
        if ((d = Selector("Números daño", G.NumerosDano ? "Sí" : "No", x, y += 24, w)) != 0) G.NumerosDano = !G.NumerosDano;
        AplicarVolumen();
        Centrado("F11: pantalla completa", y + 28, Hud.Gris);
        if (Boton("Volver", 270, 316, 100) || !cambio && Nueva(KeyboardKey.Escape)) { G.Guardar(); Ir(opcionesDesdePausa ? Pantalla.Pausa : Pantalla.Lobby); }
    }

    static readonly (string, string)[] controles =
    {
        ("W A S D", "moverse"), ("Ratón / flechas", "apuntar"), ("Clic izq. / J", "disparar"), ("Clic der. / K", "mira"),
        ("SHIFT", "correr"), ("ESPACIO", "saltar y trepar"), ("CTRL / C", "agacharse, deslizarse"), ("R", "recargar"),
        ("E", "usar, coger, reanimar"), ("1  2  rueda", "cambiar arma"), ("3  /  4", "elegir / usar cura"), ("H  /  G", "elegir / lanzar granada"),
        ("Q", "habilidad táctica"), ("F", "llamar al Titán"), ("X", "cuchillada"), ("Z / botón central", "marcar"),
        ("M", "mapa (clic: marcar)"), ("TAB", "mochila"), ("V", "1ª / 3ª persona"), ("ESC / P", "pausa"),
    };

    static void Ayuda()
    {
        Raylib.DrawRectangle(0, 0, W, H, new Color(8, 10, 20, 215));
        Centrado("CÓMO SE JUEGA", 8, Hud.Amarillo, 20);
        var pasos = new[]
        {
            "1. Salta del avión, planea y aterriza. Abre cofres y recoge armas, escudos y curas.",
            "2. La zona se cierra en 6 círculos. Fuera de ella pierdes vida.",
            "3. Gana dinero con contratos y bajas; gástalo en las tiendas (columnas verdes).",
            "4. Si caes: en Solo peleas en el Gulag; en equipo te reaniman o recuperan tu estandarte",
            "   en una baliza (columnas azules) o tienda. Carga tu Titán y llámalo con F.",
            "5. Gana el último equipo en pie.",
        };
        for (int i = 0; i < pasos.Length; i++) Texto(pasos[i], 40, 36 + i * 14, Hud.Blanco);
        for (int i = 0; i < controles.Length; i++)
        {
            int x = i < 10 ? 60 : 350, y = 130 + i % 10 * 18;
            Texto(controles[i].Item1, x, y, Hud.Cian);
            Texto(controles[i].Item2, x + 110, y, Hud.Blanco);
        }
        if (Boton("Entendido", 270, H - 28, 100, true, true) || !cambio && (Nueva(KeyboardKey.Escape) || Nueva(KeyboardKey.Enter)))
        {
            G.VioTutorial = true; G.Guardar();
            Ir(partida == null ? Pantalla.Lobby : Pantalla.Pausa);
        }
    }

    // ------------------------------------------------------------- ventanas en partida
    static void MapaGrande()
    {
        var zona = new Rectangle(150, 10, 340, 340);
        Raylib.DrawRectangle(0, 0, W, H, new Color(0, 0, 0, 150));
        Hud.Mapa(partida, zona, Vector2.Zero, Datos.Lado * 2, true);
        Cuadro(8, 10, 136, 132);
        Texto("MAPA", 14, 16, Hud.Amarillo, 20);
        Parrafo("Clic: poner marca. Tus compañeros van hacia ella.", 14, 40, 126, Hud.Blanco);
        Texto("$ tienda", 14, 84, Hud.Verde); Texto("+ baliza", 14, 96, new Color(80, 160, 255, 255));
        Texto("! contrato", 14, 108, Hud.Amarillo); Texto("J jefe", 14, 120, Color.Orange);
        if (Boton("Cerrar (M)", 508, 326, 120)) Ir(Pantalla.Jugando);
        if (!cambio && Raylib.IsMouseButtonPressed(MouseButton.Left) && Raylib.CheckCollisionPointRec(raton, zona))
        {
            float v = Datos.Lado * 2;
            var pos = new Vector3(-(raton.X - zona.X - zona.Width / 2) / zona.Width * v, 0, -(raton.Y - zona.Y - zona.Height / 2) / zona.Height * v);
            partida.Marcas.RemoveAll(m => m.De == partida.Yo);
            partida.Marcas.Add(new Marca { Pos = pos, De = partida.Yo, Texto = "Destino", Vida = 90 });
            Audio.Sfx("marca");
        }
    }

    static void Inventario()
    {
        var a = partida.Yo;
        Raylib.DrawRectangle(0, 0, W, H, new Color(0, 0, 0, 160));
        Cuadro(70, 24, 500, 312);
        Texto("MOCHILA", 82, 30, Hud.Amarillo, 20);
        Texto($"Nivel de mochila {a.Mochila}   Casco {a.Casco}   Escudo {a.NivelEscudo}", 220, 36, Hud.Gris);
        for (int i = 0; i < 2; i++)
        {
            var w = a.Armas[i];
            int y = 56 + i * 44;
            Cuadro(80, y, 480, 40);
            if (w == null) { Texto($"Ranura {i + 1} vacía", 90, y + 15, Hud.Gris); continue; }
            Texto($"{w.Nombre}  -  {Datos.NombreRareza[(int)w.Rareza]}", 90, y + 7, Datos.ColorRareza[(int)w.Rareza]);
            var acc = string.Join(", ", Datos.NombreAcc.Where((_, k) => w.Acc[k]));
            Texto(acc == "" ? "Sin accesorios" : acc, 90, y + 23, Hud.Gris);
            if (Boton("Soltar", 480, y + 10, 70)) { a.Ranura = i; partida.SoltarArma(a); }
        }
        Texto("Curas (clic: usar)", 82, 148, Hud.Cian);
        for (int i = 0; i < 5; i++)
            if (Boton($"{Datos.NombreCura[i]}  x{a.Curas[i]}", 82, 162 + i * 22, 150, a.Curas[i] > 0, a.CuraSel == i)) { a.CuraSel = i; partida.EmpezarCura(a); Ir(Pantalla.Jugando); }
        Texto("Granadas", 250, 148, Hud.Cian);
        for (int i = 0; i < 4; i++)
            if (Boton($"{Datos.NombreGranada[i]}  x{a.Granadas[i]}", 250, 162 + i * 22, 140, a.Granadas[i] > 0, a.GranadaSel == i)) a.GranadaSel = i;
        Texto("Munición", 410, 148, Hud.Cian);
        for (int i = 0; i < 6; i++) Texto($"{Datos.NombreMunicion[i]}: {a.Balas[i]}/{partida.Maximo(a, ClaseBotin.Municion, i)}", 410, 164 + i * 16, Hud.Blanco);
        if (Boton("Cerrar (TAB)", 260, 306, 120)) Ir(Pantalla.Jugando);
    }

    static void Compras()
    {
        var a = partida.Yo;
        Raylib.DrawRectangle(0, 0, W, H, new Color(0, 0, 0, 120));
        Cuadro(170, 40, 300, 270);
        Centrado("TIENDA DE CAMPO", 48, Hud.Verde, 20);
        Centrado($"Tienes ${a.Dinero}", 72, Hud.Amarillo);
        for (int i = 0; i < Partida.Articulos.Length; i++)
        {
            var (n, precio) = Partida.Articulos[i];
            bool activo = a.Dinero >= precio && (i != 2 || partida.Actores.Any(o => o.Equipo == a.Equipo && o.Estado == Estado.Muerto));
            bool tecla = !cambio && Raylib.IsKeyPressed(KeyboardKey.One + i) && activo;
            if (Boton($"{i + 1}. {n}  ${precio}", 186, 88 + i * 23, 268, activo) || tecla)
            {
                bool ok = partida.Comprar(a, i);
                if (ok && i is 4 or 6) Ir(Pantalla.Jugando);
            }
        }
        Centrado("La partida no se detiene mientras compras", 278, Hud.Gris);
        if (Boton("Cerrar (E)", 270, 290, 100)) Ir(Pantalla.Jugando);
    }

    static void Pausa()
    {
        Raylib.DrawRectangle(0, 0, W, H, new Color(0, 0, 0, 160));
        Centrado("PAUSA", 80, Hud.Amarillo, 30);
        if (Boton("Continuar", 250, 130, 140) || !cambio && (Nueva(KeyboardKey.Escape) || Nueva(KeyboardKey.P))) Ir(Pantalla.Jugando);
        if (Boton("Opciones", 250, 156, 140)) { opcionesDesdePausa = true; Ir(Pantalla.Opciones); }
        if (Boton("Controles", 250, 182, 140)) Ir(Pantalla.Ayuda);
        if (partida.Fin != FinPartida.Jugando) { if (Boton("Ver resultados", 250, 208, 140)) Ir(Pantalla.Resultado); }
        else if (Boton(partida.Entrenamiento ? "Salir" : "Abandonar partida", 250, 208, 140)) Abandonar();
    }

    static void Resultados()
    {
        var p = partida;
        var victoria = p.Fin == FinPartida.Victoria;
        Raylib.ClearBackground(new Color(14, 18, 34, 255));
        Raylib.DrawRectangleGradientV(0, 0, W, H, victoria ? new Color(90, 70, 20, 255) : new Color(50, 20, 34, 255), new Color(10, 12, 24, 255));
        Centrado(victoria ? "VICTORIA DE ACERO" : "FIN DE LA PARTIDA", 16, victoria ? Hud.Amarillo : Hud.Blanco, 30);
        Centrado($"Puesto {p.Puesto} de {p.EquiposTotales}  -  {p.Modo.Nombre}", 52, Hud.Cian);
        if (!victoria && p.Asesino != null) Centrado($"Te eliminó {p.Asesino.Nombre} ({p.ArmaAsesina})", 66, Hud.Rojo);
        else if (!victoria && p.ArmaAsesina != "") Centrado($"Causa: {p.ArmaAsesina}", 66, Hud.Rojo);

        Cuadro(40, 84, 560, 16 + p.Modo.Equipo * 18);
        string[] cab = { "Combatiente", "Bajas", "Asist.", "Derribos", "Daño", "Reanim." };
        int[] xs = { 50, 250, 310, 370, 450, 520 };
        for (int i = 0; i < cab.Length; i++) Texto(cab[i], xs[i], 88, Hud.Gris);
        int y = 102;
        foreach (var a in p.Actores.Where(a => a.Equipo == p.Yo.Equipo))
        {
            string[] v = { $"{a.Nombre} ({a.Def.Nombre})", $"{a.Bajas}", $"{a.Asistencias}", $"{a.Derribos}", $"{(int)a.Dano}", $"{a.Reanimados}" };
            for (int i = 0; i < v.Length; i++) Texto(v[i], xs[i], y, a.Humano ? Hud.Amarillo : Hud.Blanco);
            y += 18;
        }
        y = 182;
        Centrado($"+{p.XpGanada} XP     +{p.CreditosGanados} créditos{(victoria ? "     +40 núcleos" : "")}", y, Hud.Verde);
        Centrado($"Nivel {G.Nivel}   Pase {Progreso.NivelPase(G)}/{Progreso.NivelesPase}{(G.PaseCobrado < Progreso.NivelPase(G) ? "  (hay recompensas por cobrar)" : "")}", y + 16, Hud.Blanco);
        if (p.Modo.Clasificatoria) Centrado($"Rango: {Progreso.NombreRango(G.Rango)}  {(p.RangoGanado >= 0 ? "+" : "")}{p.RangoGanado} pts", y + 32, Hud.Amarillo);
        var top = p.Actores.Where(a => !a.Neutral).OrderByDescending(a => a.Bajas).Take(3).ToList();
        Centrado("Más letales: " + string.Join("   ", top.Select(a => $"{a.Nombre} {a.Bajas}")), y + 52, Hud.Gris);

        if (Boton("Jugar otra vez", 190, 300, 126, true, true, 26)) Comenzar();
        if (Boton("Volver al menú", 324, 300, 126, true, false, 26) || !cambio && Nueva(KeyboardKey.Escape)) Abandonar();
    }
}
