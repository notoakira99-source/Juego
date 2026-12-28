using Raylib_cs;

namespace Titanes;

/// Todo el sonido y la musica chiptune se sintetizan al arrancar.
public static class Audio
{
    const int HZ = 22050;
    static readonly Dictionary<string, Sound[]> sonidos = new();
    static readonly Dictionary<string, int> turno = new();
    static readonly Dictionary<string, Sound> musicas = new();
    static string pista = "";
    static bool activo;
    public static float VolumenSfx = 0.7f, VolumenMusica = 0.45f;

    static Sound Crear(float[] m)
    {
        using var ms = new MemoryStream();
        using var w = new BinaryWriter(ms);
        w.Write("RIFF"u8); w.Write(36 + m.Length * 2); w.Write("WAVEfmt "u8);
        w.Write(16); w.Write((short)1); w.Write((short)1); w.Write(HZ); w.Write(HZ * 2); w.Write((short)2); w.Write((short)16);
        w.Write("data"u8); w.Write(m.Length * 2);
        foreach (var s in m) w.Write((short)(Math.Clamp(s, -1f, 1f) * 30000));
        w.Flush();
        var onda = Raylib.LoadWaveFromMemory(".wav", ms.ToArray());
        var snd = Raylib.LoadSoundFromWave(onda);
        Raylib.UnloadWave(onda);
        return snd;
    }

    // forma: 0 cuadrada, 1 triangulo, 2 sierra, 3 ruido
    static float[] Tono(float dur, float f0, float f1, int forma, float vol, float caida = 2f)
    {
        var r = new Random((int)(f0 * 7 + dur * 1000));
        var m = new float[(int)(dur * HZ)];
        float fase = 0, ruido = 0, cont = 0;
        for (int i = 0; i < m.Length; i++)
        {
            float t = i / (float)m.Length;
            float f = f0 + (f1 - f0) * t;
            fase = (fase + f / HZ) % 1f;
            cont += f / HZ;
            if (cont >= 0.25f) { cont = 0; ruido = (float)r.NextDouble() * 2 - 1; }
            float v = forma switch { 0 => fase < 0.5f ? 1 : -1, 1 => MathF.Abs(fase * 4 - 2) - 1, 2 => fase * 2 - 1, _ => ruido };
            m[i] = v * vol * MathF.Pow(1 - t, caida);
        }
        return m;
    }

    static float[] Mezcla(float[] a, float[] b)
    {
        var m = new float[Math.Max(a.Length, b.Length)];
        for (int i = 0; i < m.Length; i++) m[i] = (i < a.Length ? a[i] : 0) + (i < b.Length ? b[i] : 0);
        return m;
    }

    static void Registrar(string nombre, float[] muestras)
    {
        var baseS = Crear(muestras);
        sonidos[nombre] = new[] { baseS, Raylib.LoadSoundAlias(baseS), Raylib.LoadSoundAlias(baseS), Raylib.LoadSoundAlias(baseS) };
    }

    public static void Cargar()
    {
        Raylib.InitAudioDevice();
        activo = Raylib.IsAudioDeviceReady();
        if (!activo) return;
        Registrar("metralla", Mezcla(Tono(0.09f, 2400, 500, 3, 0.45f), Tono(0.07f, 220, 80, 0, 0.3f)));
        Registrar("canon", Mezcla(Tono(0.3f, 900, 150, 3, 0.7f), Tono(0.25f, 140, 40, 0, 0.5f)));
        Registrar("plasma", Tono(0.22f, 900, 180, 2, 0.45f));
        Registrar("misil", Mezcla(Tono(0.45f, 600, 2500, 3, 0.35f, 1), Tono(0.3f, 120, 300, 2, 0.2f)));
        Registrar("riel", Mezcla(Tono(0.5f, 1800, 90, 0, 0.35f), Tono(0.3f, 4000, 300, 3, 0.4f)));
        Registrar("laser", Tono(0.12f, 1400, 1300, 0, 0.18f, 0.5f));
        Registrar("llama", Tono(0.14f, 700, 500, 3, 0.25f, 0.6f));
        Registrar("lanzar", Tono(0.2f, 300, 90, 1, 0.8f));
        Registrar("explosion", Mezcla(Tono(0.8f, 700, 60, 3, 0.8f), Tono(0.5f, 90, 25, 1, 0.7f)));
        Registrar("impacto", Tono(0.06f, 1800, 900, 3, 0.35f));
        Registrar("dano", Tono(0.18f, 180, 60, 0, 0.45f));
        Registrar("paso", Mezcla(Tono(0.14f, 160, 50, 3, 0.35f), Tono(0.12f, 70, 35, 1, 0.5f)));
        Registrar("turbo", Tono(0.35f, 500, 1500, 3, 0.35f, 1.5f));
        Registrar("recoger", Mezcla(Tono(0.12f, 660, 660, 0, 0.25f), Tono(0.3f, 880, 1320, 0, 0.2f)));
        Registrar("escudo", Tono(0.4f, 200, 900, 1, 0.6f, 1));
        Registrar("menu", Tono(0.06f, 700, 900, 0, 0.25f));
        Registrar("alarma", Tono(0.6f, 620, 420, 0, 0.3f, 0.3f));
        Registrar("radio", Tono(0.09f, 1000, 1400, 1, 0.4f));
        Registrar("subir", Tono(0.5f, 120, 700, 0, 0.3f, 0.6f));

        Registrar("pistola", Mezcla(Tono(0.1f, 1900, 400, 3, 0.45f), Tono(0.08f, 300, 90, 0, 0.3f)));
        Registrar("sniper", Mezcla(Tono(0.6f, 1500, 70, 3, 0.75f), Tono(0.45f, 120, 30, 1, 0.6f)));
        Registrar("escopetazo", Mezcla(Tono(0.28f, 700, 110, 3, 0.8f), Tono(0.2f, 130, 45, 0, 0.45f)));
        Registrar("escudo_roto", Mezcla(Tono(0.25f, 2600, 500, 0, 0.3f), Tono(0.2f, 4000, 900, 3, 0.3f)));
        Registrar("baja", Mezcla(Tono(0.14f, 520, 520, 0, 0.3f), Tono(0.34f, 780, 1040, 1, 0.5f)));
        Registrar("marca", Tono(0.14f, 1200, 1500, 1, 0.5f));
        Registrar("cofre", Mezcla(Tono(0.45f, 300, 900, 1, 0.5f, 1), Tono(0.2f, 1800, 2400, 0, 0.12f)));
        Registrar("viento", Tono(1.2f, 260, 200, 3, 0.2f, 0.2f));
        Registrar("vacio", Tono(0.04f, 300, 200, 0, 0.2f));
        Registrar("victoria", Mezcla(Tono(0.9f, 440, 880, 0, 0.22f, 0.5f), Tono(1.1f, 660, 1320, 1, 0.45f, 0.5f)));
        musicas["explorar"] = Crear(Cancion(104, new[] { 45, 48, 43, 41, 45, 50, 43, 40 }, 11, false));
        musicas["menu"] = Crear(Cancion(92, new[] { 45, 41, 48, 43 }, 7, false));
        musicas["combate"] = Crear(Cancion(138, new[] { 40, 40, 43, 38, 40, 40, 36, 38 }, 21, true));
        musicas["jefe"] = Crear(Cancion(160, new[] { 38, 39, 38, 36, 38, 39, 41, 39 }, 5, true));
    }

