using UnityEngine;


[RequireComponent(typeof(Camera))]
public class CarCamera : MonoBehaviour
{
    public CarController target;
    public float distance = 6.2f, height = 2f, baseFov = 60f, maxFov = 78f;

    Camera cam;
    int mode;
    Vector3 smoothFwd;
    float smoothY, shake, lean;

    void Awake() => cam = GetComponent<Camera>();

    void Start() { if (target) target.OnCrash += (_, hit) => shake = Mathf.Max(shake, Mathf.Clamp01(hit / 14f)); }

    void LateUpdate()
    {
        if (!target) return;
        float dt = Time.deltaTime;
        if (dt > 0f && Controls.Camera) mode = (mode + 1) % 4;
        baseFov = Options.Fov;
        maxFov = baseFov + 18f;
        Transform t = target.transform;
        Vector3 vel = target.Rb.linearVelocity;
        Vector3 fwd = t.forward;
        if (vel.sqrMagnitude > 9f && Vector3.Dot(vel, fwd) > 0f) fwd = Vector3.Slerp(fwd, vel.normalized, 0.4f);
        fwd.y *= 0.3f;
        fwd.Normalize();
        smoothFwd = smoothFwd == Vector3.zero ? fwd : Vector3.Slerp(smoothFwd, fwd, 1f - Mathf.Exp(-5f * dt));
        smoothY = smoothY == 0f ? t.position.y : Mathf.Lerp(smoothY, t.position.y, 1f - Mathf.Exp(-6f * dt));

        if (mode < 2)
        {
            float dist = mode == 0 ? distance : distance * 1.6f, h = mode == 0 ? height : height * 1.5f;
            Vector3 pivot = new(t.position.x, smoothY, t.position.z);
            transform.position = pivot - smoothFwd * dist + Vector3.up * h;
            transform.rotation = Quaternion.LookRotation(pivot + Vector3.up * 1.1f + smoothFwd * 2f - transform.position);
        }
        else if (mode == 2) transform.SetPositionAndRotation(t.TransformPoint(0f, 1.25f, 1.2f), t.rotation);
        else transform.SetPositionAndRotation(t.TransformPoint(0f, 0.6f, 2.35f), t.rotation);

        // the whole view leans a little into the corner, and shakes with a crash and at full flux
        lean = Mathf.Lerp(lean, mode < 2 ? -target.Steer * Mathf.Clamp01(target.SpeedKmh / 160f) * 2.2f : 0f, 1f - Mathf.Exp(-4f * dt));
        shake = Mathf.MoveTowards(shake, 0f, dt * 2.4f);
        float rattle = !Options.Shake || dt <= 0f ? 0f : shake * shake * 0.35f + (target.IsBoosting ? 0.018f : 0f);
        if (Controls.LookBack && dt > 0f)
        {
            Vector3 front = t.forward;
            front.y = 0f;
            transform.position = t.position + front.normalized * distance + Vector3.up * height;
            transform.rotation = Quaternion.LookRotation(t.position + Vector3.up * 0.9f - transform.position);
        }
        else transform.rotation *= Quaternion.Euler(0f, 0f, lean);
        transform.position += Random.insideUnitSphere * rattle;

        float fov = Mathf.Lerp(baseFov, maxFov, Mathf.Clamp01(target.SpeedKmh / 280f)) + (target.IsBoosting ? 8f : 0f);
        cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, fov, 1f - Mathf.Exp(-4f * dt));
    }
}
