/*
 * AI-Generated Code Citation
 * Model: Claude (Anthropic), Claude Sonnet 5.5
 * Date Generated: December 13, 2026
 * Prompt: "Write a small component for an endless driving game's car that, when triggered, takes away
 *          the player's steering for a short time and pushes the car sideways in a random direction."
 */

using UnityEngine;

[RequireComponent(typeof(CarController))]
public class CarSwerve : MonoBehaviour
{
    public float swerveSpeed = 6f;  // How fast the car is pushed sideways during a swerve (meters per second)

    private CarController car;
    private float timer;            // Seconds of swerve left
    private float direction;        // -1 pushes left, +1 pushes right

    void Awake()
    {
        car = GetComponent<CarController>();
    }

    // Starts a swerve: the player loses steering for the duration and the car drifts to one side
    public void Swerve(float duration)
    {
        timer = duration;
        direction = Random.value < 0.5f ? -1f : 1f;
        car.controlsEnabled = false;
    }

    void Update()
    {
        if (timer <= 0f) return;

        // If the run ended mid-swerve (a crash), stop pushing the car
        if (GameManager.Instance != null && !GameManager.Instance.IsPlaying)
        {
            timer = 0f;
            return;
        }

        timer -= Time.deltaTime;
        transform.position += Vector3.right * direction * swerveSpeed * Time.deltaTime;

        // Give the player their steering back when the swerve ends
        if (timer <= 0f) car.controlsEnabled = true;
    }
}