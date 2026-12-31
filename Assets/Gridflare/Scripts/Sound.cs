using UnityEngine;

public class Sound : MonoBehaviour
{
    static Sound instance;
    AudioSource sfx, crash, tyres, wind, music, last;
    AudioClip click, hover, beep, go, gate, tagClip, coin, star, boost, whoosh, bang, shift;
    string playing;

    static Sound I
    {
        get
        {
            if (instance) return instance;
            instance = new GameObject("Sound").AddComponent<Sound>();
            DontDestroyOnLoad(instance.gameObject);
            instance.Init();
            return instance;
        }
    }

    void Init()
    {
        sfx = gameObject.AddComponent<AudioSource>();
        crash = gameObject.AddComponent<AudioSource>();
        music = gameObject.AddComponent<AudioSource>();
        last = gameObject.AddComponent<AudioSource>();
        music.loop = last.loop = true;
        music.ignoreListenerPause = last.ignoreListenerPause = true;
        sfx.ignoreListenerPause = true;
        tyres = Loop(Hiss(1.5f, 0.55f, 1150f));
        wind = Loop(Hiss(2f, 0.06f, 0f));
        bang = Bang();
        shift = Tone("shift", 0.07f, 210f, 90f, 0.5f, 1);
        click = Tone("click", 0.05f, 900f, 600f, 0.5f, 1);
        hover = Tone("hover", 0.03f, 1400f, 1400f, 0.2f, 0);
        beep = Tone("beep", 0.18f, 660f, 660f, 0.5f, 0);
        go = Tone("go", 0.45f, 1320f, 1320f, 0.5f, 0);
        gate = Tone("gate", 0.35f, 500f, 1500f, 0.45f, 0);
        tagClip = Arp("tag", new[] { 784f, 988f, 1175f, 1568f }, 0.07f);
        coin = Arp("coin", new[] { 988f, 1319f }, 0.08f);
        star = Arp("star", new[] { 523f, 659f, 784f, 1047f, 1319f }, 0.09f);
        boost = Noise("boost", 0.5f, 0.6f);
        whoosh = Noise("whoosh", 0.25f, 0.4f);
    }

    AudioSource Loop(AudioClip clip)
    {
        var s = gameObject.AddComponent<AudioSource>();
        (s.clip, s.loop, s.volume) = (clip, true, 0f);
        s.Play();
        return s;
    }

    /// Air or rubber: noise with more or less treble, and the cry of the tyre over it. The end runs into the start.
    static AudioClip Hiss(float len, float bright, float cry)
    {
        int rate = 44100, n = (int)(rate * len), blend = rate / 5;
        var d = new float[n + blend];
        var rng = new System.Random(7);
        float low = 0f, phase = 0f;
        for (int i = 0; i < d.Length; i++)
        {
            float t = i / (float)rate;
            low += ((float)rng.NextDouble() * 2f - 1f - low) * bright;
            phase += cry * (1f + 0.05f * Mathf.Sin(t * 41f) + 0.03f * Mathf.Sin(t * 97f)) / rate;
            d[i] = cry > 0f ? low * 0.22f + (Mathf.Sin(phase * 6.2831853f) + 0.5f * Mathf.Sin(phase * 12.9f)) * 0.16f : low * 1.6f;
        }
        for (int i = 0; i < blend; i++) d[i] = Mathf.Lerp(d[n + i], d[i], i / (float)blend);
        var c = AudioClip.Create("hiss", n, 1, rate, false);
        System.Array.Resize(ref d, n);
        c.SetData(d, 0);
        return c;
    }

