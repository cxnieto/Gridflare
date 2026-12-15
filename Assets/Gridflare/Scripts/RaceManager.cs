using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class RaceManager : MonoBehaviour
{
    public enum State { Countdown, Racing, Finished }

    public class Racer
    {
        public CarController car;
        public string name;
        public float total, lastD, lapStart, finishTime, wrongWay;
        public float lastLap = float.MaxValue, bestLap = float.MaxValue;
        public int hint = -1, lap, position;
        public bool finished;
    }

    public static RaceManager Instance { get; private set; }

    public TrackSpline track;
    public CarController player;
    public CarController[] cars;
    public string[] names;
    public int laps = 3;
    public float countdown = 3f;

    public readonly List<Racer> racers = new();
    public State CurrentState { get; private set; }
    public float RaceTime { get; private set; }
    public float CountdownLeft { get; private set; }
    public bool Paused { get; private set; }
    public Racer PlayerRacer { get; private set; }

    int finishedCount;

    void Awake()
    {
        Instance = this;
        laps = RaceSettings.Laps;
        Time.fixedDeltaTime = 0.01f;
        Time.timeScale = 1f;
        AudioListener.pause = false;
    }

    void Start()
    {
        for (int i = 0; i < cars.Length; i++)
        {
            var r = new Racer { car = cars[i], name = i < names.Length ? names[i] : cars[i].name, position = i + 1 };
            r.lastD = track.Project(cars[i].transform.position, ref r.hint);
            r.total = r.lastD > track.Length * 0.5f ? r.lastD - track.Length : r.lastD;
            r.car.InputLocked = true;
            racers.Add(r);
            if (cars[i] == player) PlayerRacer = r;
        }
        CountdownLeft = countdown;
        CurrentState = State.Countdown;
    }

    void Update()
    {
        HandleInput();
        if (Paused) return;

        if (CurrentState == State.Countdown)
        {
            CountdownLeft -= Time.deltaTime;
            if (CountdownLeft <= 0f)
            {
                CurrentState = State.Racing;
                foreach (var r in racers) r.car.InputLocked = false;
                player.Notify("GO!");
            }
        }
        else RaceTime += Time.deltaTime;

        float length = track.Length;
        foreach (var r in racers)
        {
            float d = track.Project(r.car.transform.position, ref r.hint);
            float delta = d - r.lastD;
            if (delta < -length * 0.5f) delta += length;
            else if (delta > length * 0.5f) delta -= length;
            r.total += delta;
            r.lastD = d;

            bool backwards = r.car.SpeedKmh > 10f && Vector3.Dot(r.car.transform.forward, track.TangentAt(d)) < -0.2f;
            r.wrongWay = backwards ? r.wrongWay + Time.deltaTime : 0f;

            if (CurrentState == State.Countdown || r.finished) continue;
            int done = Mathf.FloorToInt(r.total / length);
            if (done <= r.lap) continue;

            r.lap = done;
            r.lastLap = RaceTime - r.lapStart;
            r.lapStart = RaceTime;
            bool personalBest = r.lastLap < r.bestLap;
            if (personalBest) r.bestLap = r.lastLap;

            if (r.lap >= laps)
            {
                r.finished = true;
                r.finishTime = RaceTime;
                finishedCount++;
                if (r == PlayerRacer) FinishPlayer();
            }
            else if (r == PlayerRacer)
                player.Notify(r.lap == laps - 1 ? "FINAL LAP" : personalBest && r.lap > 1 ? "BEST LAP" : $"LAP {r.lap + 1}");
        }

        racers.Sort((a, b) =>
            a.finished && b.finished ? a.finishTime.CompareTo(b.finishTime)
            : a.finished ? -1 : b.finished ? 1 : b.total.CompareTo(a.total));
        for (int i = 0; i < racers.Count; i++) racers[i].position = i + 1;
    }

    void FinishPlayer()
    {
        CurrentState = State.Finished;
        if (PlayerRacer.bestLap < RaceSettings.BestLap)
        {
            PlayerPrefs.SetFloat(RaceSettings.RecordKey, PlayerRacer.bestLap);
            PlayerPrefs.Save();
        }
        if (player.TryGetComponent<PlayerDriver>(out var driver)) driver.enabled = false;
        var auto = player.gameObject.AddComponent<AIDriver>();
        auto.track = track;
        auto.skill = 0.85f;
    }

    void HandleInput()
    {
        var k = Keyboard.current;
        var g = Gamepad.current;

        bool pause = (k != null && k.escapeKey.wasPressedThisFrame) || (g != null && g.startButton.wasPressedThisFrame);
        if (pause && CurrentState != State.Finished)
        {
            Paused = !Paused;
            Time.timeScale = Paused ? 0f : 1f;
            AudioListener.pause = Paused;
        }

        bool restart = (k != null && (k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame))
            || (g != null && g.buttonSouth.wasPressedThisFrame && (Paused || CurrentState == State.Finished));
        if (restart)
        {
            Time.timeScale = 1f;
            AudioListener.pause = false;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
            return;
        }

        bool menu = (k != null && k.mKey.wasPressedThisFrame) || (g != null && g.buttonEast.wasPressedThisFrame && (Paused || CurrentState == State.Finished));
        if (menu && (Paused || CurrentState == State.Finished))
        {
            Time.timeScale = 1f;
            AudioListener.pause = false;
            SceneManager.LoadScene(0);
            return;
        }

        bool reset = (k != null && k.rKey.wasPressedThisFrame) || (g != null && g.selectButton.wasPressedThisFrame);
        if (reset && !Paused && CurrentState == State.Racing) ResetCar(player);
    }

    public void ResetCar(CarController car)
    {
        var r = racers.Find(x => x.car == car);
        if (r == null) return;
        car.ResetTo(track.PointAt(r.lastD) + Vector3.up * 0.8f, Quaternion.LookRotation(track.TangentAt(r.lastD)));
        r.hint = -1;
    }
}
