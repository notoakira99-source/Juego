using System.Diagnostics;
using System.Numerics;

namespace Titanes;

/// Partidas completas jugadas solo por la IA, para comprobar que las reglas cierran.
public static class Prueba
{
    public static int Ejecutar(string[] args)
    {
        int fallos = 0;
        int repeticiones = args.Contains("--rapida") ? 1 : 2;
        for (int modo = 0; modo < Datos.Modos.Length - 1; modo++)
            for (int rep = 0; rep < repeticiones; rep++)
            {
                var g = new Guardado { Dificultad = 1, Jugadores = rep == 0 ? 60 : 100, Clase = (modo + rep) % 6 };
                var p = new Partida(g, modo, 100 + modo * 17 + rep) { Automatica = true };
                var reloj = Stopwatch.StartNew();
                int armados = 0, titanes = 0, subidos = 0, maxGulag = 0;
                int paso = 0;
                for (; paso < 60 * 900 && p.Fin == FinPartida.Jugando; paso++)
                {
                    p.Actualizar(1f / 60, default);
                    if (paso == 60 * 60) armados = p.Actores.Count(a => a.Armas[0] != null);
                    if (paso % 60 == 0)
                    {
                        titanes = Math.Max(titanes, p.Vehiculos.Count(v => v.EsTitan));
                        subidos = Math.Max(subidos, p.Actores.Count(a => a.Veh != null));
                        maxGulag = Math.Max(maxGulag, p.Actores.Count(a => a.UsoGulag && !a.Neutral));
                        if (args.Contains("--traza") && paso % 1800 == 0)
                            Console.WriteLine($"  t={paso / 60,3} vivos={p.JugadoresVivos} equipos={p.EquiposVivos} fase={p.Fase} radio={p.RadioZona:0} botin={p.Botines.Count} bajas={p.Actores.Sum(a => a.Bajas)}");
                    }
                }
                // tras morir la persona la partida de prueba termina; el resto se sigue para ver que hay ganador
                int puesto = p.Puesto;
                for (; paso < 60 * 900 && p.EquiposVivos > 1; paso++) p.Actualizar(1f / 60, default);
                bool ok = p.Fin != FinPartida.Jugando && p.EquiposVivos <= 1;
                if (!ok) fallos++;
                int bajas = p.Actores.Sum(a => a.Bajas);
                Console.WriteLine($"{(ok ? "OK   " : "FALLO")} {Datos.Modos[modo].Nombre,-15} {g.Jugadores,3}j  dura {paso / 3600}:{paso / 60 % 60:00}  puesto {puesto,3}/{p.EquiposTotales,-3} bajas {bajas,3} armados@60s {armados,3} titanes {titanes,2} en-vehiculo {subidos,2} gulag {maxGulag,2} cofres {p.Cofres.Count(c => c.Abierto),3}  ({reloj.Elapsed.TotalMilliseconds / paso:0.00} ms/paso)");
            }

        // campo de tiro: se mueve y dispara sin terminar
        var campo = new Partida(new Guardado(), Datos.Modos.Length - 1, 5);
        for (int i = 0; i < 600; i++) campo.Actualizar(1f / 60, new Mando { Fuego = true, FuegoNuevo = i % 20 == 0, Mover = new(0, i < 120 ? 1 : 0), Granada = i == 300, Titan = i == 310, Tactica = i == 320 });
        bool bien = campo.Yo.Vivo && campo.Fin == FinPartida.Jugando && campo.Yo.Dano > 0;
        if (!bien) fallos++;
        Console.WriteLine($"{(bien ? "OK   " : "FALLO")} Campo de tiro: daño {campo.Yo.Dano:0}, titan {(campo.Yo.Veh?.EsTitan ?? false)}");
        fallos += Azar(args);
        fallos += Reglas();
        return fallos;
    }

    /// Una persona que aporrea teclas, compra y suelta cosas: nada debe romperse.
    static int Azar(string[] args)
    {
        int partidas = args.Contains("--rapida") ? 6 : 24;
        for (int n = 0; n < partidas; n++)
        {
            var r = new Random(n);
            var p = new Partida(new Guardado { Jugadores = 40 + n % 4 * 20, Clase = n % 6, Dificultad = n % 3 }, n % Datos.Modos.Length, 900 + n);
            var m = new Mando();
            for (int i = 0; i < 60 * 420 && p.Fin == FinPartida.Jugando; i++)
            {
                if (i % 20 == 0)
                    m = new Mando
                    {
                        Mover = new(r.Next(-1, 2), r.Next(-1, 2)), Mirar = new((r.NextSingle() - 0.5f) * 0.15f, (r.NextSingle() - 0.5f) * 0.05f),
                        Fuego = r.Next(3) == 0, FuegoNuevo = r.Next(3) == 0, Apuntar = r.Next(4) == 0, Salto = r.Next(5) == 0, SaltoNuevo = r.Next(5) == 0,
                        Agacharse = r.Next(8) == 0, AgacharseNuevo = r.Next(8) == 0, Correr = r.Next(2) == 0, Recargar = r.Next(9) == 0,
                        Usar = r.Next(3) == 0, UsarMantenido = r.Next(2) == 0, Cambiar = r.Next(9) == 0, Curar = r.Next(9) == 0, SiguienteCura = r.Next(12) == 0,
                        Granada = r.Next(14) == 0, SiguienteGranada = r.Next(12) == 0, Tactica = r.Next(12) == 0, Titan = r.Next(8) == 0,
                        Marcar = r.Next(12) == 0, Golpe = r.Next(14) == 0, Soltar = r.Next(40) == 0,
                    };
                else { m.SaltoNuevo = m.Usar = m.FuegoNuevo = m.Cambiar = false; }
                if (i % 90 == 0) { p.Yo.Dinero += 800; p.Comprar(p.Yo, r.Next(Partida.Articulos.Length)); }
                p.Actualizar(1f / 60, m);
                var q = p.Yo.Pos;
                if (float.IsNaN(q.X + q.Y + q.Z) || MathF.Abs(q.X) > 700 || MathF.Abs(q.Z) > 700) { Console.WriteLine($"FALLO posicion imposible en la partida {n}: {q}"); return 1; }
            }
        }
        Console.WriteLine($"OK    {partidas} partidas con entrada aleatoria sin errores");
        return 0;
    }

