/*
 * AI-Generated Code Citation
 * Model: Claude (Anthropic), Claude Sonnet 5.5
 * Date Generated: December 6, 2026
 * Prompt: "Write a tiny static class that tracks whether a typing prompt is currently active,
 *          so the car controller can switch from WASD steering to arrow-key steering."
 */

public static class TypingState
{
    // True while a typing prompt is on screen. While true, the car steers with the arrow keys
    // instead of WASD, so the letters W, A, S and D can be typed without also steering.
    public static bool IsTyping = false;
}