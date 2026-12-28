using System.Numerics;
using Raylib_cs;

namespace Titanes;

public partial class Partida
{
    public void Subirse(Actor a, Vehiculo v)
    {
        if (!v.Vivo || a.Veh != null || v.Ocupantes.Count >= (v.EsTitan ? 1 : v.Def.Asientos)) return;
        v.Ocupantes.Add(a);
        a.Veh = v;
        a.CuraEnUso = -1; a.Recargando = 0; a.Deslizando = 0;
        a.Pos = v.Pos;
        Sonar("recoger", v.Pos, 0.8f, 30);
    }

    public void Bajarse(Actor a)
    {
        var v = a.Veh;
        if (v == null) return;
        v.Ocupantes.Remove(a);
        a.Veh = null;
        var lado = new Vector3(MathF.Cos(v.Yaw), 0, -MathF.Sin(v.Yaw));
        var p = v.Pos;
        foreach (var d in new[] { lado, -lado, new Vector3(MathF.Sin(v.Yaw), 0, MathF.Cos(v.Yaw)), -new Vector3(MathF.Sin(v.Yaw), 0, MathF.Cos(v.Yaw)) })
        {
            var q = v.Pos + d * (v.Radio + 1.2f);
            if (!Mapa.Choca(q, 0.45f, 1.9f, 1.1f)) { p = q; break; }
        }
        a.Pos = p;
        a.Vel = new(v.Vel.X * 0.4f, 0, v.Vel.Z * 0.4f);
        if (a.Pos.Y - Mapa.Piso(a.Pos, 0.45f) > 6) a.Estado = Estado.Caida;
    }

    public void LlamarTitan(Actor a)
    {
        if (a.TitanUsado && !Entrenamiento || a.Titan < 1 || a.Veh != null || a.EnGulag || Vehiculos.Any(v => v.EsTitan && v.Dueno == a && v.Vivo)) return;
        var f = new Vector3(MathF.Sin(a.Yaw), 0, MathF.Cos(a.Yaw));
        var p = a.Pos + f * 4;
        if (Mapa.Choca(new(p.X, 0, p.Z), 1.5f, 5, 0.2f)) p = a.Pos;
        var c = a.DefMecha;
        var def = new VehiculoDef(c.Nombre, Forma.Mecha, c.Vida, c.Vel, 1.5f, 4.6f, false, 1, c.Color, c.A);
        var t = new Vehiculo { Def = def, EsTitan = true, Dueno = a, Clase = a.Mecha, Pos = new(p.X, MathF.Max(p.Y, a.Pos.Y) + 55, p.Z), Yaw = a.Yaw, Vida = c.Vida, VidaMax = c.Vida };
        Vehiculos.Add(t);
        a.Titan = 0; a.TitanUsado = true;
        Sonar("turbo", a.Pos, 1, 120);
        if (a.Humano) { Progreso.Sumar(G, 7, 1); Avisar("TITÁN EN CAMINO", "Aterriza delante de ti", 3); }
    }

    void HabilidadMecha(Actor a, Vehiculo v)
    {
        v.Dash = 15;
        switch (Mechas.Lista[v.Clase].Hab)
        {
            case 1: v.Blindado = 5; break;
            case 2: v.Vida = MathF.Min(v.VidaMax, v.Vida + v.VidaMax * 0.25f); break;
            case 3: foreach (var o in Vehiculos) if (o != v && Vector3.Distance(o.Pos, v.Pos) < 25) o.Pem = 4; break;
            case 4: foreach (var o in Actores) if (o.Vivo && !SonAliados(o, a) && Vector3.Distance(o.Pos, v.Pos) < 80) o.Revelado = 5; break;
        }
        Sonar("escudo", v.Pos, 1);
    }