    static int Reglas()
    {
        int fallos = 0;
        void Comprobar(string nombre, bool ok) { if (!ok) fallos++; Console.WriteLine($"{(ok ? "OK   " : "FALLO")} {nombre}"); }
        void Pasar(Partida p, float s, Mando m = default) { for (int i = 0; i < s * 60; i++) p.Actualizar(1f / 60, m); }
        Partida Nueva(int modo)
        {
            var p = new Partida(new Guardado { Jugadores = 60 }, modo, 77);
            // aterriza a la persona y aparta a todos los enemigos para probar sin ruido
            foreach (var a in p.Actores) { a.Estado = Estado.Activo; a.Pos = new(-300 + a.Id % 30 * 3, 0, 300 - a.Id / 30 * 3); if (a.Equipo != 0) a.Neutral = false; }
            p.AvionT = 2;
            foreach (var a in p.Actores.Where(a => a.Equipo != 0)) a.IA = null;
            p.Vehiculos.Clear();
            var t = p.Mapa.Tiendas[0];
            foreach (var a in p.Actores.Where(a => a.Equipo == 0)) a.Pos = t + new Vector3(12 + a.Id * 2, 0, 0);
            return p;
        }

        var d = Nueva(1);
        var yo = d.Yo; var amigo = d.Actores[1];
        d.Danar(yo, 500, d.Actores[5], "prueba");
        Comprobar("En equipo, caer deja derribado", yo.Estado == Estado.Derribado);
        Pasar(d, 14);
        Comprobar("Un compañero reanima al derribado", yo.Estado == Estado.Activo);

        d = Nueva(1); yo = d.Yo; amigo = d.Actores[1];
        yo.UsoGulag = true;
        d.Matar(yo, d.Actores[5], "prueba");
        amigo.Dinero = 0;
        Pasar(d, 45);
        Comprobar("Un compañero recupera el estandarte y te devuelve a la isla", yo.Vivo);

        d = Nueva(0); yo = d.Yo;
        d.Matar(yo, d.Actores[5], "prueba");
        Comprobar("En Solo la primera muerte lleva al Gulag", yo.EnGulag && yo.Vivo);
        d.Matar(d.Duelo[1], yo, "prueba");
        Comprobar("Ganar el Gulag devuelve a la isla", yo.Vivo && !yo.EnGulag);
        d.Matar(yo, d.Actores[5], "prueba"); Pasar(d, 1);
        Comprobar("La segunda muerte termina la partida", d.Fin == FinPartida.Derrota && d.Puesto > 1);

        d = Nueva(0); yo = d.Yo; yo.Pos = new(8, 0, 8);
        yo.Armas[0] = d.CrearArma(Rareza.Raro, "fusil"); yo.Armas[1] = null; yo.Ranura = 0;
        d.SoltarArma(yo); Pasar(d, 1);
        Comprobar("Un arma soltada no se recoge sola", yo.Armas[0] == null && yo.Armas[1] == null);
        yo.Dinero = 5000; d.Comprar(yo, 6);
        Comprobar("La caja de armamento entrega las dos armas", yo.Armas[0] != null && yo.Armas[1] != null && yo.Dinero == 0);
        yo.Vida = 40; yo.Curas[1] = 1; Pasar(d, 0.1f, new Mando { Curar = true }); Pasar(d, 6);
        Comprobar("El botiquín cura al cabo de su tiempo", yo.Vida == yo.VidaMax && yo.Curas[1] == 0);
        yo.Titan = 1; Pasar(d, 0.1f, new Mando { Titan = true }); Pasar(d, 4);
        Comprobar("El Titán aterriza y el piloto sube", yo.Veh is { EsTitan: true });
        if (yo.Veh != null) d.DanarVehiculo(yo.Veh, 9999, d.Actores[5]);
        Comprobar("Al destruirse el Titán, el piloto sale vivo", yo.Veh == null && yo.Vivo);

        d = Nueva(0); Pasar(d, 1);
        d.Actores.Skip(1).ToList().ForEach(a => { a.UsoGulag = true; d.Matar(a, d.Yo, "prueba"); });
        Pasar(d, 1);
        Comprobar("Quedar el último da la victoria", d.Fin == FinPartida.Victoria && d.Puesto == 1);
        return fallos;
    }
}
