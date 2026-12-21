using System.Collections.Generic;
using UnityEngine;

public class BoostPad : MonoBehaviour
{
    public float impulse = 14f, flux = 0.1f;

    readonly Dictionary<CarController, float> lastHit = new();

    void OnTriggerEnter(Collider other)
    {
        var car = other.attachedRigidbody ? other.attachedRigidbody.GetComponent<CarController>() : null;
        if (!car || (lastHit.TryGetValue(car, out float t) && Time.time - t < 1.5f)) return;
        lastHit[car] = Time.time;
        car.Rb.AddForce(transform.forward * impulse, ForceMode.VelocityChange);
        car.AddFlux(flux);
        if (RaceManager.Instance) RaceManager.Instance.PadHit(car);
    }
}
