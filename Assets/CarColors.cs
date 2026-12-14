/*
 * AI-Generated Code Citation
 * Model: Claude (Anthropic), Claude Sonnet 5.5
 * Date Generated: December 13, 2026
 * Prompt: "Write a small static class holding a car color palette and the player's saved choice,
 *          shared between a menu scene and a game scene."
 */

using UnityEngine;

public static class CarColors
{
    // The colors the player can choose from. Edit this list to change the palette.
    public static readonly Color[] Palette = new Color[]
    {
        new Color(0.80f, 0.10f, 0.10f), // 0 Red
        new Color(0.95f, 0.50f, 0.10f), // 1 Orange
        new Color(0.95f, 0.80f, 0.15f), // 2 Yellow
        new Color(0.15f, 0.55f, 0.25f), // 3 Green
        new Color(0.10f, 0.60f, 0.65f), // 4 Teal
        new Color(0.15f, 0.35f, 0.85f), // 5 Blue
        new Color(0.50f, 0.20f, 0.70f), // 6 Purple
        new Color(0.93f, 0.93f, 0.93f), // 7 White
        new Color(0.70f, 0.70f, 0.72f), // 8 Silver
        new Color(0.10f, 0.10f, 0.10f)  // 9 Black
    };

    public const string Key = "CarColorIndex";  // The PlayerPrefs name the choice is saved under
    public const int DefaultIndex = 5;          // Blue, used until the player picks something

    // The saved palette position (guarded against a bad saved value)
    public static int GetIndex()
    {
        return Mathf.Clamp(PlayerPrefs.GetInt(Key, DefaultIndex), 0, Palette.Length - 1);
    }

    // The saved color itself
    public static Color GetColor()
    {
        return Palette[GetIndex()];
    }
}