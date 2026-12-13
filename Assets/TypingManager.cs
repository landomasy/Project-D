/*
 * AI-Generated Code Citation
 * Model: Claude (Anthropic), Claude Sonnet 5.5
 * Date Generated: December 13, 2026
 * Prompt: "Write a TypingManager for an endless driving game that shows a random phrase at random
 *          times, reads typed letters with the Input System, switches the car to arrow-key steering
 *          while a phrase is active, colors typed letters green and flashes red on a mistake, has a
 *          time limit, and applies a points and swerve penalty when the player fails."
 */

using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using TMPro;

public class TypingManager : MonoBehaviour
{
    [Header("Phrases (letters and spaces only)")]
    public string[] easyPhrases =
    {
        "on my way", "be there soon", "what is up", "call me back",
        "running late", "see you at six", "sounds good", "did you see that"
    };
    public string[] hardPhrases =
    {
        "i will be there in five minutes", "can you send me the address",
        "sorry i am stuck in traffic", "what time is dinner tonight",
        "yo i'll be there in ten"
    };
    public float hardPhrasesAfter = 60f;   // Seconds into the run before the longer phrases can appear
    [Range(0f, 1f)] public float hardChance = 0.5f; // Chance of a long phrase once they are allowed
    public bool requireSpaces = true;      // If off, spaces are filled in automatically

    [Header("Timing")]
    public float firstPromptDelay = 10f;   // Seconds before the first message
    public float minGap = 12f;             // Shortest wait between one message ending and the next
    public float maxGap = 25f;             // Longest wait between messages
    public float baseTime = 3f;            // Time allowed regardless of phrase length
    public float secondsPerCharacter = 0.5f; // Extra time allowed for each letter

    [Header("Rewards and Penalties")]
    public int successPoints = 0;          // Points for finishing a message (0 so texting isn't rewarded)
    public int failPenaltyPoints = 250;    // Points lost for failing a message (0 to turn off)
    public float swerveDuration = 1.5f;    // Seconds of lost control after failing (0 to turn off)
    public CarSwerve carSwerve;            // The car's swerve component

    [Header("UI")]
    public GameObject typingPanel;         // The message panel
    public TextMeshProUGUI phraseText;     // Shows the phrase, with typed letters in green
    public Slider timerBar;                // Shrinks as time runs out
    public float mistakeFlashSeconds = 0.15f; // How long the text flashes red after a wrong key

    private bool active;                   // True while a message is on screen
    private string target;                 // The phrase being typed
    private int index;                     // Position of the next letter to type
    private float timeLeft;
    private float totalTime;
    private float nextPromptTimer;         // Counts down to the next message
    private float runTime;                 // Seconds since the run started
    private float flashTimer;              // Counts down while the text is flashing red

    void Start()
    {
        nextPromptTimer = firstPromptDelay;
        if (typingPanel != null) typingPanel.SetActive(false);
        TypingState.IsTyping = false;
    }

    void Update()
    {
        bool playing = GameManager.Instance != null && GameManager.Instance.IsPlaying;

        // If the run ended (a crash) mid-message, close it without any penalty
        if (!playing)
        {
            if (active) EndPrompt();
            return;
        }

        runTime += Time.deltaTime;

        // Between messages: wait, then start the next one
        if (!active)
        {
            nextPromptTimer -= Time.deltaTime;
            if (nextPromptTimer <= 0f) StartPrompt();
            return;
        }

        // During a message: count down, read typing, update the display
        timeLeft -= Time.deltaTime;
        ReadTyping();
        if (!active) return; // The message was just completed

        if (flashTimer > 0f)
        {
            flashTimer -= Time.deltaTime;
            if (flashTimer <= 0f) RefreshText();
        }

        if (timerBar != null) timerBar.value = Mathf.Clamp01(timeLeft / totalTime);

        if (timeLeft <= 0f) FailPrompt();
    }

    void StartPrompt()
    {
        target = PickPhrase();
        if (string.IsNullOrEmpty(target))
        {
            nextPromptTimer = Random.Range(minGap, maxGap);
            return;
        }

        index = 0;
        SkipUntypable();

        totalTime = baseTime + CountRequired() * secondsPerCharacter;
        timeLeft = totalTime;

        active = true;
        TypingState.IsTyping = true; // Switches the car to arrow-key steering
        if (typingPanel != null) typingPanel.SetActive(true);
        RefreshText();
    }

    // Chooses an easy phrase, or a long one once the run has gone on a while
    string PickPhrase()
    {
        bool hardAllowed = runTime >= hardPhrasesAfter && hardPhrases.Length > 0;
        bool useHard = hardAllowed && (Random.value < hardChance || easyPhrases.Length == 0);
        string[] pool = useHard ? hardPhrases : easyPhrases;
        if (pool.Length == 0) return null;
        return pool[Random.Range(0, pool.Length)];
    }

    // Checks the letter keys (and Space) for new presses
    void ReadTyping()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null) return;

        for (int i = 0; i < 26; i++)
        {
            Key key = (Key)((int)Key.A + i);
            if (keyboard[key].wasPressedThisFrame)
                HandleCharacter((char)('a' + i));
        }

        if (requireSpaces && keyboard.spaceKey.wasPressedThisFrame)
            HandleCharacter(' ');
    }

    // Compares a typed character with the one the phrase is waiting for
    void HandleCharacter(char typed)
    {
        if (!active) return;

        if (typed == char.ToLower(target[index]))
        {
            index++;
            SkipUntypable();

            if (index >= target.Length)
            {
                CompletePrompt();
                return;
            }
        }
        else
        {
            flashTimer = mistakeFlashSeconds; // Wrong key: flash red and don't advance
        }

        RefreshText();
    }

    // Moves past characters the player doesn't have to type (punctuation, and spaces if they're turned off)
    void SkipUntypable()
    {
        while (index < target.Length && !IsRequired(target[index]))
            index++;
    }

    bool IsRequired(char c)
    {
        if ((c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z')) return true;
        return c == ' ' && requireSpaces;
    }

    int CountRequired()
    {
        int count = 0;
        foreach (char c in target)
            if (IsRequired(c)) count++;
        return count;
    }

    void CompletePrompt()
    {
        GameManager.Instance.RecordTypingResult(true);
        if (successPoints != 0) GameManager.Instance.AddPoints(successPoints);
        EndPrompt();
    }

    void FailPrompt()
    {
        GameManager.Instance.RecordTypingResult(false);
        if (failPenaltyPoints != 0) GameManager.Instance.AddPoints(-failPenaltyPoints);
        if (swerveDuration > 0f && carSwerve != null) carSwerve.Swerve(swerveDuration);
        EndPrompt();
    }

    // Closes the message and schedules the next one
    void EndPrompt()
    {
        active = false;
        TypingState.IsTyping = false; // Steering goes back to WASD
        if (typingPanel != null) typingPanel.SetActive(false);
        nextPromptTimer = Random.Range(minGap, maxGap);
    }

    // Rebuilds the on-screen text: typed letters in green, the rest in white (or red right after a mistake)
    void RefreshText()
    {
        if (phraseText == null) return;

        string typed = target.Substring(0, index);
        string remaining = target.Substring(index);
        string remainingColor = flashTimer > 0f ? "#FF5555" : "#FFFFFF";

        phraseText.text = "<color=#66FF66>" + typed + "</color><color=" + remainingColor + ">" + remaining + "</color>";
    }
}