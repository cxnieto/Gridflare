using UnityEngine;

/// Smoke, rubber on the road, sparks and flames of one car.
[RequireComponent(typeof(CarController))]
public class CarFx : MonoBehaviour
{
    static Material ink, puff;
    CarController car;
    ParticleSystem smoke, sparks, flames;
    readonly TrailRenderer[] marks = new TrailRenderer[2];
    float smokeDue, flameDue;

    static Material Flat(bool round)
    {
        // always in the build, and the comic pass draws over it like over the rest
        var m = new Material(Shader.Find("Sprites/Default"));
        if (!round) return m;
        const int n = 64;
        var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float r = new Vector2(x - n * 0.5f + 0.5f, y - n * 0.5f + 0.5f).magnitude / (n * 0.5f);
                float v = r > 0.8f ? 0.1f : 1f;
                tex.SetPixel(x, y, new Color(v, v, v, Mathf.Clamp01((0.97f - r) * 24f)));
            }
        tex.Apply();
        m.mainTexture = tex;
        return m;
    }

    ParticleSystem Make(string name, Material mat, Color a, Color b, float size, float speed, float life, float gravity, bool stretch)
    {
        var go = new GameObject(name);
        go.transform.SetParent(transform, false);
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main;
        main.playOnAwake = false;
        main.startLifetime = new ParticleSystem.MinMaxCurve(life * 0.6f, life);
        main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.3f, speed);
        main.startSize = new ParticleSystem.MinMaxCurve(size * 0.6f, size);
        main.startColor = new ParticleSystem.MinMaxGradient(a, b);
        main.gravityModifier = gravity;
        main.maxParticles = 120;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        var emission = ps.emission;
        emission.rateOverTime = 0f;
        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = 0.12f;
        var grow = ps.sizeOverLifetime;
        grow.enabled = true;
        grow.size = new ParticleSystem.MinMaxCurve(1f, stretch ? AnimationCurve.Linear(0f, 1f, 1f, 0f) : new AnimationCurve(new Keyframe(0f, 0.35f), new Keyframe(0.35f, 1f), new Keyframe(1f, 0f)));
        var r = go.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial = mat;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        if (stretch) (r.renderMode, r.velocityScale, r.lengthScale) = (ParticleSystemRenderMode.Stretch, 0.05f, 1.5f);
        ps.Play();
        return ps;
    }

    void Awake()
    {
        car = GetComponent<CarController>();
        if (!ink) ink = Flat(false);
        if (!puff) puff = Flat(true);
        smoke = Make("Smoke", puff, ComicUi.Paper, new Color(0.8f, 0.78f, 0.86f), 1.1f, 1.4f, 0.8f, -0.08f, false);
        sparks = Make("Sparks", ink, ComicUi.Yellow, ComicUi.Orange, 0.14f, 11f, 0.5f, 1.4f, true);
        flames = Make("Flames", puff, ComicUi.Cyan, ComicUi.Paper, 0.42f, 0.8f, 0.22f, 0f, false);
        for (int i = 0; i < 2; i++)
        {
            var t = new GameObject("Mark").AddComponent<TrailRenderer>();
            t.transform.SetParent(transform, false);
            (t.sharedMaterial, t.time, t.minVertexDistance, t.widthMultiplier, t.alignment, t.emitting) = (ink, 7f, 0.35f, 0.26f, LineAlignment.TransformZ, false);
            t.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            t.startColor = new Color(0.03f, 0.02f, 0.05f, 0.7f);
            t.endColor = new Color(0.03f, 0.02f, 0.05f, 0f);
            marks[i] = t;
        }
    }

    void OnEnable() => car.OnCrash += Crash;
    void OnDisable() => car.OnCrash -= Crash;

    /// A car that is put back on the road does not draw a line to it.
    public void Lift() { foreach (var m in marks) { m.emitting = false; m.Clear(); } }

    void LateUpdate()
    {
        bool slide = car.IsDrifting || car.Handbrake && !car.InputLocked && car.SpeedKmh > 25f || car.Brake > 0.8f && car.Gear > 0 && car.SpeedKmh > 90f;
        bool burn = car.AppliedThrottle > 0.8f && car.SpeedKmh < 22f && car.Grounded;
        smokeDue -= Time.deltaTime;
        for (int i = 0; i < 2; i++)
        {
            bool down = car.wheels[i + 2].GetGroundHit(out var hit);
            marks[i].emitting = down && slide;
            if (!down) continue;
            marks[i].transform.SetPositionAndRotation(hit.point + hit.normal * 0.03f, Quaternion.LookRotation(hit.normal, transform.forward));
            if (smokeDue > 0f || !slide && !burn) continue;
            smoke.transform.position = hit.point + Vector3.up * 0.2f;
            smoke.Emit(car.IsDrifting ? 2 : 1);
        }
        if (smokeDue <= 0f) smokeDue = 0.045f;
        if (!car.IsBoosting || (flameDue -= Time.deltaTime) > 0f) return;
        flameDue = 0.02f;
        for (int i = -1; i <= 1; i += 2) { flames.transform.position = transform.TransformPoint(0.45f * i, 0.42f, -2.25f); flames.Emit(1); }
    }

    void Crash(Vector3 at, float hit)
    {
        sparks.transform.position = at;
        sparks.Emit(Mathf.Clamp((int)(hit * 3f), 8, 40));
    }
}
