using System.Numerics;
using Raylib_cs;

namespace Titanes;

enum Pantalla { Lobby, Pilotos, Mechas, Armamento, Pase, Tienda, Carrera, Opciones, Ayuda, Jugando, Pausa, Mapa, Inventario, Compras, Resultado }

static partial class Program
{
    static Guardado G;
    static Pantalla pantalla = Pantalla.Lobby;
    static Partida partida;
    static bool salir, cambio, apuntando, tercera, opcionesDesdePausa;
    static Vector2 raton;
    static float tiempo;
    static Camera3D camara;

    static int Main(string[] args)
    {
        if (args.Contains("--prueba")) return Prueba.Ejecutar(args);

        G = Guardado.Cargar();
        Progreso.RenovarDiarios(G);
        tercera = G.TerceraPersona;
        Raylib.SetConfigFlags(ConfigFlags.ResizableWindow | ConfigFlags.VSyncHint);
        Raylib.InitWindow(Tactil.Activo ? 0 : 1280, Tactil.Activo ? 0 : 720, "Titanes de Acero: Battle Royale");
        Raylib.SetExitKey(KeyboardKey.Null);
        Raylib.SetTargetFPS(60);
        Arte.Cargar();
        Audio.Cargar();
        AplicarVolumen();
        var lienzo = Raylib.LoadRenderTexture(Escena.W, Escena.H);
        Raylib.SetTextureFilter(lienzo.Texture, TextureFilter.Point);
        if (!G.VioTutorial) pantalla = Pantalla.Ayuda;

        int c = Array.IndexOf(args, "--capturas");
        if (c >= 0 && c + 1 < args.Length) Capturar(lienzo, args[c + 1]);

        while (!salir && !Raylib.WindowShouldClose())
        {
            float dt = MathF.Min(Raylib.GetFrameTime(), 1f / 30);
            tiempo += dt;
            cambio = false;
            if (Raylib.IsKeyPressed(KeyboardKey.F11)) Raylib.ToggleBorderlessWindowed();

            int sw = Raylib.GetScreenWidth(), sh = Raylib.GetScreenHeight();
            float esc = MathF.Min(sw / (float)Escena.W, sh / (float)Escena.H);
            var destino = new Rectangle((sw - Escena.W * esc) / 2, (sh - Escena.H * esc) / 2, Escena.W * esc, Escena.H * esc);
            raton = (Raylib.GetMousePosition() - new Vector2(destino.X, destino.Y)) / esc;

            bool enJuego = pantalla == Pantalla.Jugando;
            Tactil.Actualizar(enJuego, pantalla is Pantalla.Mapa or Pantalla.Inventario or Pantalla.Compras);
            Musica();
            // la partida sigue viva mientras se consulta el mapa, la mochila o la tienda
            if (pantalla is Pantalla.Jugando or Pantalla.Mapa or Pantalla.Inventario or Pantalla.Compras) Jugar(dt);

            Raylib.BeginTextureMode(lienzo);
            DibujarPantalla();
            Raylib.EndTextureMode();

            Raylib.BeginDrawing();
            Raylib.ClearBackground(Color.Black);
            Raylib.DrawTexturePro(lienzo.Texture, new Rectangle(0, 0, Escena.W, -Escena.H), destino, Vector2.Zero, 0, Color.White);
            Tactil.Dibujar();
            Raylib.EndDrawing();
        }
        G.Guardar();
        Raylib.CloseAudioDevice();
        Raylib.CloseWindow();
        return 0;
    }

    public static void Arrancar() => Main(Array.Empty<string>());

    static void AplicarVolumen() { Audio.VolumenSfx = G.VolSfx; Audio.VolumenMusica = G.VolMusica; }

    static void Musica()
    {
        if (partida == null || pantalla is not (Pantalla.Jugando or Pantalla.Mapa or Pantalla.Inventario or Pantalla.Compras))
        {
            Audio.Musica("menu");
            return;
        }
        // en partida reina el silencio para oir los pasos; la musica entra en momentos clave
        var yo = partida.Yo;
        bool jefe = partida.Jefe is { Vivo: true } j && Vector3.Distance(j.Pos, yo.Pos) < 90;
        bool final = partida.Fase >= 4 || yo.EnGulag;
        Audio.Musica(jefe ? "jefe" : final ? "combate" : partida.Entrenamiento || yo.Estado is Estado.Avion or Estado.Caida ? "explorar" : "");
    }

    static void Ir(Pantalla p)
    {
        if (p == Pantalla.Jugando) Raylib.DisableCursor(); else Raylib.EnableCursor();
        pantalla = p;
        cambio = true;       // evita que la misma tecla actue dos veces en un fotograma
    }

    static void Comenzar()
    {
        Progreso.RenovarDiarios(G);
        partida = new Partida(G, G.Modo, Environment.TickCount);
        apuntando = false;
        G.Guardar();
        Ir(Pantalla.Jugando);
    }

