using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(CarController))]
public class PlayerDriver : MonoBehaviour
{
    CarController car;

    void Awake() => car = GetComponent<CarController>();

    void Update()
    {
        var k = Keyboard.current;
        var g = Gamepad.current;
        float throttle = 0f, brake = 0f, steer = 0f;
        bool handbrake = false, boost = false;

        if (k != null)
        {
            if (k.wKey.isPressed || k.upArrowKey.isPressed) throttle = 1f;
            if (k.sKey.isPressed || k.downArrowKey.isPressed) brake = 1f;
            if (k.aKey.isPressed || k.leftArrowKey.isPressed) steer -= 1f;
            if (k.dKey.isPressed || k.rightArrowKey.isPressed) steer += 1f;
            handbrake |= k.spaceKey.isPressed;
            boost |= k.leftShiftKey.isPressed || k.rightShiftKey.isPressed;
        }
        if (g != null)
        {
            throttle = Mathf.Max(throttle, g.rightTrigger.ReadValue());
            brake = Mathf.Max(brake, g.leftTrigger.ReadValue());
            float stick = g.leftStick.x.ReadValue();
            if (Mathf.Abs(stick) > Mathf.Abs(steer)) steer = stick;
            handbrake |= g.buttonSouth.isPressed;
            boost |= g.buttonWest.isPressed || g.rightShoulder.isPressed;
        }

        car.Throttle = throttle;
        car.Brake = brake;
        car.Steer = steer;
        car.Handbrake = handbrake;
        car.Boost = boost;
    }
}
