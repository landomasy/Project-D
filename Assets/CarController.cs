/*
 * AI-Generated Code Citation
 * Model: Claude (Anthropic), Claude Sonnet 5.5
 * Date Generated: December 6, 2026
 * Prompt: "Write a car controller for an endless driving game where the car stays at the origin and
 *          steers sideways, with WASD controls that switch to the arrow keys while a typing prompt
 *          is active, a speed multiplier for accelerating and braking, and a tilt on the car model."
 * Revision (December 13, 2026): Keys are now read through the Key list instead of KeyControl,
 *          which removes the need for the UnityEngine.InputSystem.Controls namespace.
 */

using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody))]
public class CarController : MonoBehaviour
{
    [Header("Steering")]
    public float maxSteerSpeed = 9f;       // Fastest sideways speed in meters per second
    public float steerAcceleration = 30f;  // How quickly the sideways speed changes
    public float laneLimit = 3.5f;         // How far from the road center the car can go

    [Header("Speed Control")]
    public float minSpeedMultiplier = 0.6f;  // Fraction of the road speed while braking (S / Down)
    public float maxSpeedMultiplier = 1.3f;  // Fraction of the road speed while accelerating (W / Up)
    public float speedChangeRate = 1.5f;     // How quickly the speed multiplier changes

    [Header("Visuals")]
    public Transform model;                // The visible car, which tilts while steering
    public float tiltAmount = 12f;         // Degrees the car turns at full sideways speed
    public float tiltSmoothing = 8f;       // How quickly the tilt follows

    [Header("State")]
    public bool controlsEnabled = true;    // Turned off by game logic when the run ends

    // Read by the road, which scrolls faster or slower to match
    public float SpeedMultiplier { get; private set; } = 1f;

    private float sideVelocity;            // Current sideways speed

    void Update()
    {
        ReadInput(out float steer, out float throttle);

        // Speed up or slow down the sideways movement smoothly toward the target
        float targetSide = steer * maxSteerSpeed;
        sideVelocity = Mathf.MoveTowards(sideVelocity, targetSide, steerAcceleration * Time.deltaTime);

        // Move sideways, staying on the road
        Vector3 position = transform.position;
        float newX = position.x + sideVelocity * Time.deltaTime;
        if (Mathf.Abs(newX) >= laneLimit && Mathf.Sign(newX) == Mathf.Sign(sideVelocity))
            sideVelocity = 0f; // Stop pushing against the edge of the road
        position.x = Mathf.Clamp(newX, -laneLimit, laneLimit);
        transform.position = position;

        // Ease the speed multiplier toward faster, slower, or normal
        float targetMultiplier = 1f;
        if (throttle > 0f) targetMultiplier = maxSpeedMultiplier;
        else if (throttle < 0f) targetMultiplier = minSpeedMultiplier;
        SpeedMultiplier = Mathf.MoveTowards(SpeedMultiplier, targetMultiplier, speedChangeRate * Time.deltaTime);

        // Tilt the car model slightly in the direction it is steering
        if (model != null)
        {
            float tilt = (sideVelocity / maxSteerSpeed) * tiltAmount;
            Quaternion targetRotation = Quaternion.Euler(0f, tilt, 0f);
            model.localRotation = Quaternion.Slerp(model.localRotation, targetRotation, tiltSmoothing * Time.deltaTime);
        }
    }

    // Reads steering (-1 to 1) and throttle (-1 to 1) from WASD, or from the arrow keys while typing
    void ReadInput(out float steer, out float throttle)
    {
        steer = 0f;
        throttle = 0f;

        Keyboard keyboard = Keyboard.current;
        if (keyboard == null || !controlsEnabled) return;

        if (TypingState.IsTyping)
        {
            // During a typing prompt only the arrow keys drive, so typed letters never steer
            steer = Axis(keyboard, Key.LeftArrow, Key.RightArrow);
            throttle = Axis(keyboard, Key.DownArrow, Key.UpArrow);
        }
        else
        {
            steer = Axis(keyboard, Key.A, Key.D);
            throttle = Axis(keyboard, Key.S, Key.W);
        }
    }

    // Combines two keys into one axis: positive key = +1, negative key = -1
    float Axis(Keyboard keyboard, Key negative, Key positive)
    {
        return (keyboard[positive].isPressed ? 1f : 0f) - (keyboard[negative].isPressed ? 1f : 0f);
    }
}