    static void Abandonar()
    {
        partida = null;
        G.Guardar();
        Ir(Pantalla.Lobby);
    }

    static bool Tecla(KeyboardKey k) => Raylib.IsKeyDown(k) || Tactil.Mantenida(k);
    static bool Nueva(KeyboardKey k) => Raylib.IsKeyPressed(k) || Tactil.Pulsada(k);

    static Mando LeerMando(float dt)
    {
        var m = new Mando();
        m.Mover.X = (Tecla(KeyboardKey.D) ? 1 : 0) - (Tecla(KeyboardKey.A) ? 1 : 0);
        m.Mover.Y = (Tecla(KeyboardKey.W) ? 1 : 0) - (Tecla(KeyboardKey.S) ? 1 : 0);
        var md = Raylib.GetMouseDelta() * 0.0025f * G.Sensibilidad;
        if (Tactil.Activo) { md = Tactil.Mirada * 0.004f * G.Sensibilidad; if (Tactil.Mover != Vector2.Zero) m.Mover = Tactil.Mover; }
        md.X += ((Tecla(KeyboardKey.Right) ? 1 : 0) - (Tecla(KeyboardKey.Left) ? 1 : 0)) * 2.4f * dt;
        md.Y += ((Tecla(KeyboardKey.Down) ? 1 : 0) - (Tecla(KeyboardKey.Up) ? 1 : 0)) * 1.7f * dt;
        m.Fuego = !Tactil.Activo && Raylib.IsMouseButtonDown(MouseButton.Left) || Tecla(KeyboardKey.J);
        m.FuegoNuevo = !Tactil.Activo && Raylib.IsMouseButtonPressed(MouseButton.Left) || Nueva(KeyboardKey.J);
        m.Apuntar = !Tactil.Activo && Raylib.IsMouseButtonDown(MouseButton.Right) || Tecla(KeyboardKey.K);
        m.Salto = Tecla(KeyboardKey.Space); m.SaltoNuevo = Nueva(KeyboardKey.Space);
        m.Agacharse = Tecla(KeyboardKey.LeftControl) || Tecla(KeyboardKey.C);
        m.AgacharseNuevo = Nueva(KeyboardKey.LeftControl) || Nueva(KeyboardKey.C);
        m.Correr = Tecla(KeyboardKey.LeftShift) || Tactil.Activo && Tactil.Mover.Y > 0.9f;
        m.Recargar = Nueva(KeyboardKey.R);
        m.Usar = Nueva(KeyboardKey.E); m.UsarMantenido = Tecla(KeyboardKey.E);
        float rueda = Raylib.GetMouseWheelMove();
        m.Cambiar = rueda != 0 || Nueva(KeyboardKey.Y);
        m.Ranura1 = Nueva(KeyboardKey.One); m.Ranura2 = Nueva(KeyboardKey.Two);
        m.SiguienteCura = Nueva(KeyboardKey.Three);
        m.Curar = Nueva(KeyboardKey.Four);
        m.SiguienteGranada = Nueva(KeyboardKey.H);
        m.Granada = Nueva(KeyboardKey.G);
        m.Tactica = Nueva(KeyboardKey.Q);
        m.Titan = Nueva(KeyboardKey.F);
        m.Marcar = Nueva(KeyboardKey.Z) || Raylib.IsMouseButtonPressed(MouseButton.Middle);
        m.Golpe = Nueva(KeyboardKey.X) || partida.Yo.Veh != null && m.AgacharseNuevo;
        m.Soltar = Nueva(KeyboardKey.Backspace);

        // mando: palancas, gatillos y botones principales
        if (Raylib.IsGamepadAvailable(0))
        {
            float Eje(GamepadAxis a) { float v = Raylib.GetGamepadAxisMovement(0, a); return MathF.Abs(v) < 0.18f ? 0 : v; }
            bool B(GamepadButton b) => Raylib.IsGamepadButtonDown(0, b);
            bool N(GamepadButton b) => Raylib.IsGamepadButtonPressed(0, b);
            if (Eje(GamepadAxis.LeftX) != 0 || Eje(GamepadAxis.LeftY) != 0) m.Mover = new(Eje(GamepadAxis.LeftX), -Eje(GamepadAxis.LeftY));
            md += new Vector2(Eje(GamepadAxis.RightX) * 2.8f, Eje(GamepadAxis.RightY) * 1.9f) * dt * G.Sensibilidad;
            m.Fuego |= B(GamepadButton.RightTrigger2); m.FuegoNuevo |= N(GamepadButton.RightTrigger2);
            m.Apuntar |= B(GamepadButton.LeftTrigger2);
            m.Salto |= B(GamepadButton.RightFaceDown); m.SaltoNuevo |= N(GamepadButton.RightFaceDown);
            m.Agacharse |= B(GamepadButton.RightFaceRight); m.AgacharseNuevo |= N(GamepadButton.RightFaceRight);
            m.Correr |= B(GamepadButton.LeftThumb);
            m.Usar |= N(GamepadButton.RightFaceLeft); m.UsarMantenido |= B(GamepadButton.RightFaceLeft);
            m.Recargar |= N(GamepadButton.RightFaceLeft);
            m.Cambiar |= N(GamepadButton.RightFaceUp);
            m.Tactica |= N(GamepadButton.LeftTrigger1); m.Granada |= N(GamepadButton.RightTrigger1);
            m.Titan |= N(GamepadButton.LeftFaceUp); m.Curar |= N(GamepadButton.LeftFaceDown);
            m.Marcar |= N(GamepadButton.LeftFaceRight); m.Golpe |= N(GamepadButton.RightThumb);
        }

        // ayuda de apuntado: frena y atrae un poco la mira sobre enemigos visibles
        if (G.AyudaApuntado && (m.Apuntar || m.Fuego))
        {
            var a = partida.Yo;
            foreach (var o in partida.Actores)
            {
                if (o.Equipo == a.Equipo || !o.Vivo) continue;
                var v = o.Centro - a.Ojo;
                if (v.Length() > 70) continue;
                float dy = MathF.IEEERemainder(MathF.Atan2(v.X, v.Z) - a.Yaw, MathF.Tau), dp = MathF.Atan2(v.Y, MathF.Sqrt(v.X * v.X + v.Z * v.Z)) - a.Pitch;
                if (MathF.Abs(dy) > 0.09f || MathF.Abs(dp) > 0.09f || !partida.Mapa.Ve(a.Ojo, o.Centro)) continue;
                md *= 0.65f;
                md.X -= dy * MathF.Min(1, dt * 5); md.Y -= dp * MathF.Min(1, dt * 5);
                break;
            }
        }
        if (G.InvertirY) md.Y = -md.Y;
        if (apuntando && partida.Yo.Arma != null) md /= MathF.Max(1, partida.Yo.Arma.Def.Zoom * 0.8f);
        m.Mirar = md;
        return m;
    }

