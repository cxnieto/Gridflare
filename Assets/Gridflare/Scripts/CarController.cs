using System;
using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class CarController : MonoBehaviour
{
    [Header("Wheels: FL, FR, RL, RR")]
    public WheelCollider[] wheels = new WheelCollider[4];
    public Transform[] wheelMeshes = new Transform[4];

    [Header("Engine")]
    public float peakTorque = 560f;
    public float idleRpm = 1000f;
    public float redline = 8200f;
    public float[] gears = { 3.3f, 2.3f, 1.75f, 1.38f, 1.12f, 0.94f };
    public float finalDrive = 3.6f;
    public float reverseRatio = 3.1f;
    public float shiftTime = 0.25f;
    [Range(0f, 1f)] public float frontTorqueSplit = 0.3f;

    [Header("Chassis")]
    public float maxSteer = 34f;
    public float highSpeedSteer = 8f;
    public float steerSpeed = 4.5f;
    public float brakeTorque = 3400f;
    public float handbrakeTorque = 5000f;
    public float downforce = 3f;
    public float drag = 0.36f;
    public float antiRoll = 9000f;
    public Vector3 centerOfMass = new(0f, 0.45f, 0.05f);

    [Header("Flux")]
    public float boostForce = 9000f;
    public float fluxDrain = 0.3f;
    public float driftCharge = 0.25f;
    public float draftCharge = 0.2f;

    [NonSerialized] public float Throttle, Brake, Steer;
    [NonSerialized] public bool Handbrake, Boost, InputLocked;

    public float SpeedKmh { get; private set; }
    public float Rpm { get; private set; }
    public int Gear { get; private set; } = 1;
    public float Flux { get; private set; }
    public float AppliedThrottle { get; private set; }
    public bool IsDrifting { get; private set; }
    public bool IsDrafting { get; private set; }
    public bool IsBoosting { get; private set; }
    public bool Grounded { get; private set; }
    public float SlipAngle { get; private set; }
    public Rigidbody Rb { get; private set; }
    public event Action<string> OnEvent;
    public event Action<Vector3, float> OnCrash;

    float steerSmoothed, shiftTimer, tc = 1f, rearStiffness;

    void Awake()
    {
        Rb = GetComponent<Rigidbody>();
        Rb.centerOfMass = centerOfMass;
        rearStiffness = wheels[2].sidewaysFriction.stiffness;
        wheels[0].ConfigureVehicleSubsteps(5f, 12, 15);
        Rpm = idleRpm;
    }

    public void AddFlux(float amount) => Flux = Mathf.Clamp01(Flux + amount);

    public void Configure(CarSpec spec)
    {
        float s = (spec.speed - 3) / 2f, a = (spec.accel - 3) / 2f, h = (spec.handling - 3) / 2f, f = (spec.flux - 3) / 2f;
        peakTorque *= 1f + 0.12f * a + 0.06f * s;
        drag *= 1f - 0.12f * s;
        finalDrive *= 1f + 0.08f * a - 0.06f * s;
        maxSteer *= 1f + 0.12f * h;
        highSpeedSteer *= 1f + 0.18f * h;
        steerSpeed *= 1f + 0.2f * h;
        boostForce *= 1f + 0.2f * f;
        fluxDrain *= 1f - 0.15f * f;
        driftCharge *= 1f + 0.3f * f;
        draftCharge *= 1f + 0.3f * f;
        foreach (var w in wheels)
        {
            var sf = w.sidewaysFriction;
            sf.stiffness *= 1f + 0.1f * h;
            w.sidewaysFriction = sf;
        }
        rearStiffness = wheels[2].sidewaysFriction.stiffness;
    }

    void OnCollisionEnter(Collision c)
    {
        float hit = c.impulse.magnitude / Rb.mass;
        if (hit > 3f) OnCrash?.Invoke(c.GetContact(0).point, hit);
    }
    public void Notify(string message) => OnEvent?.Invoke(message);

    public void ResetTo(Vector3 position, Quaternion rotation)
    {
        Rb.linearVelocity = Vector3.zero;
        Rb.angularVelocity = Vector3.zero;
        Rb.position = position;
        Rb.rotation = rotation;
        transform.SetPositionAndRotation(position, rotation);
        Gear = 1;
        if (TryGetComponent(out CarFx fx)) fx.Lift();
    }

    void FixedUpdate()
    {
        float dt = Time.fixedDeltaTime;
        Vector3 v = Rb.linearVelocity;
        float speed = v.magnitude;
        float fwd = Vector3.Dot(v, transform.forward);
        SpeedKmh = speed * 3.6f;

        float throttle = InputLocked ? 0f : Mathf.Clamp01(Throttle);
        float brake = InputLocked ? 0f : Mathf.Clamp01(Brake);
        bool hand = InputLocked || Handbrake;

        if (Gear > 0 && brake > 0.1f && throttle < 0.1f && fwd < 0.5f) Gear = -1;
        else if (Gear < 0 && throttle > 0.1f && fwd > -0.5f) Gear = 1;

        float drive = Gear < 0 ? brake : throttle;
        float braking = Gear < 0 ? throttle : brake;
        AppliedThrottle = drive;

        Grounded = false;
        foreach (var w in wheels) Grounded |= w.isGrounded;

        float ratio = Gear < 0 ? reverseRatio : gears[Gear - 1];
        float wheelRpm = (Mathf.Abs(wheels[2].rpm) + Mathf.Abs(wheels[3].rpm)) * 0.5f;
        float targetRpm = Mathf.Max(idleRpm, wheelRpm * ratio * finalDrive);
        if (InputLocked) targetRpm = Mathf.Lerp(idleRpm, redline * 0.85f, Mathf.Clamp01(Throttle));
        else if (!Grounded) targetRpm = Mathf.Lerp(idleRpm, redline, drive);
        Rpm = Mathf.Lerp(Rpm, Mathf.Min(targetRpm, redline), dt * 12f);

        if (shiftTimer > 0f) shiftTimer -= dt;
        else if (Gear > 0 && Grounded)
        {
            if (Rpm > redline * 0.93f && Gear < gears.Length) { Gear++; shiftTimer = shiftTime; }
            else if (Rpm < redline * 0.5f && Gear > 1) { Gear--; shiftTimer = shiftTime; }
        }

        float r = Rpm / redline;
        float curve = 1f - Mathf.Pow((r - 0.68f) / 0.68f, 2f) * 0.55f;
        float engine = Rpm >= redline - 50f ? 0f : peakTorque * curve;
        float wheelTorque = engine * ratio * finalDrive * drive * (shiftTimer > 0f ? 0.2f : 1f) * (Gear < 0 ? -1f : 1f);

        float maxSlip = 0f;
        for (int i = 2; i < 4; i++)
            if (wheels[i].GetGroundHit(out var hit)) maxSlip = Mathf.Max(maxSlip, Mathf.Abs(hit.forwardSlip));
        tc = Mathf.MoveTowards(tc, maxSlip > 0.45f && !hand ? 0.35f : 1f, dt * 6f);
        wheelTorque *= tc;

        wheels[0].motorTorque = wheels[1].motorTorque = wheelTorque * frontTorqueSplit * 0.5f;
        wheels[2].motorTorque = wheels[3].motorTorque = wheelTorque * (1f - frontTorqueSplit) * 0.5f;

        float engineBrake = drive < 0.05f ? 120f : 0f;
        float b = braking * brakeTorque;
        wheels[0].brakeTorque = wheels[1].brakeTorque = b * 0.6f + engineBrake;
        wheels[2].brakeTorque = wheels[3].brakeTorque = b * 0.4f + engineBrake + (hand ? handbrakeTorque : 0f);

        var sf = wheels[2].sidewaysFriction;
        sf.stiffness = Mathf.MoveTowards(sf.stiffness, hand && speed > 5f ? rearStiffness * 0.5f : rearStiffness, dt * 4f);
        wheels[2].sidewaysFriction = sf;
        wheels[3].sidewaysFriction = sf;

        steerSmoothed = Mathf.MoveTowards(steerSmoothed, InputLocked ? 0f : Mathf.Clamp(Steer, -1f, 1f), dt * steerSpeed);
        wheels[0].steerAngle = wheels[1].steerAngle = Mathf.Lerp(maxSteer, highSpeedSteer, Mathf.Clamp01(speed / 70f)) * steerSmoothed;

        if (Grounded) Rb.AddForce(-transform.up * (downforce * speed * speed));
        Rb.AddForce(-v * (speed * drag * (IsDrafting ? 0.55f : 1f)));
        AntiRoll(wheels[0], wheels[1]);
        AntiRoll(wheels[2], wheels[3]);

        float slip = speed > 8f && fwd > 0f ? Vector3.Angle(transform.forward, Vector3.ProjectOnPlane(v, transform.up)) : 0f;
        SlipAngle = slip;
        IsDrifting = Grounded && slip > 9f;
        if (IsDrifting) AddFlux(driftCharge * dt * Mathf.Clamp01(slip / 25f) * Mathf.Clamp01(speed / 25f));

        IsDrafting = speed > 18f
            && Physics.Raycast(transform.position + transform.up * 0.8f + transform.forward * 2.6f, transform.forward, out var h, 30f, ~0, QueryTriggerInteraction.Ignore)
            && h.rigidbody && h.rigidbody != Rb;
        if (IsDrafting) AddFlux(draftCharge * dt);

        IsBoosting = Boost && !InputLocked && Flux > 0.01f && Grounded;
        if (IsBoosting)
        {
            Rb.AddForce(transform.forward * boostForce);
            Flux = Mathf.Max(0f, Flux - fluxDrain * dt);
        }
    }

    void AntiRoll(WheelCollider left, WheelCollider right)
    {
        bool gl = left.GetGroundHit(out var hl), gr = right.GetGroundHit(out var hr);
        float tl = gl ? (-left.transform.InverseTransformPoint(hl.point).y - left.radius) / left.suspensionDistance : 1f;
        float tr = gr ? (-right.transform.InverseTransformPoint(hr.point).y - right.radius) / right.suspensionDistance : 1f;
        float force = (tl - tr) * antiRoll;
        if (gl) Rb.AddForceAtPosition(left.transform.up * -force, left.transform.position);
        if (gr) Rb.AddForceAtPosition(right.transform.up * force, right.transform.position);
    }

    void LateUpdate()
    {
        Quaternion inv = Quaternion.Inverse(Rb.rotation);
        for (int i = 0; i < 4; i++)
        {
            wheels[i].GetWorldPose(out var p, out var q);
            wheelMeshes[i].SetPositionAndRotation(transform.TransformPoint(inv * (p - Rb.position)), transform.rotation * (inv * q));
        }
    }
}