    public void DanarVehiculo(Vehiculo v, float d, Actor atacante)
    {
        if (!v.Vivo) return;
        if (atacante != null && (v.Conductor != null && SonAliados(v.Conductor, atacante))) return;
        if (v.EsTitan && v.Blindado > 0) d *= 0.5f;
        v.Vida -= d; v.Destello = 0.05f;
        foreach (var o in v.Ocupantes)
        {
            o.SinDano = 0;
            if (atacante == null) continue;
            o.UltimoAtacante = atacante; o.TiempoAtacante = 8; o.IA?.Alerta(atacante);
            if (o.Humano)
            {
                DanoRecibido = 0.6f; Temblor = MathF.Min(1, Temblor + d / 250);
                var dir = atacante.Pos - o.Pos;
                AnguloDano = MathF.IEEERemainder(MathF.Atan2(dir.X, dir.Z) - o.Yaw, MathF.Tau);
                Audio.Sfx("impacto", 0.6f);
            }
        }
        if (atacante != null)
        {
            atacante.Dano += MathF.Min(d, d + v.Vida);
            Evolucionar(atacante, d * 0.4f);
            if (atacante.Humano)
            {
                MarcaImpacto = 0.15f; Audio.Sfx("impacto", 0.4f);
                if (G.NumerosDano) Numeros.Add(new NumeroDano { Pos = v.Centro + new Vector3(R(-1, 1), 1, R(-1, 1)), Valor = (int)MathF.Ceiling(d) });
            }
        }
        if (v.Vida > 0) return;

        v.Vida = 0;
        Sonar("explosion", v.Pos, 1, 180);
        Chispas(v.Centro, new Color(255, 160, 40, 255), 40, 12, 0.7f);
        foreach (var o in v.Ocupantes.ToList())
        {
            Bajarse(o);
            if (v.EsTitan) { o.Vel = new(0, 18, 0); o.Estado = Estado.Caida; o.Pos.Y += 4; if (o.Humano) Avisar("TITÁN DESTRUIDO", "Eyección de emergencia", 3); }
            else Danar(o, 40, atacante, "Explosión del vehículo");
        }
        if (v.EsTitan && atacante != null) Noticia($"{atacante.Nombre} destruyó el Titán de {v.Dueno.Nombre}", ColorNoticia(atacante, v.Dueno));
        Vehiculos.Remove(v);
    }

    void ActualizarVehiculos(float dt)
    {
        foreach (var v in Vehiculos.ToList())
        {
            v.Cadencia -= dt; v.Cadencia2 -= dt; v.Destello = MathF.Max(0, v.Destello - dt); v.Pem -= dt; v.Dash -= dt; v.Pisoton -= dt; v.Blindado -= dt;
            float suelo = Mapa.Piso(v.Pos, v.Radio * 0.7f, 1.3f);
            if (v.EsTitan && v.Conductor == null && v.Pos.Y > suelo + 0.1f)
            {
                v.Pos.Y = MathF.Max(suelo, v.Pos.Y - 45 * dt);
                if (v.Pos.Y <= suelo + 0.1f)
                {
                    Sonar("explosion", v.Pos, 1, 160);
                    Chispas(v.Pos + new Vector3(0, 0.5f, 0), new Color(210, 190, 160, 255), 40, 14, 0.6f);
                    foreach (var o in Actores.ToList())
                        if (o.Vivo && o != v.Dueno && !SonAliados(o, v.Dueno) && o.Veh == null && Vector3.Distance(o.Pos, v.Pos) < 5) Danar(o, 80, v.Dueno, "Caída del Titán");
                    if (v.Dueno.EnPie && Vector3.Distance(v.Dueno.Pos, v.Pos) < 9) Subirse(v.Dueno, v);
                }
                continue;
            }
            if (v.Conductor != null) continue;
            v.Vel *= MathF.Max(0, 1 - dt * 2);
            MoverVehiculo(v, dt);
            if (!v.Def.Vuela) v.Pos.Y = MathF.Max(Mapa.Piso(v.Pos, v.Radio * 0.7f, 1.3f), v.Pos.Y - 20 * dt);
            else v.Pos.Y = MathF.Max(suelo, v.Pos.Y - 9 * dt);
        }
    }

