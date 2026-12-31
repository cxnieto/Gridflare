using UnityEngine;

[RequireComponent(typeof(CarController))]
public class PlayerDriver : MonoBehaviour
{
    CarController car;

    void Awake() => car = GetComponent<CarController>();

    void Update()
    {
        car.Throttle = Controls.Throttle;
        car.Brake = Controls.Brake;
        car.Steer = Controls.Steer;
        car.Handbrake = Controls.Handbrake;
        car.Boost = Controls.Boost;
    }
}
