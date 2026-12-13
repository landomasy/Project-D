/*
 * AI-Generated Code Citation
 * Model: Claude (Anthropic), Claude Sonnet 5.5
 * Date Generated: December 13, 2026
 * Prompt: "Write a GameManager for an endless driving game that keeps a distance-based score, ends the
 *          run when the car crashes, stops the road and controls, shows a results screen after a short
 *          delay with the score and time survived, and restarts with R or a button."
 */

using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using TMPro;

public class GameManager : MonoBehaviour
{
    // Singleton reference so other scripts (like Obstacle) can reach the GameManager easily
    public static GameManager Instance;

    [Header("References")]
    public CarController car;               // Disabled when the run ends
    public RoadManager road;                // Stopped when the run ends; also provides the distance for the score
    public TextMeshProUGUI scoreText;       // HUD text showing the score
    public GameObject resultsPanel;         // Panel shown after a crash
    public TextMeshProUGUI resultsText;     // Text inside the results panel

    [Header("Settings")]
    public float pointsPerMeter = 1f;       // How many points each meter driven is worth
    public float resultsDelay = 1f;         // Seconds between the crash and the results screen

    // True while the run is in progress
    public bool IsPlaying { get; private set; } = true;

    // The current score: distance driven, so it grows the longer the player survives
    public int Score
    {
        get { return road != null ? Mathf.FloorToInt(road.DistanceTravelled * pointsPerMeter) : 0; }
    }

    private float timeSurvived;             // Seconds the player has lasted
    private bool resultsShown;

    void Awake()
    {
        Instance = this;
    }

    void Start()
    {
        TypingState.IsTyping = false; // Always start a run with WASD controls
        if (resultsPanel != null) resultsPanel.SetActive(false);
    }

    void Update()
    {
        if (IsPlaying)
        {
            timeSurvived += Time.deltaTime;
            if (scoreText != null) scoreText.text = "Score: " + Score;
        }
        else if (resultsShown)
        {
            // Restart with R once the results screen is showing
            if (Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame)
                Restart();
        }
    }

    // Called by an Obstacle when it touches the car
    public void CarCrashed()
    {
        if (!IsPlaying) return;

        IsPlaying = false;
        TypingState.IsTyping = false;

        if (car != null) car.controlsEnabled = false;
        if (road != null) road.running = false;

        // Wait a moment so the player sees the crash before the results appear
        Invoke(nameof(ShowResults), resultsDelay);
    }

    void ShowResults()
    {
        resultsShown = true;
        if (resultsPanel != null) resultsPanel.SetActive(true);

        if (resultsText != null)
            resultsText.text = "CRASHED!\nScore: " + Score + "\nTime survived: " + FormatTime(timeSurvived);
    }

    // Reloads the scene for a new run; also called by the optional Restart button
    public void Restart()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    // Formats seconds as minutes:seconds (for example 01:23)
    string FormatTime(float seconds)
    {
        int total = Mathf.FloorToInt(seconds);
        return (total / 60).ToString("00") + ":" + (total % 60).ToString("00");
    }
}