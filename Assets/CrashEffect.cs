/*
 * AI-Generated Code Citation
 * Model: Claude (Anthropic), Claude Sonnet 5.5
 * Date Generated: December 13, 2026
 * Prompt: "Write a small script that plays a particle burst on the car at the moment the game
 *          manager reports that the run has ended in a crash."
 */

using UnityEngine;

public class CrashEffect : MonoBehaviour
{
    public ParticleSystem crashParticles;  // The burst to play when the car crashes

    private bool wasPlaying = true;        // Whether the run was in progress last frame

    void Update()
    {
        if (GameManager.Instance == null) return;

        bool playing = GameManager.Instance.IsPlaying;

        // The moment the run stops being "playing", the car has crashed
        if (wasPlaying && !playing && crashParticles != null)
            crashParticles.Play();

        wasPlaying = playing;
    }
}