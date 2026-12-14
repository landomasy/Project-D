using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Marma.EpicOrchestral
{
    /// <summary>
    /// Dynamic 5-ring interactive 2D Proximity Arena radar matching the Giga Interactive Music Pack studio.
    /// Supports click/drag positioning and a smooth multi-stage Auto-Approach patrol with dwell plateaus in every ring.
    /// </summary>
    public sealed class EpicOrchestralRadarWidget : MonoBehaviour, IPointerDownHandler, IDragHandler
    {
        public event Action<float, int> ProximityChanged;

        private RectTransform area;
        private Image bgImage;
        private RectTransform playerDot;
        private Image playerDotImage;
        private Image enemyPulseImage;
        private Text readoutText;
        private Texture2D radarTex;
        private Texture2D dotTex;
        private Sprite radarSprite;
        private Sprite dotSprite;

        private string[] tierLabels = EpicOrchestralPlayer.StateDisplayNames;
        private Vector2 normalizedPos = new Vector2(0.84f, -0.28f);
        private bool autoDemo;
        private float autoPhase;
        private int lastTier = -1;

        public float AutoCycleSeconds { get; set; } = 96f;
        public float SpeedMultiplier { get; set; } = 1f;
        public float MaxMeters { get; set; } = 50f;
        public int TierCount => Math.Max(2, tierLabels.Length);
        public int CurrentTier => lastTier;

        public bool AutoDemo
        {
            get => autoDemo;
            set
            {
                autoDemo = value;
                if (autoDemo) autoPhase = 0f;
            }
        }

        public static Color TierColor(int index, int count)
        {
            if (count <= 1) return new Color(0.20f, 0.88f, 0.98f, 1f);
            float t = (float)index / (count - 1);
            // Smooth visual progression: Emerald/Cyan (calm) -> Gold/Amber (tension) -> Orange -> Crimson (peak)
            if (t < 0.35f) return Color.Lerp(new Color(0.18f, 0.86f, 0.68f, 1f), new Color(0.32f, 0.82f, 0.96f, 1f), t / 0.35f);
            if (t < 0.70f) return Color.Lerp(new Color(0.95f, 0.80f, 0.24f, 1f), new Color(0.98f, 0.56f, 0.18f, 1f), (t - 0.35f) / 0.35f);
            return Color.Lerp(new Color(0.98f, 0.50f, 0.18f, 1f), new Color(0.96f, 0.25f, 0.34f, 1f), (t - 0.70f) / 0.30f);
        }

        public static EpicOrchestralRadarWidget Build(Transform parent, Font font)
        {
            var rootGo = new GameObject("ProximityRadar", typeof(RectTransform), typeof(Image));
            rootGo.transform.SetParent(parent, false);
            var rootRect = rootGo.GetComponent<RectTransform>();
            rootRect.sizeDelta = new Vector2(212, 212);

            var bg = rootGo.GetComponent<Image>();
            bg.color = Color.white;

            var widget = rootGo.AddComponent<EpicOrchestralRadarWidget>();
            widget.area = rootRect;
            widget.bgImage = bg;
            widget.GenerateDotSprite();
            widget.RebuildRadarTexture();

            // Enemy pulsing aura at center
            var pulseGo = new GameObject("EnemyPulse", typeof(RectTransform), typeof(Image));
            pulseGo.transform.SetParent(rootRect, false);
            var pulseRect = pulseGo.GetComponent<RectTransform>();
            pulseRect.anchorMin = pulseRect.anchorMax = new Vector2(0.5f, 0.5f);
            pulseRect.sizeDelta = new Vector2(34, 34);
            widget.enemyPulseImage = pulseGo.GetComponent<Image>();
            widget.enemyPulseImage.sprite = widget.dotSprite;
            widget.enemyPulseImage.color = new Color(0.95f, 0.25f, 0.30f, 0.28f);
            widget.enemyPulseImage.raycastTarget = false;

            // Enemy core marker
            var enemyGo = new GameObject("EnemyDot", typeof(RectTransform), typeof(Image));
            enemyGo.transform.SetParent(rootRect, false);
            var enemyRect = enemyGo.GetComponent<RectTransform>();
            enemyRect.anchorMin = enemyRect.anchorMax = new Vector2(0.5f, 0.5f);
            enemyRect.sizeDelta = new Vector2(13, 13);
            var enemyImg = enemyGo.GetComponent<Image>();
            enemyImg.sprite = widget.dotSprite;
            enemyImg.color = new Color(0.98f, 0.28f, 0.32f, 1f);
            enemyImg.raycastTarget = false;

            // Player draggable token
            var playerGo = new GameObject("PlayerDot", typeof(RectTransform), typeof(Image));
            playerGo.transform.SetParent(rootRect, false);
            widget.playerDot = playerGo.GetComponent<RectTransform>();
            widget.playerDot.anchorMin = widget.playerDot.anchorMax = new Vector2(0.5f, 0.5f);
            widget.playerDot.sizeDelta = new Vector2(18, 18);
            widget.playerDotImage = playerGo.GetComponent<Image>();
            widget.playerDotImage.sprite = widget.dotSprite;
            widget.playerDotImage.color = new Color(0.20f, 0.88f, 0.98f, 1f);
            widget.playerDotImage.raycastTarget = false;

            // Distance & tier readout
            var labelGo = new GameObject("Readout", typeof(RectTransform), typeof(Text));
            labelGo.transform.SetParent(rootRect, false);
            var labelRect = labelGo.GetComponent<RectTransform>();
            labelRect.anchorMin = new Vector2(0f, 0f);
            labelRect.anchorMax = new Vector2(1f, 0f);
            labelRect.pivot = new Vector2(0.5f, 0f);
            labelRect.offsetMin = new Vector2(4, 2);
            labelRect.offsetMax = new Vector2(-4, 36);
            widget.readoutText = labelGo.GetComponent<Text>();
            widget.readoutText.font = font;
            widget.readoutText.fontSize = 17;
            widget.readoutText.resizeTextForBestFit = true;
            widget.readoutText.resizeTextMinSize = 12;
            widget.readoutText.resizeTextMaxSize = 17;
            widget.readoutText.fontStyle = FontStyle.Bold;
            widget.readoutText.alignment = TextAnchor.MiddleCenter;
            widget.readoutText.color = new Color(0.90f, 0.94f, 0.98f, 0.98f);
            widget.readoutText.raycastTarget = false;

            widget.ResetToCalm();
            return widget;
        }

        public void ConfigureTiers(string[] labels)
        {
            if (labels == null || labels.Length < 2)
                labels = EpicOrchestralPlayer.StateDisplayNames;
            bool countChanged = tierLabels.Length != labels.Length;
            tierLabels = labels;
            if (countChanged || radarSprite == null) RebuildRadarTexture();
            ResetToCalm();
        }

        public void SetTierVisually(int tier, bool notify = false)
        {
            autoDemo = false;
            int clamped = Mathf.Clamp(tier, 0, TierCount - 1);
            float r = TierCenterRadius(clamped, TierCount);
            normalizedPos = new Vector2(r * 0.92f, -r * 0.39f);
            RefreshPosition(notify);
        }

        public void ResetToCalm()
        {
            autoDemo = false;
            autoPhase = 0f;
            float outerCenter = TierCenterRadius(0, TierCount);
            normalizedPos = new Vector2(outerCenter * 0.94f, -outerCenter * 0.34f);
            lastTier = -1;
            RefreshPosition(notify: false);
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            autoDemo = false;
            UpdateFromPointer(eventData);
        }

        public void OnDrag(PointerEventData eventData)
        {
            autoDemo = false;
            UpdateFromPointer(eventData);
        }

        private void Update()
        {
            if (enemyPulseImage != null)
            {
                float s = 1f + 0.35f * Mathf.Sin(Time.unscaledTime * 3.2f);
                enemyPulseImage.rectTransform.localScale = new Vector3(s, s, 1f);
            }
            if (!autoDemo) return;

            float cycle = Mathf.Max(20f, AutoCycleSeconds) / Mathf.Max(0.25f, SpeedMultiplier);
            autoPhase = (autoPhase + Time.unscaledDeltaTime / cycle) % 1f;

            float radius = EvaluateDynamicPatrolRadius(autoPhase, TierCount);
            float angle = autoPhase * Mathf.PI * 1.4f - 0.55f;
            normalizedPos = new Vector2(Mathf.Cos(angle) * radius, Mathf.Sin(angle) * radius);
            RefreshPosition(notify: true);
        }

        private static float EvaluateDynamicPatrolRadius(float t, int tiers)
        {
            int steps = Math.Max(2, (tiers - 1) * 2);
            float scaled = t * steps;
            int seg = Mathf.Clamp(Mathf.FloorToInt(scaled), 0, steps - 1);
            float local = scaled - seg;

            int fromTier = seg < tiers ? seg : (steps - seg);
            int nextSeg = (seg + 1) % steps;
            int toTier = nextSeg < tiers ? nextSeg : (steps - nextSeg);

            float rFrom = TierCenterRadius(fromTier, tiers);
            float rTo = TierCenterRadius(toTier, tiers);

            const float dwellFraction = 0.68f;
            if (local <= dwellFraction) return rFrom;
            float u = (local - dwellFraction) / (1f - dwellFraction);
            float eased = u * u * (3f - 2f * u);
            return Mathf.Lerp(rFrom, rTo, eased);
        }

        private static float TierCenterRadius(int tier, int count)
        {
            float outer = 1f - (float)tier / count;
            float inner = 1f - (float)(tier + 1) / count;
            return (outer + inner) * 0.5f;
        }

        private static int RadiusToTier(float normDist, int count)
        {
            float inv = 1f - Mathf.Clamp01(normDist);
            return Mathf.Clamp(Mathf.FloorToInt(inv * count), 0, count - 1);
        }

        private void UpdateFromPointer(PointerEventData eventData)
        {
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(area, eventData.position, eventData.pressEventCamera, out var local))
                return;
            float radius = Mathf.Max(1f, Mathf.Min(area.rect.width, area.rect.height) * 0.44f);
            Vector2 norm = local / radius;
            if (norm.sqrMagnitude > 1f) norm.Normalize();
            normalizedPos = norm;
            RefreshPosition(notify: true);
        }

        private void RefreshPosition(bool notify)
        {
            float radius = Mathf.Max(40f, Mathf.Min(area.rect.width > 0 ? area.rect.width : 212f,
                                                    area.rect.height > 0 ? area.rect.height : 212f) * 0.44f);
            if (playerDot != null) playerDot.anchoredPosition = normalizedPos * radius;

            float normDist = Mathf.Clamp01(normalizedPos.magnitude);
            float meters = normDist * MaxMeters;
            int count = TierCount;
            int tier = RadiusToTier(normDist, count);
            Color tierCol = TierColor(tier, count);

            if (playerDotImage != null) playerDotImage.color = tierCol;
            if (readoutText != null)
            {
                string label = tier < tierLabels.Length ? tierLabels[tier] : $"Tier {tier + 1}";
                readoutText.text = $"{meters:F1} m  •  [{tier + 1}/{count}] {label}";
            }

            if (notify && tier != lastTier)
            {
                lastTier = tier;
                ProximityChanged?.Invoke(meters, tier);
            }
            else if (!notify)
            {
                lastTier = tier;
            }
        }

        private void RebuildRadarTexture()
        {
            if (radarSprite != null) Destroy(radarSprite);
            if (radarTex != null) Destroy(radarTex);

            const int size = 256;
            int count = TierCount;
            radarTex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color[size * size];
            float half = size * 0.5f;
            Color bg = new Color(0.060f, 0.080f, 0.120f, 0.96f);
            Color grid = new Color(0.40f, 0.55f, 0.72f, 0.14f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - half + 0.5f) / (half * 0.92f);
                    float dy = (y - half + 0.5f) / (half * 0.92f);
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    Color c = Color.clear;
                    if (r <= 1.0f)
                    {
                        c = bg;
                        int tier = RadiusToTier(r, count);
                        Color tc = TierColor(tier, count);
                        float tintStrength = 0.08f + 0.18f * ((float)tier / Math.Max(1, count - 1));
                        c = Color.Lerp(c, new Color(tc.r * 0.55f, tc.g * 0.55f, tc.b * 0.55f, 1f), tintStrength);

                        if (Mathf.Abs(dx) < 0.011f || Mathf.Abs(dy) < 0.011f)
                            c = Color.Lerp(c, grid, grid.a);

                        for (int k = 0; k < count; k++)
                        {
                            float boundary = 1f - (float)k / count;
                            if (k == 0) boundary = 0.988f;
                            if (Mathf.Abs(r - boundary) < 0.014f)
                            {
                                Color ringCol = TierColor(k, count);
                                c = Color.Lerp(c, ringCol, 0.82f);
                            }
                        }

                        float edge = Mathf.Clamp01((1.0f - r) * 36f);
                        c.a *= edge;
                    }
                    pixels[y * size + x] = c;
                }
            }
            radarTex.SetPixels(pixels);
            radarTex.Apply(false, true);
            radarSprite = Sprite.Create(radarTex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
            if (bgImage != null) bgImage.sprite = radarSprite;
        }

        private void GenerateDotSprite()
        {
            const int dSize = 64;
            dotTex = new Texture2D(dSize, dSize, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var dPixels = new Color[dSize * dSize];
            float dh = dSize * 0.5f;
            for (int y = 0; y < dSize; y++)
            {
                for (int x = 0; x < dSize; x++)
                {
                    float dx = (x - dh + 0.5f) / (dh - 2f);
                    float dy = (y - dh + 0.5f) / (dh - 2f);
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float alpha = Mathf.Clamp01((1f - r) * 14f);
                    dPixels[y * dSize + x] = new Color(1f, 1f, 1f, alpha);
                }
            }
            dotTex.SetPixels(dPixels);
            dotTex.Apply(false, true);
            dotSprite = Sprite.Create(dotTex, new Rect(0, 0, dSize, dSize), new Vector2(0.5f, 0.5f));
        }

        private void OnDestroy()
        {
            if (radarSprite != null) Destroy(radarSprite);
            if (dotSprite != null) Destroy(dotSprite);
            if (radarTex != null) Destroy(radarTex);
            if (dotTex != null) Destroy(dotTex);
        }
    }
}
