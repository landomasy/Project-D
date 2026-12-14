/*
 * AI-Generated Code Citation
 * Model: Claude (Anthropic), Claude Sonnet 5.5
 * Date Generated: December 13, 2026
 * Prompt: "Write a car color customization menu for Unity that builds a button for each palette color
 *          at runtime, saves the choice with PlayerPrefs, highlights the selected button, shows a
 *          preview, and hides the main menu panel while open with keyboard navigation working."
 */

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class CustomizeMenu : MonoBehaviour
{
    public GameObject customizePanel;     // The Customize UI panel
    public GameObject mainPanel;          // Main menu panel, hidden while Customize is open
    public GameObject customizeButton;    // The main menu's Customize button, re-selected when the panel closes

    public Button swatchPrefab;           // Template for one color button
    public Transform swatchContainer;     // Parent with a Grid Layout Group; the buttons are created inside it
    public Image preview;                 // Big swatch showing the chosen color
    public Renderer previewCar;           // Optional: a 3D car in the scene that is tinted live

    private List<Button> swatches = new List<Button>();
    private int selected;                 // Palette position of the chosen color

    void Start()
    {
        selected = CarColors.GetIndex();

        // Build one button for each color in the palette
        for (int i = 0; i < CarColors.Palette.Length; i++)
        {
            int index = i; // Copy, so each button remembers its own number

            Button swatch = Instantiate(swatchPrefab, swatchContainer);
            swatch.GetComponent<Image>().color = CarColors.Palette[i];
            swatch.onClick.AddListener(() => SelectColor(index));
            swatches.Add(swatch);
        }

        Refresh();
    }

    // Opens the Customize panel and hides the main menu behind it
    public void OpenCustomize()
    {
        customizePanel.SetActive(true);
        mainPanel.SetActive(false);
        Select(swatches[selected].gameObject); // Start the keyboard on the current color
    }

    // Closes the Customize panel, saves the choice, and shows the main menu again
    public void CloseCustomize()
    {
        PlayerPrefs.Save();
        customizePanel.SetActive(false);
        mainPanel.SetActive(true);
        Select(customizeButton);
    }

    // Called when a color button is clicked
    void SelectColor(int index)
    {
        selected = index;
        PlayerPrefs.SetInt(CarColors.Key, index);
        Refresh();
    }

    // Updates the buttons, the preview swatch, and the optional 3D preview to match the choice
    void Refresh()
    {
        for (int i = 0; i < swatches.Count; i++)
            swatches[i].transform.localScale = (i == selected) ? Vector3.one * 1.25f : Vector3.one; // Enlarge the chosen one

        Color chosen = CarColors.Palette[selected];

        if (preview != null) preview.color = chosen;
        if (previewCar != null) previewCar.material.color = chosen; // "_BaseColor" is URP Lit's main color
    }

    // Moves the menu selection (used by keyboard navigation) to the given object
    void Select(GameObject target)
    {
        if (EventSystem.current != null && target != null)
            EventSystem.current.SetSelectedGameObject(target);
    }
}