using System;
using System.IO;
using UnityEngine;

public static class Session
{
    public static Mode mode = Mode.QuickRace;
    public static int track, laps = 3, cup, cupRace;
    public static bool mirror;
    public static Difficulty difficulty = Difficulty.Normal;
    public static readonly int[] cupPoints = new int[6];
    public static DailyRun daily;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Culture()
    {
        var c = System.Globalization.CultureInfo.InvariantCulture;
        System.Globalization.CultureInfo.CurrentCulture = c;
        System.Globalization.CultureInfo.DefaultThreadCurrentCulture = c;
    }

    public static int Car => mode == Mode.Daily ? daily.car : Save.Data.car;
    public static int Livery => Save.Data.livery[Car];
    public static string TrackKey => Catalog.TrackKey(track, mirror);
    public static bool Solo => mode == Mode.TimeTrial || mode == Mode.FluxAttack;

    public static void StartCup(int index)
    {
        mode = Mode.GrandPrix;
        cup = index;
        cupRace = 0;
        Array.Clear(cupPoints, 0, cupPoints.Length);
        var spec = Catalog.Cups[index];
        mirror = spec.mirror;
        difficulty = spec.difficulty;
        laps = 3;
        track = spec.tracks[0];
    }

    public static bool NextCupRace()
    {
        cupRace++;
        if (cupRace >= Catalog.Cups[cup].tracks.Length) return false;
        track = Catalog.Cups[cup].tracks[cupRace];
        return true;
    }

    public static void StartDaily()
    {
        mode = Mode.Daily;
        daily = Daily.For(DateTime.Now);
        track = daily.track;
        mirror = daily.mirror;
        laps = daily.laps;
        difficulty = Difficulty.Hard;
    }

    public static string SceneFor(int trackIndex) => "Track" + trackIndex;
}

public static class Save
{
    const string Key = "Gridflare.v3.Profile";
    static Profile data;

    public static Profile Data => data ??= Load();

    static Profile Load()
    {
        // a profile that cannot be read starts again instead of stopping the game at the door
        var fresh = Profile.New();
        try
        {
            var p = JsonUtility.FromJson<Profile>(PlayerPrefs.GetString(Key, ""));
            if (p != null && p.cars?.Length == fresh.cars.Length && p.liveries?.Length == fresh.liveries.Length && p.livery?.Length == fresh.livery.Length && p.tracks?.Length == fresh.tracks.Length && p.mirrors?.Length == fresh.mirrors.Length && p.cupBest?.Length == fresh.cupBest.Length) return p;
        }
        catch (ArgumentException e) { Debug.LogWarning("Could not read the profile: " + e.Message); }
        return fresh;
    }

    public static void Write()
    {
        PlayerPrefs.SetString(Key, JsonUtility.ToJson(Data));
        PlayerPrefs.Save();
    }

    public static void Reset()
    {
        PlayerPrefs.DeleteKey(Key);
        data = null;
        foreach (string f in Directory.Exists(Application.persistentDataPath) ? Directory.GetFiles(Application.persistentDataPath, "ghost_*.json") : Array.Empty<string>())
            File.Delete(f);
    }

    [Serializable]
    class GhostFile { public float[] frames; }

    static string GhostPath(string key) => Path.Combine(Application.persistentDataPath, $"ghost_{key}.json");

    public static Ghost LoadGhost(string key)
    {
        string path = GhostPath(key);
        try { return File.Exists(path) ? Ghost.From(JsonUtility.FromJson<GhostFile>(File.ReadAllText(path))?.frames) : null; }
        catch (Exception e) when (e is IOException or ArgumentException or UnauthorizedAccessException)
        {
            Debug.LogWarning("Could not read the ghost: " + e.Message);
            return null;
        }
    }

    public static void SaveGhost(string key, Ghost ghost)
    {
        try { File.WriteAllText(GhostPath(key), JsonUtility.ToJson(new GhostFile { frames = ghost.ToArray() })); }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { Debug.LogWarning("Could not save the ghost: " + e.Message); }
    }
}

public static class Options
{
    public static float Music { get => PlayerPrefs.GetFloat("Gridflare.Music", 0.6f); set => PlayerPrefs.SetFloat("Gridflare.Music", value); }
    public static float Sfx { get => PlayerPrefs.GetFloat("Gridflare.Sfx", 0.8f); set { PlayerPrefs.SetFloat("Gridflare.Sfx", value); AudioListener.volume = value; } }
    public static float Fov { get => PlayerPrefs.GetFloat("Gridflare.Fov", 60f); set => PlayerPrefs.SetFloat("Gridflare.Fov", value); }
    public static bool Mph { get => PlayerPrefs.GetInt("Gridflare.Mph", 0) == 1; set => PlayerPrefs.SetInt("Gridflare.Mph", value ? 1 : 0); }
    public static bool Rumble { get => PlayerPrefs.GetInt("Gridflare.Rumble", 1) == 1; set => PlayerPrefs.SetInt("Gridflare.Rumble", value ? 1 : 0); }
    public static bool Shake { get => PlayerPrefs.GetInt("Gridflare.Shake", 1) == 1; set => PlayerPrefs.SetInt("Gridflare.Shake", value ? 1 : 0); }
    /// Follows the screen, or runs at 144 at most.
    public static bool Sync { get => PlayerPrefs.GetInt("Gridflare.Sync", 1) == 1; set { PlayerPrefs.SetInt("Gridflare.Sync", value ? 1 : 0); Pace(); } }
    static void Pace() { QualitySettings.vSyncCount = Sync ? 1 : 0; Application.targetFrameRate = 144; }
    public static int Quality
    {
        get => PlayerPrefs.GetInt("Gridflare.Quality", QualitySettings.names.Length - 1);
        set { PlayerPrefs.SetInt("Gridflare.Quality", value); QualitySettings.SetQualityLevel(value, true); Pace(); }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Apply()
    {
        AudioListener.volume = Sfx;
        QualitySettings.SetQualityLevel(Mathf.Clamp(Quality, 0, QualitySettings.names.Length - 1), true);
        Pace();
    }
}
