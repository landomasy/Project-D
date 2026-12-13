/*
 * AI-Generated Code Citation
 * Model: Claude (Anthropic), Claude Sonnet 5.5
 * Date Generated: December 13, 2026
 * Prompt: "Write an obstacle script for an endless driving game where the car stays still and the road
 *          scrolls toward it: the obstacle moves backward at the road's speed, deletes itself once
 *          it is behind the car, and tells the game manager when it hits the car."
 */

using UnityEngine;

public class Obstacle : MonoBehaviour
{
    public float despawnZ = -15f;  // Once the obstacle is this far behind the car, it deletes itself

    void Update()
    {
        // Slide toward the car at the same speed as the road
        transform.position += Vector3.back * RoadManager.RoadSpeed * Time.deltaTime;

        if (transform.position.z < despawnZ)
            Destroy(gameObject);
    }

    // Runs when something enters this obstacle's trigger collider
    void OnTriggerEnter(Collider other)
    {
        // The collider belongs to the car, so look upward for its CarController
        if (other.GetComponentInParent<CarController>() != null && GameManager.Instance != null)
            GameManager.Instance.CarCrashed();
    }
}