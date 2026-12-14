/*
 * AI-Generated Code Citation
 * Model: Claude (Anthropic), Claude Sonnet 5.5
 * Date Generated: December 13, 2026
 * Prompt: "Write a script that applies the player's saved car color to the car's renderers
 *          in a Unity game."
 * Revision (December 13, 2026): Uses material.color so it works with both the Standard and URP Lit
 *          shaders, skips empty array slots, and logs how many renderers were tinted.
 */

using UnityEngine;

public class CarAppearance : MonoBehaviour
{
    public Renderer[] bodyRenderers;  // The meshes to tint; if none are assigned, the car's mesh children are used

    void Start()
    {
        Color color = CarColors.GetColor();
        int tinted = 0;

        // First try the renderers assigned in the Inspector (skipping any empty slots)
        if (bodyRenderers != null)
        {
            foreach (Renderer r in bodyRenderers)
            {
                if (r == null) continue;
                r.material.color = color; // Works with both the Standard and URP Lit shaders
                tinted++;
            }
        }

        // If nothing was assigned, fall back to every mesh on the car (particle effects are not meshes, so they are left alone)
        if (tinted == 0)
        {
            foreach (MeshRenderer r in GetComponentsInChildren<MeshRenderer>())
            {
                r.material.color = color;
                tinted++;
            }
        }

        Debug.Log("CarAppearance: tinted " + tinted + " renderer(s) with " + color);
    }
}