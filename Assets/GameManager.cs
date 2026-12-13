/*
 * AI-Generated Code Citation
 * Model: Claude (Anthropic), Claude Sonnet 5.5
 * Date Generated: December 13, 2026
 * Prompt: "Write a GameManager for an endless driving game that keeps a distance-based score, ends the
 *          run when the car crashes, stops the road and controls, shows a results screen after a short
 *          delay with the score and time survived, and restarts with R or a button."
 * Revision (December 13, 2026): Added point bonuses and penalties from typing checks, counts of texts
 *          answered, and an editable closing message on the results screen.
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
    [TextArea] public string awarenessMessage = "No text is worth a life."; // Shown at the bottom of the results (leave empty to hide)

    // True while the run is in progress
    public bool IsPlaying { get; private set; } = true;

    // The current score: distance driven plus any typing bonuses or penalties, never below zero
    public int Score
    {
        get
        {
            int distancePoints = road != null ? Mathf.FloorToInt(road.DistanceTravelled * pointsPerMeter) : 0;
            return Mathf.Max(0, distancePoints + bonusPoints);
        }
    }

    private float timeSurvived;             // Seconds the player has lasted
    private bool resultsShown;
    private int bonusPoints;                // Points gained or lost from typing checks (can be negative)
    private int typingCompleted;            // Messages the player finished in time
    private int typingFailed;               // Messages the player ran out of time on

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

    // Adds points to the score (a negative number takes points away); called by the typing system
    public void AddPoints(int amount)
    {
        if (IsPlaying) bonusPoints += amount;
    }

    // Records whether a typing check was passed or failed, for the results screen
    public void RecordTypingResult(bool success)
    {
        if (!IsPlaying) return;

        if (success) typingCompleted++;
        else typingFailed++;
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
        {
            string text = "CRASHED!\nScore: " + Score + "\nTime survived: " + FormatTime(timeSurvived);

            int totalTexts = typingCompleted + typingFailed;
            if (totalTexts > 0)
                text += "\nTexts answered: " + typingCompleted + " of " + totalTexts;

            if (!string.IsNullOrEmpty(awarenessMessage))
                text += "\n\n" + awarenessMessage;

            resultsText.text = text;
        }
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