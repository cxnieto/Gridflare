using UnityEngine;

public static class RaceSettings
{
    public const string RecordKey = "Gridflare.BestLap";
    const string LapsKey = "Gridflare.Laps", VolumeKey = "Gridflare.Volume";

    public static readonly int[] LapOptions = { 1, 3, 5 };

    public static int Laps
    {
        get => PlayerPrefs.GetInt(LapsKey, 3);
        set => PlayerPrefs.SetInt(LapsKey, value);
    }

    public static float Volume
    {
        get => PlayerPrefs.GetFloat(VolumeKey, 0.8f);
        set
        {
            PlayerPrefs.SetFloat(VolumeKey, Mathf.Clamp01(value));
            AudioListener.volume = Mathf.Clamp01(value);
        }
    }

    public static float BestLap => PlayerPrefs.GetFloat(RecordKey, float.MaxValue);

    public static string FormatTime(float t) => t >= 1e6f ? "--:--.---" : $"{(int)(t / 60f):00}:{t % 60f:00.000}";

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void ApplyVolume() => AudioListener.volume = Volume;
}
