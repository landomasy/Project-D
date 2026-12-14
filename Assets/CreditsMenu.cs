/*
 * AI-Generated Code Citation
 * Model: Claude (Anthropic), Claude Sonnet 5.5
 * Date Generated: December 13, 2026
 * Prompt: "Write a short script to show and hide a Credits panel, hiding the main menu panel
 *          while it is open and keeping keyboard navigation working."
 */

using UnityEngine;
using UnityEngine.EventSystems;

public class CreditsMenu : MonoBehaviour
{
    public GameObject creditsPanel;       // The Credits UI panel
    public GameObject mainPanel;          // Main menu panel, hidden while Credits is open
    public GameObject creditsBackButton;  // Selected when Credits opens, so the keyboard can go back
    public GameObject creditsButton;      // The main menu's Credits button, re-selected when Credits closes

    // Opens the Credits panel and hides the main menu behind it
    public void OpenCredits()
    {
        creditsPanel.SetActive(true);
        mainPanel.SetActive(false);
        Select(creditsBackButton);
    }

    // Closes the Credits panel and shows the main menu again
    public void CloseCredits()
    {
        creditsPanel.SetActive(false);
        mainPanel.SetActive(true);
        Select(creditsButton);
    }

    // Moves the menu selection (used by keyboard navigation) to the given object
    void Select(GameObject target)
    {
        if (EventSystem.current != null && target != null)
            EventSystem.current.SetSelectedGameObject(target);
    }
}