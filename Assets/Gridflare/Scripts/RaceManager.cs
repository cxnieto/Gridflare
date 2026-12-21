using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class RaceManager : MonoBehaviour
{
    public enum State { Intro, Countdown, Racing, Finished, Results }

    public class Racer
    {
        public CarController car;
        public string name;
        public int model, lap, position, hint = -1, finishOrder;
        public float total, lastD, lapStart, finishTime, wrongWay, lastLap = float.MaxValue, bestLap = float.MaxValue;
        public bool finished, eliminated, isPlayer;
    }

    public static RaceManager Instance { get; private set; }

    public TrackSpline track;
    public Transform trackRoot, podium;
    public CarController player;
    public CarController[] cars;
    public GhostCar ghostCar;
    public string music = "docks";
    public float countdown = 3f;

    public readonly List<Racer> racers = new();
    public readonly List<Racer> order = new();
    public State CurrentState { get; private set; }
    public float RaceTime { get; private set; }
    public float CountdownLeft { get; private set; }
    public bool Paused { get; private set; }
    public Racer PlayerRacer { get; private set; }
    public int Laps { get; private set; }
    public readonly DriftCombo drift = new();
    public readonly FluxAttackClock fluxClock = new();
    public int DriftTotal { get; private set; }
    public int NewTags { get; private set; }
    public int Credits { get; private set; }
    public float PrevBest { get; private set; }

    public event Action<string, string, Color> OnPop;
    public event Action<string> OnToast;
    public event Action<Achievement> OnAchievement;
    public event Action OnResults;

    int finishedCount, driftCount, bestCombo, gates, eliminatedCount;
    bool ledEveryLap = true;
    Ghost recording = new(), best;
    float recordTimer;

    void Awake()
    {
        Instance = this;
        Time.fixedDeltaTime = 0.01f;
        Time.timeScale = 1f;
        AudioListener.pause = false;
        if (Session.mirror)
        {
            trackRoot.localScale = new Vector3(-1f, 1f, 1f);
            var pts = track.controlPoints;
            for (int i = 0; i < pts.Length; i++) pts[i].x = -pts[i].x;
            track.Bake();
        }
        Laps = Session.mode switch { Mode.Elimination => Elimination.LapsFor(cars.Length), Mode.FluxAttack => 999, _ => Session.laps };
    }

    void Start()
    {
        Sound.Music(music);
        var rivals = new List<int>();
        for (int i = 0; i < Catalog.Cars.Length; i++) if (i != Session.Car) rivals.Add(i);
        int[] slots = { 3, 0, 1, 2, 4, 5 };
        for (int i = 0; i < cars.Length; i++)
        {
            bool isPlayer = cars[i] == player;
            int model = isPlayer ? Session.Car : rivals[(i - 1 + rivals.Count) % rivals.Count];
            var car = cars[i];
            float d = track.Length - 14f - slots[i] * 9f;
            Vector3 pos = track.PointAt(d) + track.RightAt(d) * (slots[i] % 2 == 0 ? -3.2f : 3.2f) + Vector3.up * 0.6f;
            if (Session.Solo && isPlayer) { d = track.Length - 14f; pos = track.PointAt(d) + Vector3.up * 0.6f; }
            car.ResetTo(pos, Quaternion.LookRotation(track.TangentAt(d)));
            car.GetComponent<CarLooks>().Apply(model, isPlayer ? Session.Livery : i % Catalog.LiveriesPerCar);
            car.Configure(Catalog.Cars[model]);
            if (!isPlayer && car.TryGetComponent(out AIDriver ai))
            {
                var rival = Catalog.Rivals[(i - 1) % Catalog.Rivals.Length];
                ai.skill = rival.skill * Catalog.SkillScale(Session.difficulty);
                ai.aggression = rival.aggression;
                ai.track = track;
            }
            if (Session.Solo && !isPlayer) { car.gameObject.SetActive(false); continue; }
            var r = new Racer { car = car, name = isPlayer ? "YOU" : Catalog.Rivals[(i - 1) % Catalog.Rivals.Length].name, model = model, isPlayer = isPlayer };
            r.lastD = track.Project(car.transform.position, ref r.hint);
            r.total = r.lastD > track.Length * 0.5f ? r.lastD - track.Length : r.lastD;
            car.InputLocked = true;
            racers.Add(r);
            order.Add(r);
            if (isPlayer) PlayerRacer = r;
        }
        player.OnCrash += _ => drift.Crash();
        PrevBest = Save.Data.BestLap(Session.TrackKey);
        if (Session.mode == Mode.TimeTrial && ghostCar)
        {
            best = Save.LoadGhost(Session.TrackKey);
            ghostCar.ghost = best;
        }
        else if (ghostCar) ghostCar.gameObject.SetActive(false);
        CountdownLeft = countdown;
        CurrentState = Session.mode == Mode.GrandPrix ? State.Intro : State.Countdown;
        Standings();
    }

    public void BeginCountdown()
    {
        if (CurrentState == State.Intro) CurrentState = State.Countdown;
    }

    void Update()
    {
        HandleInput();
        if (Paused || CurrentState == State.Intro) return;
        float dt = Time.deltaTime;

        if (CurrentState == State.Countdown)
        {
            int before = Mathf.CeilToInt(CountdownLeft);
            CountdownLeft -= dt;
            if (Mathf.CeilToInt(CountdownLeft) != before && CountdownLeft > 0f) Sound.Beep();
            if (CountdownLeft <= 0f)
            {
                CurrentState = State.Racing;
                foreach (var r in racers) { r.car.InputLocked = false; r.lapStart = 0f; }
                if (ghostCar) ghostCar.lapStart = 0f;
                Sound.Go();
                Pop("GO!", "", ComicUi.Yellow);
            }
            return;
        }

        RaceTime += dt;
        if (CurrentState == State.Racing) Track(dt);
        Standings();
        if (CurrentState == State.Racing && Session.mode == Mode.FluxAttack)
        {
            fluxClock.Tick(dt);
            if (fluxClock.Over) FinishPlayer();
        }
    }

    void Track(float dt)
    {
        float length = track.Length;
        foreach (var r in racers)
        {
            if (r.eliminated) continue;
            float d = track.Project(r.car.transform.position, ref r.hint);
            float delta = d - r.lastD;
            if (delta < -length * 0.5f) delta += length;
            else if (delta > length * 0.5f) delta -= length;
            r.total += delta;
            r.lastD = d;
            bool back = Vector3.Dot(r.car.Rb.linearVelocity, track.TangentAt(d)) < -2f;
            r.wrongWay = back ? r.wrongWay + dt : Mathf.Max(0f, r.wrongWay - dt * 2f);
            int lap = Mathf.FloorToInt(r.total / length);
            if (lap > r.lap && !r.finished) LapDone(r, lap);
        }

        if (!PlayerRacer.finished)
        {
            var car = player;
            int banked = drift.Update(dt, car.IsDrifting, car.SlipAngle, car.Rb.linearVelocity.magnitude);
            if (banked > 0)
            {
                DriftTotal += banked;
                driftCount++;
                if (banked > bestCombo) bestCombo = banked;
                Pop("DRIFT!", $"+{banked:N0}", ComicUi.Pink);
            }
            recordTimer += dt;
            if (recordTimer >= Ghost.Interval)
            {
                recordTimer -= Ghost.Interval;
                recording.Add(car.transform.position, car.transform.rotation);
            }
        }
    }

    void LapDone(Racer r, int lap)
    {
        r.lap = lap;
        float lapTime = RaceTime - r.lapStart;
        r.lapStart = RaceTime;
        if (lap > 0)
        {
            r.lastLap = lapTime;
            r.bestLap = Mathf.Min(r.bestLap, lapTime);
        }

        if (r.isPlayer && lap > 0)
        {
            if (r.position != 1) ledEveryLap = false;
            float prev = Save.Data.BestLap(Session.TrackKey);
            if (Save.Data.RecordLap(Session.TrackKey, lapTime))
            {
                Toast(prev < float.MaxValue ? $"NEW BEST LAP  {TimeFormat.Delta(lapTime - prev)}" : "FIRST LAP ON THE BOOKS");
                if (Session.mode == Mode.TimeTrial)
                {
                    Save.SaveGhost(Session.TrackKey, recording);
                    best = Ghost.From(recording.ToArray());
                    if (ghostCar) ghostCar.ghost = best;
                    Earn(150);
                }
            }
            recording = new Ghost();
            recordTimer = 0f;
            if (ghostCar) ghostCar.lapStart = RaceTime;
            if (lap == Laps - 1 && Laps > 1 && Session.mode != Mode.FluxAttack) Pop("FINAL LAP", "", ComicUi.Cyan);
        }

        if (Session.mode == Mode.Elimination && lap > 0 && r == order[0] && lap > eliminatedCount)
        {
            var ids = new List<int>();
            foreach (var o in order) ids.Add(racers.IndexOf(o));
            var outSet = new HashSet<int>();
            for (int i = 0; i < racers.Count; i++) if (racers[i].eliminated) outSet.Add(i);
            int victim = Elimination.Next(ids, outSet);
            if (victim >= 0) Eliminate(racers[victim]);
        }

        if (lap >= Laps && Session.mode != Mode.Elimination) Finish(r);
    }

    void Eliminate(Racer r)
    {
        eliminatedCount++;
        r.eliminated = true;
        r.finishOrder = racers.Count - eliminatedCount + 1;
        r.car.InputLocked = true;
        if (r.car.TryGetComponent(out AIDriver ai)) ai.enabled = false;
        Pop("OUT!", r.name, ComicUi.Orange);
        if (r.isPlayer) { FinishPlayer(); return; }
        int left = racers.FindAll(x => !x.eliminated).Count;
        if (left == 1) Finish(racers.Find(x => !x.eliminated));
    }

    void Finish(Racer r)
    {
        if (r.finished) return;
        r.finished = true;
        r.finishTime = RaceTime;
        r.finishOrder = Session.mode == Mode.Elimination ? 1 : ++finishedCount;
        if (r.isPlayer) FinishPlayer();
    }

    void FinishPlayer()
    {
        if (CurrentState != State.Racing) return;
        var r = PlayerRacer;
        if (!r.finished) { r.finished = true; r.finishTime = RaceTime; }
        int banked = drift.Bank();
        if (banked > 0) { DriftTotal += banked; driftCount++; bestCombo = Mathf.Max(bestCombo, banked); }
        CurrentState = State.Finished;
        if (player.TryGetComponent<PlayerDriver>(out var driver)) driver.enabled = false;
        var auto = player.gameObject.AddComponent<AIDriver>();
        auto.track = track;
        auto.skill = 0.85f;
        Standings();
        Reward();
        Invoke(nameof(ShowResults), 2.5f);
    }

    public int PlayerPosition => Session.Solo ? 1 : PlayerRacer.position;

    void Reward()
    {
        var p = Save.Data;
        int pos = PlayerPosition;
        float km = Mathf.Max(0f, PlayerRacer.total) / 1000f;
        p.FinishRace(Session.mode, Session.track, pos, Session.difficulty, km, driftCount, bestCombo, gates, ledEveryLap && pos == 1);
        int credits = Session.Solo ? DriftTotal / 50 + NewTags * 150 : Catalog.RaceCredits(pos, Session.difficulty, DriftTotal, NewTags);
        if (Session.mode == Mode.FluxAttack)
        {
            int meters = Mathf.RoundToInt(PlayerRacer.total);
            if (meters > p.fluxAttackBest) p.fluxAttackBest = meters;
            credits += meters / 10;
        }
        if (Session.mode == Mode.Daily && p.CompleteDaily(Session.daily.seed)) credits += 1000;
        if (Session.mode == Mode.GrandPrix)
        {
            foreach (var r in racers) Session.cupPoints[CarIndex(r)] += Catalog.PointsFor(r.position);
            if (Session.cupRace == Catalog.Cups[Session.cup].tracks.Length - 1)
            {
                int place = 1, mine = Session.cupPoints[0];
                for (int i = 1; i < Session.cupPoints.Length; i++) if (Session.cupPoints[i] > mine) place++;
                p.FinishCup(Session.cup, place);
            }
        }
        Earn(credits);
        foreach (var a in Achievements.Evaluate(p)) OnAchievement?.Invoke(a);
        Save.Write();
    }

    public int CarIndex(Racer r) => Array.IndexOf(cars, r.car);

    void Earn(int amount)
    {
        Credits += amount;
        Save.Data.Earn(amount);
    }

    void ShowResults()
    {
        CurrentState = State.Results;
        if (podium && !Session.Solo) Podium();
        OnResults?.Invoke();
    }

    void Podium()
    {
        var top = new List<Racer>(order);
        for (int i = 0; i < 3 && i < top.Count; i++)
        {
            var slot = podium.Find($"Slot{i + 1}");
            var car = top[i].car;
            car.InputLocked = true;
            if (car.TryGetComponent(out AIDriver ai)) ai.enabled = false;
            car.Rb.interpolation = RigidbodyInterpolation.None;
            car.Rb.isKinematic = true;
            car.transform.SetPositionAndRotation(slot.position, slot.rotation);
            var rends = car.GetComponentsInChildren<Renderer>();
            var b = rends[0].bounds;
            foreach (var rend in rends) b.Encapsulate(rend.bounds);
            Vector3 pos = slot.position + new Vector3(slot.position.x - b.center.x, slot.position.y - 0.45f - b.min.y, slot.position.z - b.center.z);
            car.Rb.position = pos;
            car.Rb.rotation = slot.rotation;
            car.transform.SetPositionAndRotation(pos, slot.rotation);
        }
        var cam = podium.GetComponentInChildren<Camera>(true);
        if (cam)
        {
            foreach (var c in FindObjectsByType<Camera>(FindObjectsSortMode.None)) c.enabled = false;
            cam.gameObject.SetActive(true);
            cam.enabled = true;
        }
    }

    void Standings()
    {
        order.Sort((a, b) =>
        {
            bool fa = a.finished || a.eliminated, fb = b.finished || b.eliminated;
            if (fa && fb) return a.finishOrder.CompareTo(b.finishOrder);
            if (fa != fb) return a.finished ? -1 : b.finished ? 1 : a.eliminated ? 1 : -1;
            return b.total.CompareTo(a.total);
        });
        for (int i = 0; i < order.Count; i++) order[i].position = i + 1;
    }

    public void GatePassed(CarController car)
    {
        if (car != player || CurrentState != State.Racing) return;
        gates++;
        Sound.Gate();
        if (Session.mode == Mode.FluxAttack) { fluxClock.Gate(); Pop("+5 SEC", "FLUX GATE", ComicUi.Cyan); }
        else Pop("FLUX!", "+30%", ComicUi.Cyan);
    }

    public void PadHit(CarController car)
    {
        if (car != player || CurrentState != State.Racing) return;
        Sound.Boost();
        if (Session.mode == Mode.FluxAttack) fluxClock.Pad();
        Pop("ZOOM!", "", ComicUi.Yellow);
    }

    public void TagFound(int index)
    {
        if (!Save.Data.CollectTag(Session.track, index)) return;
        NewTags++;
        Sound.Tag();
        Pop("TAGGED!", $"{Save.Data.TagCount(Session.track)}/{Catalog.TagsPerTrack}", ComicUi.Lime);
    }

    void Pop(string big, string small, Color c) => OnPop?.Invoke(big, small, c);
    void Toast(string text) => OnToast?.Invoke(text);

    public void TogglePause()
    {
        if (CurrentState == State.Results || CurrentState == State.Intro) return;
        Paused = !Paused;
        Time.timeScale = Paused ? 0f : 1f;
        AudioListener.pause = Paused;
    }

    public void Restart()
    {
        Time.timeScale = 1f;
        AudioListener.pause = false;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    public void Menu()
    {
        Time.timeScale = 1f;
        AudioListener.pause = false;
        SceneManager.LoadScene("Menu");
    }

    public void NextRace()
    {
        if (Session.mode == Mode.GrandPrix && Session.NextCupRace()) SceneManager.LoadScene(Session.SceneFor(Session.track));
        else Menu();
    }

    void HandleInput()
    {
        var k = Keyboard.current;
        var g = Gamepad.current;
        if ((k != null && k.escapeKey.wasPressedThisFrame) || (g != null && g.startButton.wasPressedThisFrame)) TogglePause();
        bool reset = (k != null && k.rKey.wasPressedThisFrame) || (g != null && g.selectButton.wasPressedThisFrame);
        if (reset && !Paused && CurrentState == State.Racing) ResetCar(player);
#if UNITY_EDITOR
        if (k != null && k.f5Key.wasPressedThisFrame && CurrentState == State.Racing) PlayerRacer.total += track.Length - 30f;
        if (k != null && k.f6Key.wasPressedThisFrame) player.AddFlux(1f);
#endif
    }

    public void ResetCar(CarController car)
    {
        var r = racers.Find(x => x.car == car);
        if (r == null) return;
        car.ResetTo(track.PointAt(r.lastD) + Vector3.up * 0.8f, Quaternion.LookRotation(track.TangentAt(r.lastD)));
        r.hint = -1;
        if (car == player) drift.Crash();
    }

    void OnDestroy()
    {
        Time.timeScale = 1f;
        AudioListener.pause = false;
    }
}