    void MoverVehiculo(Vehiculo v, float dt)
    {
        var p = v.Pos; p.X += v.Vel.X * dt;
        if (!Mapa.Choca(p, v.Radio * 0.7f, v.Altura, 1.3f)) v.Pos.X = p.X; else v.Vel.X *= -0.25f;
        p = v.Pos; p.Z += v.Vel.Z * dt;
        if (!Mapa.Choca(p, v.Radio * 0.7f, v.Altura, 1.3f)) v.Pos.Z = p.Z; else v.Vel.Z *= -0.25f;
    }

    void Conducir(Actor a, Mando m, float dt)
    {
        var v = a.Veh;
        a.Pos = v.Pos;
        if (v.Conductor != a)
        {
            // pasajero: puede disparar su propia arma
            a.Anim = 0;
            ActualizarRecarga(a, dt);
            if (m.Recargar) Recargar(a);
            if (m.Fuego) { a.Pos = v.Pos + new Vector3(0, v.Altura * 0.6f, 0); Disparar(a, m.FuegoNuevo, m.Apuntar); a.Pos = v.Pos; }
            return;
        }
        float giro = v.Def.Forma == Forma.Tanque ? 1.6f : v.EsTitan ? 5 : 3.2f;
        v.Yaw += Math.Clamp(MathF.IEEERemainder(a.Yaw - v.Yaw, MathF.Tau), -giro * dt, giro * dt);
        var f = new Vector3(MathF.Sin(v.Yaw), 0, MathF.Cos(v.Yaw));
        var r = new Vector3(-f.Z, 0, f.X);
        float vel = v.Def.Velocidad * (v.Pem > 0 ? 0.25f : 1) * (m.Correr ? 1.3f : 1);
        bool lateral = v.EsTitan || v.Def.Forma is Forma.Moto or Forma.Caza;
        var dir = f * m.Mover.Y + r * m.Mover.X * (lateral ? 1 : 0);
        float k = MathF.Min(1, dt * (v.EsTitan ? 6 : 1.8f));
        var deseada = dir * vel;
        v.Vel.X += (deseada.X - v.Vel.X) * k; v.Vel.Z += (deseada.Z - v.Vel.Z) * k;

        if (v.EsTitan && m.Tactica && v.Dash <= 0 && v.Pem <= 0 && Mechas.Lista[v.Clase].Hab != 0) HabilidadMecha(a, v);
        else if (v.EsTitan && m.Tactica && v.Dash <= 0 && v.Pem <= 0)
        {
            v.Dash = 4;
            var d = dir.LengthSquared() > 0.1f ? Vector3.Normalize(dir) : f;
            v.Vel.X = d.X * 48; v.Vel.Z = d.Z * 48;
            Sonar("turbo", v.Pos, 1, 60);
        }
        MoverVehiculo(v, dt);

        float suelo = Mapa.Piso(v.Pos, v.Radio * 0.7f, 1.3f);
        if (v.Def.Vuela)
        {
            float sube = (m.Salto ? 14 : 0) - (m.Agacharse ? 14 : 0);
            v.Pos.Y = Math.Clamp(v.Pos.Y + sube * dt, suelo, 70);
        }
        else
        {
            if (m.SaltoNuevo && v.EsTitan && v.Pos.Y <= suelo + 0.1f && v.Pem <= 0) { v.Vel.Y = 16; Sonar("turbo", v.Pos, 0.7f, 50); }
            v.Vel.Y -= 30 * dt;
            v.Pos.Y += v.Vel.Y * dt;
            if (v.Pos.Y <= suelo) { v.Pos.Y = suelo; v.Vel.Y = 0; }
        }
        float rapidez = new Vector2(v.Vel.X, v.Vel.Z).Length();
        v.Anim += rapidez * dt * (v.EsTitan ? 0.55f : 0.5f);
        foreach (var o in v.Ocupantes) { o.Pos = v.Pos; if (o != a) o.SinDano += 0; }

        // atropellos
        if (rapidez > 11)
            foreach (var o in Actores.ToList())
                if (o.Vivo && !SonAliados(o, a) && o.Veh == null && MathF.Abs(o.Pos.Y - v.Pos.Y) < 2.5f
                    && Vector2.DistanceSquared(new(o.Pos.X, o.Pos.Z), new(v.Pos.X, v.Pos.Z)) < (v.Radio + 0.5f) * (v.Radio + 0.5f) && o.Golpe <= 0)
                {
                    o.Golpe = 0.8f;
                    o.Vel = v.Vel * 0.7f + new Vector3(0, 9, 0); o.EnSuelo = false;
                    Danar(o, rapidez * 2.4f, a, "Atropello");
                }

        if (v.EsTitan && m.Golpe && v.Pisoton <= 0)
        {
            v.Pisoton = 6;
            Sonar("explosion", v.Pos, 0.8f, 80);
            Chispas(v.Pos + new Vector3(0, 0.3f, 0), new Color(230, 200, 150, 255), 30, 14, 0.5f);
            foreach (var o in Actores.ToList())
                if (o.Vivo && !SonAliados(o, a) && o.Veh == null && Vector3.Distance(o.Pos, v.Pos) < 8) Danar(o, 65, a, "Pisotón del Titán");
            foreach (var o in Vehiculos.ToList())
                if (o != v && Vector3.Distance(o.Pos, v.Pos) < 9) DanarVehiculo(o, 140, a);
            if (Jefe is { Vivo: true } && Vector3.Distance(Jefe.Pos, v.Pos) < 11) DanarJefe(150, a);
        }

        if (v.Pem > 0) return;
        if (m.Fuego && v.Def.ArmaA != null) DispararMontada(a, v, v.Def.ArmaA, ref v.Cadencia, -1);
        if (m.Apuntar && v.EsTitan) DispararMontada(a, v, a.DefMecha.B, ref v.Cadencia2, 1);
    }