    static float Nota(int midi) => 440f * MathF.Pow(2, (midi - 69) / 12f);

    static float[] Cancion(int bpm, int[] acordes, int semilla, bool bateria)
    {
        var r = new Random(semilla);
        int paso = (int)(HZ * 60f / bpm / 4);
        var m = new float[paso * 16 * acordes.Length * 2];
        int[] escala = { 0, 3, 5, 7, 10, 12, 15 };
        var motivo = new int[16];
        for (int i = 0; i < 16; i++) motivo[i] = r.Next(3) == 0 ? -1 : escala[r.Next(escala.Length)];
        void Poner(int ini, float[] s) { for (int i = 0; i < s.Length && ini + i < m.Length; i++) m[ini + i] += s[i]; }
        for (int vuelta = 0; vuelta < 2; vuelta++)
            for (int c = 0; c < acordes.Length; c++)
                for (int p = 0; p < 16; p++)
                {
                    int pos = ((vuelta * acordes.Length + c) * 16 + p) * paso;
                    float d = paso / (float)HZ;
                    int raiz = acordes[c];
                    if (p % 2 == 0) { float f = Nota(raiz + (p % 8 == 6 ? 12 : 0)); Poner(pos, Tono(d * 1.8f, f, f, 1, 0.45f, 0.6f)); }
                    int[] arp = { 0, 7, 12, 15 };
                    float fa = Nota(raiz + 24 + arp[p % 4]);
                    Poner(pos, Tono(d, fa, fa, 0, 0.07f, 1));
                    if (vuelta == 1 && motivo[p] >= 0)
                    {
                        float fm = Nota(raiz + 24 + motivo[p]);
                        Poner(pos, Tono(d * 2, fm, fm, 0, 0.13f, 0.8f));
                    }
                    if (bateria)
                    {
                        if (p % 4 == 0) Poner(pos, Tono(0.12f, 140, 40, 1, 0.7f));
                        if (p % 8 == 4) Poner(pos, Tono(0.13f, 1600, 800, 3, 0.3f));
                        if (p % 2 == 1) Poner(pos, Tono(0.03f, 5000, 5000, 3, 0.12f));
                    }
                }
        return m;
    }

    public static void Sfx(string nombre, float vol = 1f)
    {
        if (!activo || vol < 0.03f || !sonidos.TryGetValue(nombre, out var v)) return;
        turno.TryGetValue(nombre, out int i);
        turno[nombre] = (i + 1) % v.Length;
        Raylib.SetSoundVolume(v[i], Math.Min(1, vol) * VolumenSfx);
        Raylib.PlaySound(v[i]);
    }

    public static void Musica(string nombre)
    {
        if (!activo) return;
        if (nombre == "") { if (pista != "") Raylib.StopSound(musicas[pista]); pista = ""; return; }
        if (pista != nombre)
        {
            if (pista != "") Raylib.StopSound(musicas[pista]);
            pista = nombre;
        }
        var s = musicas[pista];
        Raylib.SetSoundVolume(s, VolumenMusica);
        if (!Raylib.IsSoundPlaying(s)) Raylib.PlaySound(s);
    }
}
