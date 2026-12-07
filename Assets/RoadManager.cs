/*
 * AI-Generated Code Citation
 * Model: Claude (Anthropic), Claude Sonnet 5.5
 * Date Generated: December 6, 2026
 * Prompt: "Write a RoadManager for an endless driving game where the car stays still and road tiles
 *          scroll toward it and are recycled at the front, with a road speed that increases over time
 *          and is adjusted by the car's speed multiplier."
 */

using System.Collections.Generic;
using UnityEngine;

public class RoadManager : MonoBehaviour
{
    // Current speed of the road in meters per second; obstacles use this to scroll with the road
    public static float RoadSpeed;

    [Header("Road")]
    public GameObject tilePrefab;    // The RoadTile prefab
    public float tileLength = 20f;   // Length of one tile (matches the prefab's Z scale)
    public int tileCount = 10;       // How many tiles are kept in a line

    [Header("Speed")]
    public float startSpeed = 20f;   // Road speed at the start of a run
    public float maxSpeed = 40f;     // Road speed once the ramp is finished
    public float rampSeconds = 120f; // Seconds it takes to reach the maximum speed
    public CarController car;        // The car, whose speed multiplier changes the road speed

    [HideInInspector] public bool running = true; // Set to false by game logic when the run ends

    // Total distance driven this run, in meters
    public float DistanceTravelled { get; private set; }

    private List<Transform> tiles = new List<Transform>();
    private float elapsed;           // Seconds since the run started

    void Awake()
    {
        RoadSpeed = 0f;
    }

    void Start()
    {
        // Lay down a line of tiles starting just behind the car and stretching far ahead
        for (int i = 0; i < tileCount; i++)
        {
            Vector3 position = new Vector3(0f, 0f, (i - 1) * tileLength);
            GameObject tile = Instantiate(tilePrefab, position, Quaternion.identity, transform);
            tiles.Add(tile.transform);
        }
    }

    void Update()
    {
        if (!running)
        {
            RoadSpeed = 0f;
            return;
        }

        elapsed += Time.deltaTime;

        // The road gets faster over time, and the player can speed it up or slow it down with W/S
        float cruiseSpeed = Mathf.Lerp(startSpeed, maxSpeed, Mathf.Clamp01(elapsed / rampSeconds));
        float multiplier = car != null ? car.SpeedMultiplier : 1f;
        RoadSpeed = cruiseSpeed * multiplier;
        DistanceTravelled += RoadSpeed * Time.deltaTime;

        // Slide every tile toward the car
        foreach (Transform tile in tiles)
            tile.position += Vector3.back * RoadSpeed * Time.deltaTime;

        // Any tile that has gone far enough behind the car jumps to the front of the line
        foreach (Transform tile in tiles)
        {
            if (tile.position.z < -tileLength * 1.5f)
                tile.position += Vector3.forward * tileLength * tileCount;
        }
    }
}