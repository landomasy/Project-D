/*
 * AI-Generated Code Citation
 * Model: Claude (Anthropic), Claude Sonnet 5.5
 * Date Generated: December 6, 2026
 * Prompt: "Write a temporary test script that toggles the typing state with the Tab key and shows
 *          which control scheme is active on screen."
 */

using UnityEngine;
using UnityEngine.InputSystem;

public class TypingTestToggle : MonoBehaviour
{
    void Awake()
    {
        TypingState.IsTyping = false; // Always start with WASD controls
    }

    void Update()
    {
        // Tab pretends a typing prompt has started or ended
        if (Keyboard.current != null && Keyboard.current.tabKey.wasPressedThisFrame)
            TypingState.IsTyping = !TypingState.IsTyping;
    }

    // Shows the active control scheme in the top-left corner
    void OnGUI()
    {
        GUI.Label(new Rect(10, 10, 400, 30), TypingState.IsTyping ? "CONTROLS: ARROW KEYS (typing)" : "CONTROLS: WASD");
    }
}