    static void Jugar(float dt)
    {
        var mando = new Mando();
        bool mandoPausa = Raylib.IsGamepadAvailable(0) && Raylib.IsGamepadButtonPressed(0, GamepadButton.MiddleRight);
        if (pantalla == Pantalla.Jugando)
        {
            if (Nueva(KeyboardKey.Escape) || Nueva(KeyboardKey.P) || mandoPausa || !Raylib.IsWindowFocused()) { Ir(Pantalla.Pausa); return; }
            if (Nueva(KeyboardKey.M)) { Ir(Pantalla.Mapa); return; }
            if (Nueva(KeyboardKey.Tab) && partida.Yo.Vivo) { Ir(Pantalla.Inventario); return; }
            if (Nueva(KeyboardKey.V)) G.TerceraPersona = tercera = !tercera;
            mando = LeerMando(dt);
            if (mando.Usar && partida.Yo.EnPie && partida.Yo.Veh == null && partida.Cercano(partida.Yo).accion == AccionUsar.Tienda) { Ir(Pantalla.Compras); return; }
            apuntando = mando.Apuntar && partida.Yo.Estado == Estado.Activo && partida.Yo.Veh == null;
        }
        else
        {
            apuntando = false;
            if (!cambio && (Nueva(KeyboardKey.Escape) || pantalla == Pantalla.Mapa && Nueva(KeyboardKey.M) || pantalla == Pantalla.Inventario && Nueva(KeyboardKey.Tab) || pantalla == Pantalla.Compras && Nueva(KeyboardKey.E))) { Ir(Pantalla.Jugando); return; }
            if (pantalla == Pantalla.Compras && !partida.TiendaAbierta || pantalla == Pantalla.Inventario && !partida.Yo.Vivo) { Ir(Pantalla.Jugando); return; }
        }
        partida.Actualizar(dt, mando);
        bool enEquipo = partida.Actores.Any(a => a.Equipo == partida.Yo.Equipo && a != partida.Yo && a.Vivo);
        if (partida.Fin != FinPartida.Jugando && (partida.TiempoFin > (enEquipo ? 4 : 2.8f) || partida.TiempoFin > 0.6f && Nueva(KeyboardKey.Space)))
        {
            G.Guardar();
            Ir(Pantalla.Resultado);
        }
    }

    static bool PrimeraPersona()
    {
        var a = partida.Observado;
        if (!a.Humano || a.Estado is not (Estado.Activo or Estado.Avion)) return false;
        if (partida.Fin != FinPartida.Jugando && !a.Vivo) return false;
        return !tercera && a.Estado == Estado.Activo && (a.Veh == null || a.Veh.EsTitan && a.Veh.Conductor == a);
    }
}
