using UnityEngine;

public class Sound : MonoBehaviour
{
    static Sound instance;
    AudioSource sfx, music;
    AudioClip click, hover, beep, go, gate, tagClip, coin, star, boost, whoosh;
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
        music = gameObject.AddComponent<AudioSource>();
        music.loop = true;
        music.ignoreListenerPause = true;
        sfx.ignoreListenerPause = true;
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

    public static void Music(string name)
    {
        var s = I;
        s.music.volume = Options.Music;
        if (s.playing == name) return;
        s.playing = name;
        s.music.clip = Resources.Load<AudioClip>("Music/" + name);
        if (s.music.clip) s.music.Play();
    }

    public static void MusicVolume(float v) => I.music.volume = v;
}
