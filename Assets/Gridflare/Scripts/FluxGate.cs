using System.Collections.Generic;
using UnityEngine;

public class FluxGate : MonoBehaviour
{
    public float amount = 0.3f;

    readonly Dictionary<CarController, float> lastHit = new();

    void OnTriggerEnter(Collider other)
    {
        var car = other.attachedRigidbody ? other.attachedRigidbody.GetComponent<CarController>() : null;
        if (!car || (lastHit.TryGetValue(car, out float t) && Time.time - t < 5f)) return;
        lastHit[car] = Time.time;
        car.AddFlux(amount);
        if (RaceManager.Instance) RaceManager.Instance.GatePassed(car);
    }
}
