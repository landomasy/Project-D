/*
 * AI-Generated Code Citation
 * Model: Claude (Anthropic), Claude Sonnet 5.5
 * Date Generated: December 13, 2026
 * Prompt: "Write a small script that applies saved Options menu settings (volume and a typing time
 *          multiplier from PlayerPrefs) when the game scene starts."
 */

using UnityEngine;

public class SettingsApplier : MonoBehaviour
{
    public TypingManager typingManager;  // The typing system whose time limits are scaled

    void Start()
    {
        // Apply the saved volume (this also covers starting the game scene directly in the Editor)
        AudioListener.volume = PlayerPrefs.GetFloat("Volume", 1f);

        // Scale how much time the player gets to type each message (1 = unchanged)
        float multiplier = Mathf.Clamp(PlayerPrefs.GetFloat("TypingTime", 1f), 0.5f, 3f);
        if (typingManager != null)
        {
            typingManager.baseTime *= multiplier;
            typingManager.secondsPerCharacter *= multiplier;
        }
    }
}