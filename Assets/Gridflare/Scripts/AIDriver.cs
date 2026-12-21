using UnityEngine;

[RequireComponent(typeof(CarController))]
public class AIDriver : MonoBehaviour
{
    public TrackSpline track;
    [Range(0.7f, 1.1f)] public float skill = 1f;
    public float laneOffset;
    [Range(0f, 1f)] public float aggression = 0.5f;

    CarController car;
    int hint = -1;
    float stuck, flipped, dodge;

    void Awake() => car = GetComponent<CarController>();

    void Update()
    {
        if (!track) return;
        float dt = Time.deltaTime;
        float d = track.Project(transform.position, ref hint);
        float speed = car.Rb.linearVelocity.magnitude;

        float side = 0f;
        if (Physics.Raycast(transform.position + transform.up * 0.8f + transform.forward * 2.6f, transform.forward, out var h, 14f, ~0, QueryTriggerInteraction.Ignore)
            && h.rigidbody && h.rigidbody != car.Rb)
            side = transform.InverseTransformPoint(h.rigidbody.position).x > 0f ? -1f : 1f;
        dodge = Mathf.MoveTowards(dodge, side * Mathf.Lerp(3.5f, 1.5f, aggression), dt * (side != 0f ? 3f : 1f));

        float look = Mathf.Clamp(speed * 0.6f, 9f, 32f);
        float offset = Mathf.Clamp(laneOffset + dodge, -5f, 5f);
        Vector3 target = track.PointAt(d + look) + track.RightAt(d + look) * offset;
        Vector3 local = transform.InverseTransformPoint(target);
        car.Steer = Mathf.Clamp(Mathf.Atan2(local.x, local.z) * Mathf.Rad2Deg / 22f, -1f, 1f);

        float grip = (11f + aggression) * skill, decel = 10f * skill, targetSpeed = 95f;
        float horizon = 25f + speed * speed / (2f * decel);
        for (float a = 0f; a <= horizon; a += 8f)
        {
            float k = Mathf.Max(track.CurvatureAt(d + a + 6f), 1e-4f);
            float corner = Mathf.Sqrt(grip / k);
            targetSpeed = Mathf.Min(targetSpeed, Mathf.Sqrt(corner * corner + 2f * decel * a));
        }

        float diff = targetSpeed - speed;
        car.Throttle = diff > 0f ? Mathf.Clamp01(0.4f + diff * 0.25f) : 0f;
        car.Brake = diff < -1f ? Mathf.Clamp01(-diff * 0.2f) : 0f;
        car.Handbrake = false;
        car.Boost = car.Flux > Mathf.Lerp(0.5f, 0.15f, aggression) && diff > 12f && Mathf.Abs(car.Steer) < 0.25f;

        stuck = !car.InputLocked && speed < 1.5f ? stuck + dt : 0f;
        flipped = transform.up.y < 0.3f ? flipped + dt : 0f;
        if (stuck > 3f || flipped > 2f)
        {
            car.ResetTo(track.PointAt(d) + Vector3.up * 0.8f, Quaternion.LookRotation(track.TangentAt(d)));
            hint = -1;
            stuck = flipped = 0f;
        }
    }
}
