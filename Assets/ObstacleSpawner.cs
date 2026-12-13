/*
 * AI-Generated Code Citation
 * Model: Claude (Anthropic), Claude Sonnet 5.5
 * Date Generated: December 13, 2026
 * Prompt: "Write an obstacle spawner for an endless driving game that spawns random obstacle prefabs
 *          far ahead of the car at distance-based intervals that shrink over time, with random
 *          sideways positions that cannot jump too far from the previous one."
 */

using UnityEngine;

public class ObstacleSpawner : MonoBehaviour
{
    [Header("What to Spawn")]
    public GameObject[] obstaclePrefabs;  // The obstacle variants; one is picked at random each time

    [Header("Placement")]
    public float spawnZ = 120f;           // How far ahead of the car obstacles appear
    public float xRange = 3.5f;           // How far left and right of center they can appear (matches the car's lane limit)
    public float maxSideShift = 4f;       // Most an obstacle can sit sideways from the previous one, which keeps patterns fair

    [Header("Difficulty")]
    public float startSpacing = 35f;      // Meters of road between obstacles at the start
    public float minSpacing = 22f;        // Meters of road between obstacles at the hardest
    public float rampSeconds = 120f;      // Seconds it takes to go from the start spacing to the minimum

    private float distanceSinceSpawn;     // Road traveled since the last obstacle appeared
    private float elapsed;                // Seconds since the run started
    private float lastX;                  // Sideways position of the previous obstacle

    void Update()
    {
        // Don't spawn anything once the run has ended
        if (GameManager.Instance == null || !GameManager.Instance.IsPlaying) return;
        if (obstaclePrefabs == null || obstaclePrefabs.Length == 0) return;

        elapsed += Time.deltaTime;

        // Measure distance traveled, so faster roads get obstacles at the same spacing, not the same time
        distanceSinceSpawn += RoadManager.RoadSpeed * Time.deltaTime;

        // The gap between obstacles shrinks as the run goes on
        float spacing = Mathf.Lerp(startSpacing, minSpacing, Mathf.Clamp01(elapsed / rampSeconds));

        if (distanceSinceSpawn >= spacing)
        {
            distanceSinceSpawn = 0f;
            Spawn();
        }
    }

    void Spawn()
    {
        // Pick a sideways position near the previous obstacle's, within the road
        float x = Mathf.Clamp(lastX + Random.Range(-maxSideShift, maxSideShift), -xRange, xRange);
        lastX = x;

        GameObject prefab = obstaclePrefabs[Random.Range(0, obstaclePrefabs.Length)];
        Instantiate(prefab, new Vector3(x, 0f, spawnZ), Quaternion.identity, transform);
    }
}