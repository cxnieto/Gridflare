using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Camera))]
public class CarCamera : MonoBehaviour
{
    public CarController target;
    public float distance = 6.2f, height = 2f, baseFov = 60f, maxFov = 78f;

    Camera cam;
    int mode;
    Vector3 smoothFwd;
    float smoothY;

    void Awake()
    {
        cam = GetComponent<Camera>();
        baseFov = Options.Fov;
        maxFov = baseFov + 18f;
    }

    void LateUpdate()
    {
        if (!target) return;
        var k = Keyboard.current;
        var g = Gamepad.current;
        if ((k != null && k.cKey.wasPressedThisFrame) || (g != null && g.buttonNorth.wasPressedThisFrame)) mode = (mode + 1) % 4;

        float dt = Time.deltaTime;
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

        float fov = Mathf.Lerp(baseFov, maxFov, Mathf.Clamp01(target.SpeedKmh / 280f)) + (target.IsBoosting ? 8f : 0f);
        cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, fov, 1f - Mathf.Exp(-4f * dt));
    }
}
