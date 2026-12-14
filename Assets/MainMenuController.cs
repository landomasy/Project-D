/*
 * AI-Generated Code Citation
 * Model: Claude (Anthropic), Claude Sonnet 5.5
 * Date Generated: December 13, 2026
 * Prompt: "Write a simple Main Menu script for a Unity game with a method that loads the game scene,
 *          a method to quit, and that hides the Quit button in browser builds using a runtime check."
 */

using UnityEngine;
using UnityEngine.SceneManagement;

public class MainMenuController : MonoBehaviour
{
    public string gameSceneName = "SampleScene"; // Exact name of the scene file with the game (check Assets/Scenes)
    public GameObject quitButton;                // Hidden in browser builds, where quitting does nothing

    void Start()
    {
        // Make sure time is running, in case the player arrived here from a paused game
        Time.timeScale = 1f;

        // Application.Quit does nothing in a browser, so hide the button there.
        // This checks while the game is running, so the button still shows in the Editor.
        if (Application.platform == RuntimePlatform.WebGLPlayer && quitButton != null)
            quitButton.SetActive(false);
    }

    // Called by the Start button
    public void StartGame()
    {
        SceneManager.LoadScene(gameSceneName);
    }

    // Called by the Quit button (only works in a built desktop game, not in the Editor or a browser)
    public void QuitGame()
    {
        Application.Quit();
    }
}