    static AudioClip Bang()
    {
        int rate = 44100, n = rate / 2;
        var d = new float[n];
        var rng = new System.Random(11);
        float low = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)rate;
            low += ((float)rng.NextDouble() * 2f - 1f - low) * 0.35f;
            d[i] = (low * 1.3f * Mathf.Exp(-t * 14f) + Mathf.Sin(t * 6.2831853f * (95f - 60f * t)) * 0.7f * Mathf.Exp(-t * 11f) + Mathf.Sin(t * 6.2831853f * 1730f) * 0.12f * Mathf.Exp(-t * 26f)) * 0.8f;
        }
        var c = AudioClip.Create("bang", n, 1, rate, false);
        c.SetData(d, 0);
        return c;
    }

    static AudioClip Tone(string name, float len, float f0, float f1, float vol, int wave)
    {
        int rate = 44100, n = (int)(rate * len);
        var d = new float[n];
        double ph = 0;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)n;
            ph += Mathf.Lerp(f0, f1, t) / rate;
            float s = wave == 1 ? (ph % 1 < 0.5 ? 1f : -1f) : Mathf.Sin((float)(ph * 6.2831853));
            d[i] = s * vol * (1f - t) * Mathf.Min(1f, i / 200f);
        }
        var c = AudioClip.Create(name, n, 1, rate, false);
        c.SetData(d, 0);
        return c;
    }

    static AudioClip Arp(string name, float[] notes, float step)
    {
        int rate = 44100, per = (int)(rate * step), n = per * notes.Length + rate / 5;
        var d = new float[n];
        for (int k = 0; k < notes.Length; k++)
            for (int i = 0; i < per * 3 && k * per + i < n; i++)
            {
                float t = i / (float)rate;
                float sq = Mathf.Sin(t * notes[k] * 6.2831853f) + 0.3f * Mathf.Sin(t * notes[k] * 2f * 6.2831853f);
                d[k * per + i] += sq * 0.25f * Mathf.Exp(-t * 9f);
            }
        var c = AudioClip.Create(name, n, 1, rate, false);
        c.SetData(d, 0);
        return c;
    }

    static AudioClip Noise(string name, float len, float vol)
    {
        int rate = 44100, n = (int)(rate * len);
        var d = new float[n];
        var rng = new System.Random(len.GetHashCode());
        float lp = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)n;
            lp += ((float)rng.NextDouble() * 2f - 1f - lp) * Mathf.Lerp(0.05f, 0.4f, t);
            d[i] = lp * vol * Mathf.Sin(t * Mathf.PI);
        }
        var c = AudioClip.Create(name, n, 1, rate, false);
        c.SetData(d, 0);
        return c;
    }

    static void Play(AudioClip clip, float vol = 1f) => I.sfx.PlayOneShot(clip, vol);
    public static void Click() => Play(I.click);
    public static void Hover() => Play(I.hover, 0.6f);
    public static void Beep() => Play(I.beep);
    public static void Go() => Play(I.go);
    public static void Gate() => Play(I.gate, 0.8f);
    public static void Tag() => Play(I.tagClip);
    public static void Coin() => Play(I.coin);
    public static void Star() => Play(I.star);
    public static void Boost() => Play(I.boost, 0.7f);
    public static void Whoosh() => Play(I.whoosh, 0.6f);

    public static void Shift() => Play(I.shift, 0.35f);

    public static void Crash(float power)
    {
        I.crash.pitch = Random.Range(0.85f, 1.1f);
        I.crash.PlayOneShot(I.bang, Mathf.Clamp01(power));
    }

    /// How much the tyres cry and the air blows, from zero to one.
    public static void Road(float slide, float speed)
    {
        float d = Time.deltaTime * 6f;
        I.tyres.volume = Mathf.MoveTowards(I.tyres.volume, slide * 0.3f, d);
        I.tyres.pitch = 0.85f + 0.3f * speed;
        I.wind.volume = Mathf.MoveTowards(I.wind.volume, speed * speed * 0.35f, d);
        I.wind.pitch = 0.8f + speed * 0.6f;
    }

    public static void Hush() { if (instance) instance.tyres.volume = instance.wind.volume = 0f; }

    public static void Music(string name)
    {
        var s = I;
        if (s.playing == name) return;
        s.playing = name;
        (s.last, s.music) = (s.music, s.last);
        s.music.clip = Resources.Load<AudioClip>("Music/" + name);
        s.music.volume = 0f;
        if (s.music.clip) s.music.Play();
    }

    /// One song goes out while the other comes in, and it stays low in a pause.
    void Update()
    {
        float d = Time.unscaledDeltaTime * 0.8f;
        music.volume = Mathf.MoveTowards(music.volume, Options.Music * (AudioListener.pause ? 0.4f : 1f), d);
        if (!last.isPlaying) return;
        last.volume = Mathf.MoveTowards(last.volume, 0f, d);
        if (last.volume <= 0f) last.Stop();
    }
}