    void DispararMontada(Actor a, Vehiculo v, string id, ref float cadencia, int lado)
    {
        if (cadencia > 0) return;
        var w = Datos.Armas[id];
        cadencia = 1 / w.Cadencia;
        var f = new Vector3(MathF.Sin(v.Yaw), 0, MathF.Cos(v.Yaw));
        var r = new Vector3(-f.Z, 0, f.X);
        var boca = v.Pos + new Vector3(0, v.Altura * 0.62f, 0) + r * lado * v.Radio * 0.9f + f * (v.Radio + 0.3f);
        // apunta a donde mira la camara del conductor
        var ojo = v.Pos + new Vector3(0, v.Altura + 0.6f, 0);
        float dist = Mapa.Rayo(ojo, a.Frente, 200);
        var meta = ojo + a.Frente * dist;
        var dir = Vector3.Normalize(meta - boca);
        for (int i = 0; i < w.Perdigones; i++)
        {
            var d = Vector3.Normalize(dir + new Vector3(R(-w.Dispersion, w.Dispersion), R(-w.Dispersion, w.Dispersion), R(-w.Dispersion, w.Dispersion)));
            float grav = w.Tipo == TipoDisparo.Granada ? 18 : 0;
            Proyectiles.Add(new Proyectil
            {
                Pos = boca, Vel = d * w.Velocidad + (grav > 0 ? new Vector3(0, 5, 0) : Vector3.Zero), Dano = w.Dano, Explosion = w.Explosion, Gravedad = grav,
                Dueno = a, DeVehiculo = v, Arma = v.EsTitan ? $"Titán {v.Def.Nombre}" : v.Def.Nombre, Color = w.Color, Tipo = w.Tipo,
                Vida = w.Tipo == TipoDisparo.Llama ? 0.45f : 3,
            });
        }
        a.Disparo = 1.5f;
        Sonar(w.Sonido, v.Pos, a.Humano ? 0.6f : 0.5f, 140);
    }
}
