/*
 * AI-Generated Code Citation
 * Model: Claude (Anthropic), Claude Sonnet 5.5
 * Date Generated: December 13, 2026
 * Prompt: "Write a pause menu script for a keyboard-controlled endless driving game that opens with
 *          Escape, freezes time, stops typing input while paused, can't be used after a crash, and
 *          lets the keyboard navigate the pause buttons."
 */

using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class PauseMenu : MonoBehaviour
{
    public GameObject pausePanel;        // The pause menu UI panel
    public GameObject resumeButton;      // Button selected on pause, so the keyboard can navigate immediately
    public GameObject quitButton;        // Hidden in browser builds, where quitting does nothing
    public TypingManager typingManager;  // Turned off while paused, so typed letters don't count

    private bool isPaused;

    void Start()
    {
        Time.timeScale = 1f;
        if (pausePanel != null) pausePanel.SetActive(false);

        // Application.Quit does nothing in a browser, so hide the button there
        if (Application.platform == RuntimePlatform.WebGLPlayer && quitButton != null)
            quitButton.SetActive(false);
    }

    void Update()
    {
        // Can't pause once the run has ended
        if (GameManager.Instance == null || !GameManager.Instance.IsPlaying) return;

        // Escape only: letters (like P) are used for typing messages
        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            if (isPaused) Resume();
            else Pause();
        }
    }

    public void Pause()
    {
        isPaused = true;
        pausePanel.SetActive(true);
        Time.timeScale = 0f;  // Freezes the road, obstacles, car and every timer

        // Stop reading typed letters while the menu is open
        if (typingManager != null) typingManager.enabled = false;

        if (EventSystem.current != null && resumeButton != null)
            EventSystem.current.SetSelectedGameObject(resumeButton);
    }

    public void Resume()
    {
        isPaused = false;
        pausePanel.SetActive(false);
        Time.timeScale = 1f;

        if (typingManager != null) typingManager.enabled = true;
    }

    // Called by the Main Menu buttons on the pause menu and the results screen
    public void GoToMainMenu()
    {
        Time.timeScale = 1f;  // Reset before leaving so the menu isn't frozen
        SceneManager.LoadScene("MainMenu");
    }

    // Called by the pause menu's Quit button (only works in a built desktop game)
    public void QuitGame()
    {
        Application.Quit();
    }
}