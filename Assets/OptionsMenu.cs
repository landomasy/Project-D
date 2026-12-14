/*
 * AI-Generated Code Citation
 * Model: Claude (Anthropic), Claude Sonnet 5.5
 * Date Generated: December 13, 2026
 * Prompt: "Write an Options menu script for a Unity game with sliders for volume and a typing-time
 *          multiplier saved through PlayerPrefs, which hides the main menu panel while open and keeps
 *          keyboard navigation working."
 */

using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class OptionsMenu : MonoBehaviour
{
    public GameObject optionsPanel;   // The Options UI panel
    public GameObject mainPanel;      // Main menu panel, hidden while Options is open
    public Slider volumeSlider;       // Master volume, 0 to 1
    public Slider typingSlider;       // Typing time multiplier (1 = normal, higher = more time per message)
    public GameObject optionsButton;  // The main menu's Options button, re-selected when Options closes

    void Start()
    {
        // Load saved settings (or defaults) and show them on the sliders without triggering their callbacks
        float volume = PlayerPrefs.GetFloat("Volume", 1f);
        volumeSlider.SetValueWithoutNotify(volume);
        typingSlider.SetValueWithoutNotify(PlayerPrefs.GetFloat("TypingTime", 1f));

        // Apply the saved volume as soon as the game starts
        AudioListener.volume = volume;
    }

    // Opens the Options panel and hides the main menu behind it
    public void OpenOptions()
    {
        optionsPanel.SetActive(true);
        mainPanel.SetActive(false);
        Select(volumeSlider.gameObject);   // So the keyboard can use the sliders right away
    }

    // Closes the Options panel, saves the settings, and shows the main menu again
    public void CloseOptions()
    {
        PlayerPrefs.Save();
        optionsPanel.SetActive(false);
        mainPanel.SetActive(true);
        Select(optionsButton);
    }

    // Called by the volume slider whenever its value changes
    public void OnVolumeChanged(float value)
    {
        AudioListener.volume = value;
        PlayerPrefs.SetFloat("Volume", value);
    }

    // Called by the typing time slider; the game scene reads this when a run starts
    public void OnTypingTimeChanged(float value)
    {
        PlayerPrefs.SetFloat("TypingTime", value);
    }

    // Moves the menu selection (used by keyboard navigation) to the given object
    void Select(GameObject target)
    {
        if (EventSystem.current != null && target != null)
            EventSystem.current.SetSelectedGameObject(target);
    }
}