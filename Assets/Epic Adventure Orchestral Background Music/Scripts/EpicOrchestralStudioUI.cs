using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Marma.EpicOrchestral
{
    /// <summary>
    /// Modern, render-pipeline-agnostic (Built-in / URP / HDRP) Adaptive Audio Studio test interface
    /// for Epic Adventure Orchestral Background Music, matching the Giga Interactive Music Pack Studio UI.
    /// Includes direct buttons to the full Giga Interactive Music Pack on Unity Asset Store and its live
    /// online interactive WebGL showcase on Cloudflare Pages.
    /// </summary>
    public sealed class EpicOrchestralStudioUI : MonoBehaviour
    {
        public const string DefaultGigaAssetStoreUrl = "https://assetstore.unity.com/packages/package/77992";
        public const string DefaultCloudflareDemoUrl = "https://giga-interactive-music-pack.pages.dev";

        [Header("Player & Presentation")]
        public EpicOrchestralPlayer player;
        public Font uiFont;
        public Texture2D heroArtwork;

        [Header("Giga Interactive Music Pack Links")]
        public string gigaAssetStoreUrl = DefaultGigaAssetStoreUrl;
        public string cloudflareDemoUrl = DefaultCloudflareDemoUrl;

        /// <summary>
        /// Registered automatically by <c>EpicOrchestralPrefabFactory</c> in the Unity Editor so the
        /// Studio console can generate self-contained 3D Trigger, 2D Trigger, Proximity Rings, and
        /// Auto-Start Player prefabs with zero UnityEditor dependency at runtime.
        /// </summary>
        public static Func<string, EpicOrchestralPlayer, EpicMusicState, int, string> EditorIntegrationHook;

        private readonly List<string> messages = new List<string>();
#if !UNITY_WEBGL || UNITY_EDITOR
        private readonly float[] spectrumBuffer = new float[64];
#endif
        private readonly float[] spectrumSmoothed = new float[24];

        private EpicMusicState selectedState = EpicMusicState.ExplorationSoft;
        private int tempoIndex = 1;
        private bool showingInfoTab;

        // Automated journey scenario runner
        private bool journeyActive;
        private int journeyStepIndex;
        private double journeyNextStepDsp;
        private static readonly (string Label, EpicMusicState State, bool Melody, bool Finale, double DwellSeconds)[] JourneySteps =
        {
            ("Exploration Soft (with Intro)", EpicMusicState.ExplorationSoft, false, false, 18.0),
            ("Exploration Loud", EpicMusicState.ExplorationLoud, false, false, 14.0),
            ("Battle 1 + Melody Layer", EpicMusicState.Battle1, true, false, 16.0),
            ("Battle 2 (Escalation)", EpicMusicState.Battle2, false, false, 14.0),
            ("Battle 3 (Climax)", EpicMusicState.Battle3, false, false, 18.0),
            ("Grand Finale", EpicMusicState.Battle3, false, true, 12.0),
        };

        // Optional Legacy audio.cs A/B comparison host
        private GameObject legacyHost;
        private Marma.EpicOrchestral.Legacy.audio legacyComponent;

        // uGUI references
        private Canvas uiCanvas;
        private Font resolvedFont;
        private RectTransform centerScrollContent;
        private RawImage ambientBackdropImage;
        private RawImage heroArtImage;
        private RectTransform heroArtRect;
        private Texture2D heroScrimTex;
        private Text statusBadgeText;
        private Image statusBadgeBg;
        private Text headerSubText;
        private Text stateReadoutText;
        private Text countdownText;
        private Text traceText;
        private ScrollRect traceScroll;
        private GameObject traceScrollObject;
        private GameObject infoScrollObject;
        private RectTransform infoContent;
        private ScrollRect infoScroll;
        private Text infoContextSummaryText;
        private Image traceTabBg;
        private Image infoTabBg;
        private GameObject scenarioPanel;
        private Text journeyButtonLabel;
        private InputField snippetOutputField;
        private GameObject snippetBoxObject;
        private Text integrationStatusText;

        private EpicOrchestralRadarWidget radarWidget;
        private Text autoRadarButtonLabel;
        private Text radarPaceLabel;
        private float radarSpeedMult = 1f;
        private readonly List<(Image Bg, float Mult)> radarSpeedButtons = new List<(Image, float)>();
        private readonly List<(Image Bg, int Tier)> radarTierPills = new List<(Image, int)>();

        private readonly List<Image> spectrumBars = new List<Image>();
        private readonly List<(Image Bg, EpicMusicState State)> sectionNavButtons = new List<(Image, EpicMusicState)>();
        private readonly List<(Image Bg, EpicMusicState State)> stateButtons = new List<(Image, EpicMusicState)>();
        private readonly List<(Image Bg, int Value)> tempoButtons = new List<(Image, int)>();

        private Image melodyToggleBg;
        private Text melodyToggleLabel;
        private Image introToggleBg;
        private Text introToggleLabel;
        private Image keysToggleBg;
        private Text keysToggleLabel;
        private readonly List<(Image Bg, Text Label, EpicAudioFormat Format)> formatButtons =
            new List<(Image, Text, EpicAudioFormat)>();
        private readonly List<Slider> mixerSliders = new List<Slider>();

        // Dark Studio Palette (exact match to Giga Interactive Music Pack's MusicAudition.cs)
        private static readonly Color ColBg = new Color(0.055f, 0.070f, 0.105f, 1f);
        private static readonly Color ColPanel = new Color(0.095f, 0.120f, 0.175f, 0.96f);
        private static readonly Color ColCard = new Color(0.130f, 0.165f, 0.235f, 0.96f);
        private static readonly Color ColAccent = new Color(0.18f, 0.78f, 0.94f, 1f);
        private static readonly Color ColAccentDim = new Color(0.13f, 0.44f, 0.58f, 1f);
        private static readonly Color ColSuccess = new Color(0.16f, 0.78f, 0.52f, 1f);
        private static readonly Color ColWarn = new Color(0.95f, 0.72f, 0.20f, 1f);
        private static readonly Color ColDanger = new Color(0.88f, 0.28f, 0.34f, 1f);
        private static readonly Color ColButton = new Color(0.18f, 0.22f, 0.31f, 1f);
        private static readonly Color ColText = new Color(0.93f, 0.95f, 0.98f, 1f);
        private static readonly Color ColMuted = new Color(0.64f, 0.72f, 0.82f, 1f);
        private static readonly Color ColGoldCta = new Color(0.82f, 0.56f, 0.14f, 1f);

        private static readonly (EpicMusicState State, string Subtitle)[] SectionMeta =
        {
            (EpicMusicState.ExplorationSoft, "16 bars (8A + 8B)  •  4-bar intro"),
            (EpicMusicState.ExplorationLoud, "16 bars (8A + 8B)  •  tense swells"),
            (EpicMusicState.Battle1, "8 bars (2+2+2+2)  •  +Melody layer"),
            (EpicMusicState.Battle2, "8 bars (2+2+2+2)  •  high energy"),
            (EpicMusicState.Battle3, "16 bars (A-A-B-C-A-A-A-D)  •  Finale"),
        };

        private void OnEnable()
        {
            if (player == null) player = GetComponent<EpicOrchestralPlayer>() ?? EpicOrchestralPlayer.EnsureInstance();
            player.Decision += Receive;
            player.StateChanged += HandlePlayerStateChanged;

            EnsureEventSystem();
            BuildModernUi();
            RefreshAllUi();
        }

        private void OnDisable()
        {
            if (player != null)
            {
                player.Decision -= Receive;
                player.StateChanged -= HandlePlayerStateChanged;
            }
            RemoveLegacy();
            if (uiCanvas != null)
            {
                Destroy(uiCanvas.gameObject);
                uiCanvas = null;
            }
            if (heroScrimTex != null)
            {
                Destroy(heroScrimTex);
                heroScrimTex = null;
            }
        }

        private void Update()
        {
            if (uiCanvas == null) return;
            UpdateJourneyRunner();
            UpdateSpectrumVisualizer();
            RefreshLiveIndicators();
        }

        // =========================================================================
        // ACTIONS & EVENT HANDLERS
        // =========================================================================

        private void HandlePlayerStateChanged(EpicMusicState next)
        {
            selectedState = next;
            RefreshLiveIndicators();
            RefreshIntegrationInfoContext();
        }

        private void Receive(string line)
        {
            messages.Add(line);
            if (messages.Count > 140) messages.RemoveAt(0);
            RefreshTraceView();
        }

        private void StopRadarAutoDemo()
        {
            if (radarWidget == null || !radarWidget.AutoDemo) return;
            radarWidget.AutoDemo = false;
            if (autoRadarButtonLabel != null) autoRadarButtonLabel.text = "▶ Auto-Approach Demo";
        }

        private void StartPlayback()
        {
            StopJourney(silent: true);
            StopRadarAutoDemo();
            RemoveLegacy();
            messages.Clear();
            player.Play(selectedState);
            if (tempoIndex != 1) player.SetTempoModifier(tempoIndex);
            RefreshLiveIndicators();
            RefreshTraceView();
            RefreshIntegrationInfoContext();
        }

        private void SelectState(EpicMusicState state)
        {
            StopJourney(silent: true);
            StopRadarAutoDemo();
            selectedState = state;

            if (legacyComponent != null)
            {
                ApplyLegacyState(state);
                RefreshLiveIndicators();
                return;
            }

            if (player.IsPlaying) player.RequestState(state);
            if (radarWidget != null)
                radarWidget.SetTierVisually((int)state, notify: false);

            RefreshLiveIndicators();
            RefreshIntegrationInfoContext();
        }

        private void HandleRadarProximity(float meters, int tier)
        {
            if (player == null || legacyComponent != null) return;
            if (radarWidget != null && radarWidget.AutoDemo && player.IsStopping) return;
            StopJourney(silent: true);
            var target = (EpicMusicState)Mathf.Clamp(tier, 0, 4);
            selectedState = target;
            if (!player.IsPlaying) player.Play(target);
            else player.RequestState(target);
            RefreshLiveIndicators();
            RefreshIntegrationInfoContext();
        }

        private void TriggerGrandFinale()
        {
            StopJourney(silent: true);
            StopRadarAutoDemo();
            if (legacyComponent != null)
            {
                legacyComponent.battle_final = true;
                legacyComponent.battle3 = false;
                Receive("[Legacy audio.cs] Armed battle_final (triggers from Battle 3 at bar 8/16)");
                return;
            }
            player.PlayFinale();
            RefreshLiveIndicators();
        }

        private void TriggerStopWithEnding()
        {
            StopJourney(silent: true);
            StopRadarAutoDemo();
            if (legacyComponent != null)
            {
                RemoveLegacy();
                Receive("Stopped Legacy audio.cs comparison.");
                RefreshLiveIndicators();
                return;
            }
            player.StopWithEnding();
            RefreshLiveIndicators();
        }

        private void TriggerFadeOut()
        {
            StopJourney(silent: true);
            StopRadarAutoDemo();
            RemoveLegacy();
            player.FadeOut();
            RefreshLiveIndicators();
        }

        private void StartCompareLegacy()
        {
            StopJourney(silent: true);
            StopRadarAutoDemo();
            player.StopImmediately();
            RemoveLegacy();
            messages.Clear();

            legacyHost = new GameObject("Legacy_audio_cs_Comparison");
            legacyHost.transform.SetParent(transform, false);
            legacyComponent = legacyHost.AddComponent<Marma.EpicOrchestral.Legacy.audio>();
            ApplyLegacyState(selectedState);

            Receive("↔ Legacy A/B: Running original Unity 5 `audio.cs` script.");
            Receive("Tip: Click states or press Z/E/R/T/Y/U/F/M/L to compare against the streamlined player.");
            RefreshLiveIndicators();
        }

        private void ApplyLegacyState(EpicMusicState state)
        {
            if (legacyComponent == null) return;
            legacyComponent.intro = false;
            legacyComponent.exploration_soft = state == EpicMusicState.ExplorationSoft;
            legacyComponent.exploration_loud = state == EpicMusicState.ExplorationLoud;
            legacyComponent.battle1 = state == EpicMusicState.Battle1;
            legacyComponent.battle2 = state == EpicMusicState.Battle2;
            legacyComponent.battle3 = state == EpicMusicState.Battle3;
            legacyComponent.battle_final = false;
            legacyComponent.melody = player.battle1MelodyEnabled && state == EpicMusicState.Battle1;
            Receive($"[Legacy audio.cs] Requested {EpicOrchestralPlayer.FormatState(state)}");
        }

        private void RemoveLegacy()
        {
            if (legacyHost != null)
            {
                Destroy(legacyHost);
                legacyHost = null;
                legacyComponent = null;
            }
        }

        private void ToggleFullJourney()
        {
            if (journeyActive)
            {
                StopJourney(silent: false);
                return;
            }

            RemoveLegacy();
            if (radarWidget != null)
            {
                radarWidget.AutoDemo = false;
                if (autoRadarButtonLabel != null) autoRadarButtonLabel.text = "▶ Auto-Approach Demo";
            }

            messages.Clear();
            journeyActive = true;
            journeyStepIndex = 0;
            if (journeyButtonLabel != null) journeyButtonLabel.text = "■ Stop Journey";

            var first = JourneySteps[0];
            selectedState = first.State;
            player.SetMelodyEnabled(first.Melody);
            player.playIntroOnStart = true;
            player.Play(first.State);
            if (radarWidget != null) radarWidget.SetTierVisually((int)first.State, notify: false);
            journeyNextStepDsp = AudioSettings.dspTime + first.DwellSeconds;
            Receive($"▶ Full Journey started — Step 1/{JourneySteps.Length}: {first.Label}");
            RefreshToggleButtons();
            RefreshLiveIndicators();
        }

        private void StopJourney(bool silent)
        {
            if (!journeyActive) return;
            journeyActive = false;
            if (journeyButtonLabel != null) journeyButtonLabel.text = "▶ Play Full Journey";
            if (!silent) Receive("■ Automated Journey paused.");
        }

        private void UpdateJourneyRunner()
        {
            if (!journeyActive) return;
            if (!player.IsPlaying)
            {
                journeyActive = false;
                if (journeyButtonLabel != null) journeyButtonLabel.text = "▶ Play Full Journey";
                return;
            }

            if (AudioSettings.dspTime < journeyNextStepDsp) return;
            journeyStepIndex++;
            if (journeyStepIndex >= JourneySteps.Length)
            {
                journeyActive = false;
                if (journeyButtonLabel != null) journeyButtonLabel.text = "▶ Play Full Journey";
                return;
            }

            var step = JourneySteps[journeyStepIndex];
            Receive($"▶ Journey Step {journeyStepIndex + 1}/{JourneySteps.Length}: {step.Label}");
            if (step.Finale)
            {
                player.PlayFinale();
            }
            else
            {
                selectedState = step.State;
                player.SetMelodyEnabled(step.Melody);
                player.RequestState(step.State);
                if (radarWidget != null) radarWidget.SetTierVisually((int)step.State, notify: false);
            }
            journeyNextStepDsp = AudioSettings.dspTime + step.DwellSeconds;
            RefreshToggleButtons();
            RefreshLiveIndicators();
        }

        private void OpenExternalLink(string url, string label)
        {
            if (string.IsNullOrWhiteSpace(url)) return;
            Application.OpenURL(url);
            Receive($"↗ Opened {label}: {url}");
        }

        private void HandleCopyCodeSnippet()
        {
            string code = BuildCSharpSnippet();
            GUIUtility.systemCopyBuffer = code;
            if (snippetOutputField != null && snippetBoxObject != null)
            {
                snippetOutputField.text = code;
                snippetBoxObject.SetActive(true);
                if (centerScrollContent != null) LayoutRebuilder.ForceRebuildLayoutImmediate(centerScrollContent);
            }
            if (integrationStatusText != null)
                integrationStatusText.text = "Copied C# snippet to clipboard (also shown below for inspection / Ctrl+C).";
            Receive("Generated C# integration snippet.");
        }

        private void InvokeEditorGenerator(string action)
        {
            if (EditorIntegrationHook == null || player == null) return;
            string result = EditorIntegrationHook(action, player, selectedState, tempoIndex);
            if (integrationStatusText != null && !string.IsNullOrEmpty(result))
                integrationStatusText.text = result;
            if (!string.IsNullOrEmpty(result)) Receive(result);
        }

        private string BuildCSharpSnippet()
        {
            var inv = CultureInfo.InvariantCulture;
            var sb = new StringBuilder();
            string stateEnum = $"EpicMusicState.{selectedState}";

            sb.AppendLine($"// Epic Adventure Orchestral — {EpicOrchestralPlayer.FormatState(selectedState)}");
            sb.AppendLine("// Paste inside any if (...) condition, trigger, boss phase, or UI event:");
            sb.AppendLine("// • Already playing? Seamlessly transitions on the next musical bar boundary.");
            sb.AppendLine("// • Stopped? Automatically finds/creates EpicOrchestralPlayer and starts cleanly.");

            var args = new List<string> { stateEnum };
            if (selectedState == EpicMusicState.Battle1 || player.battle1MelodyEnabled)
                args.Add($"melody: {(player.battle1MelodyEnabled ? "true" : "false")}");
            if (tempoIndex != 1)
                args.Add($"tempo: {tempoIndex}");
            if (!player.playIntroOnStart)
                args.Add("withIntro: false");
            if (player.ActiveAudioFormat == EpicAudioFormat.Ogg)
                args.Add("format: EpicAudioFormat.Ogg");

            sb.AppendLine($"EpicOrchestralPlayer.TransitionTo({string.Join(", ", args)});");

            bool anyTrim = Mathf.Abs(player.MasterVolumeDb) > 0.05f ||
                           Mathf.Abs(player.ExplorationVolumeDb) > 0.05f ||
                           Mathf.Abs(player.BattleVolumeDb) > 0.05f ||
                           Mathf.Abs(player.MelodyVolumeDb) > 0.05f ||
                           Mathf.Abs(player.TransitionVolumeDb) > 0.05f;
            if (anyTrim)
            {
                sb.AppendLine("var music = EpicOrchestralPlayer.EnsureInstance();");
                if (Mathf.Abs(player.MasterVolumeDb) > 0.05f)
                    sb.AppendLine(string.Format(inv, "music.MasterVolumeDb = {0:F1}f;", player.MasterVolumeDb));
                if (Mathf.Abs(player.ExplorationVolumeDb) > 0.05f)
                    sb.AppendLine(string.Format(inv, "music.ExplorationVolumeDb = {0:F1}f;", player.ExplorationVolumeDb));
                if (Mathf.Abs(player.BattleVolumeDb) > 0.05f)
                    sb.AppendLine(string.Format(inv, "music.BattleVolumeDb = {0:F1}f;", player.BattleVolumeDb));
                if (Mathf.Abs(player.MelodyVolumeDb) > 0.05f)
                    sb.AppendLine(string.Format(inv, "music.MelodyVolumeDb = {0:F1}f;", player.MelodyVolumeDb));
                if (Mathf.Abs(player.TransitionVolumeDb) > 0.05f)
                    sb.AppendLine(string.Format(inv, "music.TransitionVolumeDb = {0:F1}f;", player.TransitionVolumeDb));
            }

            sb.AppendLine("// Endings & Finale:");
            sb.AppendLine("// EpicOrchestralPlayer.TriggerFinale();         // Plays battle_final (6-bar Grand Finale)");
            sb.AppendLine("// EpicOrchestralPlayer.StopMusicWithEnding();   // Plays section ending cadence");
            sb.AppendLine("// EpicOrchestralPlayer.FadeOutMusic(1.5f);      // Smooth fade out");
            return sb.ToString().TrimEnd();
        }

        // =========================================================================
        // MODERN uGUI STUDIO BUILDER (Pipeline-Agnostic, 4K Crisp, Input-Safe)
        // =========================================================================

        private static void EnsureEventSystem()
        {
            if (EventSystem.current != null) return;
            var esGo = new GameObject("EpicOrchestralEventSystem", typeof(EventSystem));
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
            var inputSysModule = Type.GetType("UnityEngine.InputSystem.UI.InputSystemUIInputModule, Unity.InputSystem");
            if (inputSysModule != null) esGo.AddComponent(inputSysModule);
            else esGo.AddComponent<StandaloneInputModule>();
#else
            esGo.AddComponent<StandaloneInputModule>();
#endif
        }

        private Font ResolveFont()
        {
            if (resolvedFont != null) return resolvedFont;
            if (uiFont != null) return resolvedFont = uiFont;
            resolvedFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (resolvedFont == null) resolvedFont = Resources.GetBuiltinResource<Font>("Arial.ttf");
            return resolvedFont;
        }

        private void BuildModernUi()
        {
            var font = ResolveFont();
            var canvasGo = new GameObject("EpicOrchestralStudioCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            uiCanvas = canvasGo.GetComponent<Canvas>();
            uiCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            uiCanvas.sortingOrder = 50;

            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1600, 900);
            scaler.matchWidthOrHeight = 0.5f;

            // Fullscreen dark studio backdrop + subtle atmospheric artwork tint
            var root = CreatePanel(canvasGo.transform, "StudioBackdrop", ColBg);
            Stretch(root);

            var ambientGo = new GameObject("AmbientArtBackdrop", typeof(RectTransform), typeof(RawImage), typeof(LayoutElement));
            ambientGo.transform.SetParent(root, false);
            Stretch(ambientGo.GetComponent<RectTransform>());
            ambientGo.GetComponent<LayoutElement>().ignoreLayout = true;
            ambientBackdropImage = ambientGo.GetComponent<RawImage>();
            ambientBackdropImage.color = new Color(1f, 1f, 1f, 0.12f);
            ambientBackdropImage.raycastTarget = false;
            ambientBackdropImage.enabled = false;

            var rootLayout = root.gameObject.AddComponent<VerticalLayoutGroup>();
            rootLayout.padding = new RectOffset(16, 16, 14, 14);
            rootLayout.spacing = 12;
            rootLayout.childControlWidth = true;
            rootLayout.childControlHeight = true;
            rootLayout.childForceExpandWidth = true;
            rootLayout.childForceExpandHeight = false;

            // --- HEADER BAR (fixed 88px height) ---
            var header = CreatePanel(root, "HeaderBar", ColPanel);
            AddLayoutElement(header, minH: 88, prefH: 88, flexW: 1, flexH: 0);
            var hLayout = header.gameObject.AddComponent<HorizontalLayoutGroup>();
            hLayout.padding = new RectOffset(18, 18, 10, 10);
            hLayout.spacing = 12;
            hLayout.childAlignment = TextAnchor.MiddleLeft;
            hLayout.childControlWidth = true;
            hLayout.childControlHeight = true;
            hLayout.childForceExpandWidth = false;
            hLayout.childForceExpandHeight = false;

            var titleBox = new GameObject("TitleBox", typeof(RectTransform), typeof(VerticalLayoutGroup)).GetComponent<RectTransform>();
            titleBox.SetParent(header, false);
            AddLayoutElement(titleBox, minW: 360, prefH: 68, flexW: 1, flexH: 0);
            var tbLayout = titleBox.GetComponent<VerticalLayoutGroup>();
            tbLayout.spacing = 4;
            tbLayout.childAlignment = TextAnchor.MiddleLeft;
            tbLayout.childControlWidth = true;
            tbLayout.childControlHeight = true;
            tbLayout.childForceExpandHeight = false;
            CreateText(titleBox, "EPIC ADVENTURE ORCHESTRAL  •  ADAPTIVE AUDIO STUDIO", 23, FontStyle.Bold, ColText);
            headerSubText = CreateText(titleBox, "150 BPM  •  4/4 Time  •  21 Seamless Orchestral Clips  •  Free Edition by Marma", 17, FontStyle.Normal, ColAccent);

            // Header Quick Links to Full Giga Pack (Unity Asset Store) & Online Test
            CreateButton(header, "🌐 TEST IT ONLINE", ColAccentDim,
                () => OpenExternalLink(cloudflareDemoUrl, "Giga Interactive Music Pack Online Demo"),
                minW: 195, minH: 46, flexW: 0);
            CreateButton(header, "★ Giga Pack (Unity Store)", ColGoldCta,
                () => OpenExternalLink(gigaAssetStoreUrl, "Giga Interactive Music Pack on Unity Asset Store"),
                minW: 215, minH: 46, flexW: 0);

            // Live 24-bar Spectrum Visualizer
            var specHolder = CreatePanel(header, "SpectrumBox", new Color(0.055f, 0.075f, 0.115f, 1f));
            AddLayoutElement(specHolder, minW: 190, prefW: 210, minH: 50, prefH: 50, flexW: 0, flexH: 0);
            var specLayout = specHolder.gameObject.AddComponent<HorizontalLayoutGroup>();
            specLayout.padding = new RectOffset(8, 8, 5, 5);
            specLayout.spacing = 3;
            specLayout.childAlignment = TextAnchor.LowerCenter;
            specLayout.childControlWidth = true;
            specLayout.childControlHeight = false;
            specLayout.childForceExpandWidth = true;
            specLayout.childForceExpandHeight = false;
            spectrumBars.Clear();
            for (int i = 0; i < spectrumSmoothed.Length; i++)
            {
                var barGo = new GameObject("Bar" + i, typeof(RectTransform), typeof(Image));
                barGo.transform.SetParent(specHolder, false);
                var barRect = barGo.GetComponent<RectTransform>();
                barRect.sizeDelta = new Vector2(6, 4);
                var img = barGo.GetComponent<Image>();
                img.color = ColAccent;
                spectrumBars.Add(img);
            }

            // Status Pill
            var badge = CreatePanel(header, "StatusBadge", ColButton);
            AddLayoutElement(badge, minW: 162, prefW: 170, minH: 44, prefH: 44, flexW: 0, flexH: 0);
            statusBadgeBg = badge.GetComponent<Image>();
            statusBadgeText = CreateText(badge, "■ STOPPED", 17, FontStyle.Bold, ColText, TextAnchor.MiddleCenter);
            Stretch(statusBadgeText.rectTransform);

            // --- MAIN 3-COLUMN BODY ---
            var body = new GameObject("Body", typeof(RectTransform), typeof(HorizontalLayoutGroup)).GetComponent<RectTransform>();
            body.SetParent(root, false);
            AddLayoutElement(body, minH: 400, flexW: 1, flexH: 1);
            var bodyLayout = body.GetComponent<HorizontalLayoutGroup>();
            bodyLayout.spacing = 12;
            bodyLayout.childControlWidth = true;
            bodyLayout.childControlHeight = true;
            bodyLayout.childForceExpandWidth = true;
            bodyLayout.childForceExpandHeight = true;

            // LEFT COLUMN: Musical Sections Map + Full Giga Pack Promo Card
            var leftCol = CreatePanel(body, "LibraryColumn", ColPanel);
            AddLayoutElement(leftCol, minW: 280, prefW: 305, flexW: 0.21f, flexH: 1);
            var leftLayout = leftCol.gameObject.AddComponent<VerticalLayoutGroup>();
            leftLayout.padding = new RectOffset(12, 12, 10, 10);
            leftLayout.spacing = 8;
            leftLayout.childControlWidth = true;
            leftLayout.childControlHeight = true;
            leftLayout.childForceExpandHeight = false;

            var secHeading = CreateText(leftCol, "MUSICAL SECTIONS", 18, FontStyle.Bold, ColAccent);
            AddLayoutElement(secHeading, minH: 26, prefH: 26, flexH: 0);

            var secScroll = CreateScrollList(leftCol, "SectionScroll", flexH: 1f);
            sectionNavButtons.Clear();
            foreach (var item in SectionMeta)
            {
                var captured = item.State;
                var btn = CreateSectionNavButton(secScroll, EpicOrchestralPlayer.FormatState(item.State), item.Subtitle, () => SelectState(captured));
                sectionNavButtons.Add((btn.GetComponent<Image>(), captured));
            }

            // Full Giga Interactive Music Pack Promo Card (Unity Asset Store + Cloudflare Online Test)
            var promoCard = CreatePanel(leftCol, "GigaPromoCard", new Color(0.11f, 0.16f, 0.25f, 0.98f));
            AddLayoutElement(promoCard, flexH: 0);
            var promoLayout = promoCard.gameObject.AddComponent<VerticalLayoutGroup>();
            promoLayout.padding = new RectOffset(12, 12, 12, 12);
            promoLayout.spacing = 7;
            promoLayout.childControlWidth = true;
            promoLayout.childControlHeight = true;
            promoLayout.childForceExpandHeight = false;

            CreateText(promoCard, "GIGA INTERACTIVE MUSIC PACK", 17, FontStyle.Bold, ColWarn);
            var promoBody = CreateText(promoCard,
                "Love this free adaptive score? Explore the complete flagship suite by Marma:\n" +
                "• 16 interactive music packs (85 cues)\n" +
                "• 25+ hours / 3,074 original audio assets\n" +
                "• 1-line C#, Presets, Triggers & Proximity Rings",
                15, FontStyle.Normal, ColText);
            promoBody.lineSpacing = 1.18f;

            CreateButton(promoCard, "★ Get Giga Pack on Unity Store", ColGoldCta,
                () => OpenExternalLink(gigaAssetStoreUrl, "Giga Interactive Music Pack on Unity Asset Store"),
                minH: 40, flexW: 1);
            CreateButton(promoCard, "🌐 TEST IT ONLINE", ColAccentDim,
                () => OpenExternalLink(cloudflareDemoUrl, "Giga Interactive Music Pack Online Demo"),
                minH: 40, flexW: 1);

            // CENTER COLUMN: Live Console + Proximity Radar + Mixer + Integration
            var centerCol = CreatePanel(body, "ConsoleColumn", ColPanel);
            AddLayoutElement(centerCol, minW: 520, prefW: 575, flexW: 0.46f, flexH: 1);
            var centerScroll = CreateScrollList(centerCol, "ConsoleScroll", flexH: 1f);
            Stretch(centerScroll.parent.parent as RectTransform);
            centerScrollContent = centerScroll;
            var centerLayout = centerScroll.GetComponent<VerticalLayoutGroup>();
            centerLayout.padding = new RectOffset(14, 14, 12, 14);
            centerLayout.spacing = 10;

            // Hero Artwork Banner
            var heroCard = CreatePanel(centerScroll, "HeroBanner", ColCard);
            AddLayoutElement(heroCard, minH: 162, prefH: 162, flexW: 1, flexH: 0);
            heroCard.gameObject.AddComponent<RectMask2D>();
            heroArtRect = heroCard;

            var heroRawGo = new GameObject("HeroArtwork", typeof(RectTransform), typeof(RawImage));
            heroRawGo.transform.SetParent(heroCard, false);
            Stretch(heroRawGo.GetComponent<RectTransform>());
            heroArtImage = heroRawGo.GetComponent<RawImage>();
            heroArtImage.color = Color.white;
            heroArtImage.raycastTarget = false;
            heroArtImage.enabled = false;

            var scrimGo = new GameObject("HeroScrim", typeof(RectTransform), typeof(RawImage));
            scrimGo.transform.SetParent(heroCard, false);
            Stretch(scrimGo.GetComponent<RectTransform>());
            var scrimImg = scrimGo.GetComponent<RawImage>();
            heroScrimTex = BuildVerticalScrimTexture();
            scrimImg.texture = heroScrimTex;
            scrimImg.color = Color.white;
            scrimImg.raycastTarget = false;

            var heroOverlay = new GameObject("HeroOverlay", typeof(RectTransform), typeof(VerticalLayoutGroup)).GetComponent<RectTransform>();
            heroOverlay.SetParent(heroCard, false);
            Stretch(heroOverlay);
            var hoLayout = heroOverlay.GetComponent<VerticalLayoutGroup>();
            hoLayout.padding = new RectOffset(14, 14, 10, 10);
            hoLayout.spacing = 4;
            hoLayout.childAlignment = TextAnchor.LowerLeft;
            hoLayout.childControlWidth = true;
            hoLayout.childControlHeight = true;
            hoLayout.childForceExpandHeight = false;

            var heroTitle = CreateText(heroOverlay, "Epic Adventure Orchestral  /  Dynamic Battle Suite", 26, FontStyle.Bold, ColText);
            AddLayoutElement(heroTitle, minH: 34, flexH: 0);
            var heroNotes = CreateText(heroOverlay,
                "Seamless overlapping reverb-tail orchestral engine: Exploration Soft & Loud, escalating Battle 1–3, Battle 1 Melody overlay, section endings, and a 6-bar Grand Finale.",
                17, FontStyle.Normal, new Color(0.90f, 0.94f, 0.99f, 0.98f));
            AddLayoutElement(heroNotes, flexH: 0);

            // Transport Bar
            var transportRow = CreateRow(centerScroll, "TransportRow", 6);
            AddLayoutElement(transportRow, minH: 44, prefH: 44, flexH: 0);
            CreateButton(transportRow, "▶ Play", ColSuccess, StartPlayback, minW: 86, minH: 44, flexW: 0.9f);
            CreateButton(transportRow, "★ Grand Finale", ColWarn, TriggerGrandFinale, minW: 126, minH: 44, flexW: 1.15f);
            CreateButton(transportRow, "■ Stop w/ Ending", ColButton, TriggerStopWithEnding, minW: 140, minH: 44, flexW: 1.25f);
            CreateButton(transportRow, "↘ Fade Out", ColDanger, TriggerFadeOut, minW: 102, minH: 44, flexW: 0.95f);
            CreateButton(transportRow, "↔ Legacy A/B", ColAccentDim, StartCompareLegacy, minW: 118, minH: 44, flexW: 1.05f);

            // Live State & Bar Readout
            var readoutRow = CreateRow(centerScroll, "ReadoutRow", 8);
            AddLayoutElement(readoutRow, minH: 28, prefH: 28, flexH: 0);
            stateReadoutText = CreateText(readoutRow, "Current: Stopped  |  Requested: Exploration Soft", 17, FontStyle.Bold, ColText, TextAnchor.MiddleLeft, flexW: 1);
            countdownText = CreateText(readoutRow, "", 16, FontStyle.Italic, ColWarn, TextAnchor.MiddleRight, minW: 180);

            // STATES / MOODS Card
            var stateCard = CreatePanel(centerScroll, "StateCard", ColCard);
            AddLayoutElement(stateCard, flexH: 0);
            var stLayout = stateCard.gameObject.AddComponent<VerticalLayoutGroup>();
            stLayout.padding = new RectOffset(10, 10, 10, 10);
            stLayout.spacing = 6;
            stLayout.childControlWidth = true;
            stLayout.childControlHeight = true;
            stLayout.childForceExpandHeight = false;
            CreateText(stateCard, "STATES / MOODS  (BAR-QUANTIZED TRANSITIONS)", 18, FontStyle.Bold, ColAccent);

            var stateRow1 = CreateRow(stateCard, "StateRow1", 6);
            AddLayoutElement(stateRow1, minH: 40, prefH: 40);
            var stateRow2 = CreateRow(stateCard, "StateRow2", 6);
            AddLayoutElement(stateRow2, minH: 40, prefH: 40);
            stateButtons.Clear();
            for (int i = 0; i < 5; i++)
            {
                var st = (EpicMusicState)i;
                var row = i < 2 ? stateRow1 : stateRow2;
                var btn = CreateButton(row, EpicOrchestralPlayer.FormatState(st), ColButton, () => SelectState(st), minH: 40, flexW: 1);
                stateButtons.Add((btn.GetComponent<Image>(), st));
            }

            // Tempo Row (pure varispeed pitch shift ±2 semitones, matching Giga Pack)
            var tempoRow = CreateRow(centerScroll, "TempoRow", 6);
            AddLayoutElement(tempoRow, minH: 40, prefH: 40, flexH: 0);
            CreateText(tempoRow, "Tempo:", 17, FontStyle.Bold, ColMuted, TextAnchor.MiddleLeft, minW: 112);
            tempoButtons.Clear();
            for (int i = 0; i < 3; i++)
            {
                int captured = i;
                var btn = CreateButton(tempoRow, EpicOrchestralPlayer.TempoLabels[i], i == 1 ? ColAccentDim : ColButton, () =>
                {
                    tempoIndex = captured;
                    player.SetTempoModifier(captured);
                    RefreshLiveIndicators();
                    RefreshIntegrationInfoContext();
                }, minH: 40, flexW: 1);
                tempoButtons.Add((btn.GetComponent<Image>(), captured));
            }

            // Audio Format Row (Uncompressed 16-bit PCM WAV vs Compact Vorbis OGG)
            var formatRow = CreateRow(centerScroll, "FormatRow", 6);
            AddLayoutElement(formatRow, minH: 40, prefH: 40, flexH: 0);
            CreateText(formatRow, "Format:", 17, FontStyle.Bold, ColMuted, TextAnchor.MiddleLeft, minW: 112);
            formatButtons.Clear();
            var wavBtn = CreateButton(formatRow, "● WAV (16-bit PCM)", ColSuccess, () =>
            {
                player.SetAudioFormat(EpicAudioFormat.Wav);
                RefreshToggleButtons();
                RefreshLiveIndicators();
                RefreshIntegrationInfoContext();
            }, minW: -1, out var wavLbl, minH: 40, flexW: 1);
            formatButtons.Add((wavBtn.GetComponent<Image>(), wavLbl, EpicAudioFormat.Wav));

            var oggBtn = CreateButton(formatRow, "○ OGG (Compact)", ColButton, () =>
            {
                player.SetAudioFormat(EpicAudioFormat.Ogg);
                RefreshToggleButtons();
                RefreshLiveIndicators();
                RefreshIntegrationInfoContext();
            }, minW: -1, out var oggLbl, minH: 40, flexW: 1);
            formatButtons.Add((oggBtn.GetComponent<Image>(), oggLbl, EpicAudioFormat.Ogg));

            // Interactive 5-Ring Proximity Arena Radar
            var radarCard = CreatePanel(centerScroll, "RadarCard", ColCard);
            AddLayoutElement(radarCard, minH: 300, flexH: 0);
            var rcLayout = radarCard.gameObject.AddComponent<HorizontalLayoutGroup>();
            rcLayout.padding = new RectOffset(14, 14, 12, 12);
            rcLayout.spacing = 16;
            rcLayout.childAlignment = TextAnchor.MiddleLeft;
            rcLayout.childControlWidth = true;
            rcLayout.childControlHeight = true;
            rcLayout.childForceExpandWidth = false;
            rcLayout.childForceExpandHeight = false;

            radarWidget = EpicOrchestralRadarWidget.Build(radarCard, font);
            AddLayoutElement(radarWidget, minW: 204, prefW: 204, minH: 204, prefH: 204, flexW: 0, flexH: 0);
            radarWidget.ConfigureTiers(EpicOrchestralPlayer.StateDisplayNames);
            radarWidget.AutoCycleSeconds = 96f;
            radarWidget.SpeedMultiplier = radarSpeedMult;
            radarWidget.ProximityChanged += HandleRadarProximity;

            var radarInfo = new GameObject("RadarInfo", typeof(RectTransform), typeof(VerticalLayoutGroup)).GetComponent<RectTransform>();
            radarInfo.SetParent(radarCard, false);
            AddLayoutElement(radarInfo, minW: 260, flexW: 1, flexH: 0);
            var riLayout = radarInfo.GetComponent<VerticalLayoutGroup>();
            riLayout.spacing = 6;
            riLayout.childControlWidth = true;
            riLayout.childControlHeight = true;
            riLayout.childForceExpandHeight = false;

            CreateText(radarInfo, "PROXIMITY ARENA  •  5 INTENSITY RINGS", 18, FontStyle.Bold, ColAccent);
            CreateText(radarInfo, "Drag the dot inward across the rings to step from Soft Exploration into full Battle 3.", 16, FontStyle.Normal, ColMuted);

            // 5 clickable tier pills (2 + 3 layout)
            radarTierPills.Clear();
            var pillRow1 = CreateRow(radarInfo, "TierRow1", 4);
            AddLayoutElement(pillRow1, minH: 32, prefH: 32, flexH: 0);
            var pillRow2 = CreateRow(radarInfo, "TierRow2", 4);
            AddLayoutElement(pillRow2, minH: 32, prefH: 32, flexH: 0);
            for (int i = 0; i < 5; i++)
            {
                int captured = i;
                var row = i < 2 ? pillRow1 : pillRow2;
                Color tc = EpicOrchestralRadarWidget.TierColor(i, 5);
                var pill = CreateButton(row, $"{i + 1}. {EpicOrchestralPlayer.StateDisplayNames[i]}",
                    new Color(tc.r * 0.25f, tc.g * 0.25f, tc.b * 0.25f, 0.95f),
                    () =>
                    {
                        radarWidget.SetTierVisually(captured, notify: false);
                        HandleRadarProximity(0f, captured);
                    }, minH: 32, flexW: 1, align: TextAnchor.MiddleLeft);
                radarTierPills.Add((pill.GetComponent<Image>(), captured));
            }

            radarPaceLabel = CreateText(radarInfo, "Auto cycle: 96s  (tuned for 150 BPM phrases)", 15, FontStyle.Italic, ColText);
            CreateButton(radarInfo, "▶ Auto-Approach Demo", ColAccentDim, () =>
            {
                if (!player.IsPlaying) StartPlayback();
                radarWidget.AutoDemo = !radarWidget.AutoDemo;
                autoRadarButtonLabel.text = radarWidget.AutoDemo ? "■ Stop Auto-Demo" : "▶ Auto-Approach Demo";
            }, minW: 220, out autoRadarButtonLabel, minH: 38);

            var speedRow = CreateRow(radarInfo, "RadarSpeedRow", 4);
            AddLayoutElement(speedRow, minH: 36, prefH: 36, flexH: 0);
            radarSpeedButtons.Clear();
            float[] mults = { 0.5f, 1f, 1.75f };
            string[] speedLabels = { "0.5x Slow", "1x Cue", "1.75x Brisk" };
            for (int i = 0; i < mults.Length; i++)
            {
                float captured = mults[i];
                var b = CreateButton(speedRow, speedLabels[i], i == 1 ? ColAccentDim : ColButton, () =>
                {
                    radarSpeedMult = captured;
                    if (radarWidget != null) radarWidget.SpeedMultiplier = captured;
                    UpdateRadarPaceUI();
                }, minH: 36, flexW: 1);
                radarSpeedButtons.Add((b.GetComponent<Image>(), captured));
            }

            CreateButton(radarInfo, "Reset to Calm", ColButton, () =>
            {
                radarWidget.ResetToCalm();
                autoRadarButtonLabel.text = "▶ Auto-Approach Demo";
                selectedState = EpicMusicState.ExplorationSoft;
                if (player.IsPlaying) player.RequestState(EpicMusicState.ExplorationSoft);
                RefreshLiveIndicators();
            }, minW: 170, minH: 36);

            // Dynamic Controls & Mixer Trims Card
            var dynCard = CreatePanel(centerScroll, "DynamicControls", ColCard);
            AddLayoutElement(dynCard, flexH: 0);
            var dcLayout = dynCard.gameObject.AddComponent<VerticalLayoutGroup>();
            dcLayout.padding = new RectOffset(10, 10, 10, 10);
            dcLayout.spacing = 6;
            dcLayout.childControlWidth = true;
            dcLayout.childControlHeight = true;
            dcLayout.childForceExpandHeight = false;

            CreateText(dynCard, "SCORE LAYERS & OPTIONS", 18, FontStyle.Bold, ColAccent);
            var toggleRow = CreateRow(dynCard, "ToggleRow", 6);
            AddLayoutElement(toggleRow, minH: 40, prefH: 40);

            var melBtn = CreateButton(toggleRow, "○ Battle 1 Melody", ColButton, () =>
            {
                player.SetMelodyEnabled(!player.battle1MelodyEnabled);
                if (legacyComponent != null) legacyComponent.melody = player.battle1MelodyEnabled;
                RefreshToggleButtons();
            }, minW: -1, out melodyToggleLabel, minH: 40, flexW: 1);
            melodyToggleBg = melBtn.GetComponent<Image>();

            var introBtn = CreateButton(toggleRow, "● Intro on Start", ColSuccess, () =>
            {
                player.playIntroOnStart = !player.playIntroOnStart;
                Receive(player.playIntroOnStart ? "Start intro/pickup enabled." : "Start intro/pickup bypassed (direct launch).");
                RefreshToggleButtons();
            }, minW: -1, out introToggleLabel, minH: 40, flexW: 1);
            introToggleBg = introBtn.GetComponent<Image>();

            var keyBtn = CreateButton(toggleRow, "○ Legacy Keys (Z-F)", ColButton, () =>
            {
                player.enableKeyboardShortcuts = !player.enableKeyboardShortcuts;
                Receive(player.enableKeyboardShortcuts
                    ? "Keyboard shortcuts enabled: Z/E (Expl), R/T/Y/U (Battle), F (Finale), M/L (Melody)."
                    : "Keyboard shortcuts disabled.");
                RefreshToggleButtons();
            }, minW: -1, out keysToggleLabel, minH: 40, flexW: 1);
            keysToggleBg = keyBtn.GetComponent<Image>();

            var mixHdr = CreateRow(dynCard, "MixHdr", 6);
            AddLayoutElement(mixHdr, minH: 34, prefH: 34);
            CreateText(mixHdr, "MIXER TRIMS BY CHANNEL (dB)", 18, FontStyle.Bold, ColAccent, TextAnchor.MiddleLeft, flexW: 1);
            CreateButton(mixHdr, "Reset 0 dB", ColButton, () =>
            {
                player.ResetMixTrims();
                foreach (var s in mixerSliders) if (s != null) s.value = 0f;
            }, minW: 116, minH: 34);

            mixerSliders.Clear();
            mixerSliders.Add(CreateSliderRow(dynCard, "Master", player.MasterVolumeDb, -40f, 6f, FormatDb, v => player.MasterVolumeDb = v));
            mixerSliders.Add(CreateSliderRow(dynCard, "Exploration", player.ExplorationVolumeDb, -40f, 6f, FormatDb, v => player.ExplorationVolumeDb = v));
            mixerSliders.Add(CreateSliderRow(dynCard, "Battle (1–3)", player.BattleVolumeDb, -40f, 6f, FormatDb, v => player.BattleVolumeDb = v));
            mixerSliders.Add(CreateSliderRow(dynCard, "Battle 1 Melody", player.MelodyVolumeDb, -40f, 6f, FormatDb, v => player.MelodyVolumeDb = v));
            mixerSliders.Add(CreateSliderRow(dynCard, "Transitions/Ends", player.TransitionVolumeDb, -40f, 6f, FormatDb, v => player.TransitionVolumeDb = v));

            // Developer Integration Card
            var devCard = CreatePanel(centerScroll, "DeveloperIntegrationCard", ColCard);
            AddLayoutElement(devCard, flexH: 0);
            var devLayout = devCard.gameObject.AddComponent<VerticalLayoutGroup>();
            devLayout.padding = new RectOffset(10, 10, 10, 10);
            devLayout.spacing = 7;
            devLayout.childControlWidth = true;
            devLayout.childControlHeight = true;
            devLayout.childForceExpandHeight = false;

            var devHdrRow = CreateRow(devCard, "DevHdrRow", 6);
            AddLayoutElement(devHdrRow, minH: 36, prefH: 36, flexH: 0);
            CreateText(devHdrRow, "DEVELOPER INTEGRATION  •  EXPORT", 18, FontStyle.Bold, ColAccent, TextAnchor.MiddleLeft, flexW: 1);
            CreateButton(devHdrRow, "ℹ How to Use", ColAccentDim, () => SetRightPanelTab(showInfo: true), minW: 136, minH: 36);

            var devRow1 = CreateRow(devCard, "DevRow1", 6);
            AddLayoutElement(devRow1, minH: 40, prefH: 40);
            CreateButton(devRow1, "📋 Copy C# Snippet", ColAccentDim, HandleCopyCodeSnippet, minH: 40, flexW: 1);
            if (EditorIntegrationHook != null)
            {
                CreateButton(devRow1, "⚡ 3D Trigger Prefab", ColSuccess, () => InvokeEditorGenerator("Trigger3D"), minH: 40, flexW: 1);
                CreateButton(devRow1, "⚡ 2D Trigger Prefab", ColButton, () => InvokeEditorGenerator("Trigger2D"), minH: 40, flexW: 1);
            }

            if (EditorIntegrationHook != null)
            {
                var devRow2 = CreateRow(devCard, "DevRow2", 6);
                AddLayoutElement(devRow2, minH: 40, prefH: 40);
                CreateButton(devRow2, "◎ Proximity Rings Prefab", ColButton, () => InvokeEditorGenerator("ProximityPrefab"), minH: 40, flexW: 1);
                CreateButton(devRow2, "▶ Auto-Start Player", ColButton, () => InvokeEditorGenerator("AutoPlayerPrefab"), minH: 40, flexW: 1);
            }

            integrationStatusText = CreateText(devCard,
                EditorIntegrationHook != null
                    ? "Generates self-contained prefabs under Assets/EpicOrchestralGenerated/Prefabs/ that auto-launch audio directly. Click 'ℹ INFO' on the right for setup docs."
                    : "Click 'Copy C# Snippet' for paste-anywhere 1-line transition code, or open 'ℹ INFO' on the right for full Unity setup docs.",
                16, FontStyle.Italic, ColMuted);

            var snipBox = CreatePanel(devCard, "SnippetPreview", new Color(0.05f, 0.068f, 0.105f, 1f));
            AddLayoutElement(snipBox, minH: 150, prefH: 170, flexH: 0);
            var snipInput = snipBox.gameObject.AddComponent<InputField>();
            snipInput.lineType = InputField.LineType.MultiLineNewline;
            snipInput.readOnly = true;
            var snipText = CreateText(snipBox, "", 16, FontStyle.Normal, new Color(0.78f, 0.96f, 0.88f, 1f), TextAnchor.UpperLeft);
            Stretch(snipText.rectTransform);
            snipText.rectTransform.offsetMin = new Vector2(8, 8);
            snipText.rectTransform.offsetMax = new Vector2(-8, -8);
            snipInput.textComponent = snipText;
            snippetOutputField = snipInput;
            snippetBoxObject = snipBox.gameObject;
            snippetBoxObject.SetActive(false);

            // RIGHT COLUMN: Tab Bar (Live Decision Trace / Info) + Automated Journey + Log / Docs
            var rightCol = CreatePanel(body, "TraceColumn", ColPanel);
            AddLayoutElement(rightCol, minW: 390, prefW: 460, flexW: 0.33f, flexH: 1);
            var rightLayout = rightCol.gameObject.AddComponent<VerticalLayoutGroup>();
            rightLayout.padding = new RectOffset(12, 12, 10, 10);
            rightLayout.spacing = 8;
            rightLayout.childControlWidth = true;
            rightLayout.childControlHeight = true;
            rightLayout.childForceExpandHeight = false;

            var rightTabRow = CreateRow(rightCol, "RightPanelTabs", 6);
            AddLayoutElement(rightTabRow, minH: 40, prefH: 40, flexH: 0);
            var traceTabBtn = CreateButton(rightTabRow, "LIVE DECISION TRACE", ColAccentDim,
                () => SetRightPanelTab(showInfo: false), minH: 40, flexW: 1.35f);
            traceTabBg = traceTabBtn.GetComponent<Image>();
            var infoTabBtn = CreateButton(rightTabRow, "ℹ INFO", ColButton,
                () => SetRightPanelTab(showInfo: true), minH: 40, flexW: 0.65f);
            infoTabBg = infoTabBtn.GetComponent<Image>();

            var scenCard = CreatePanel(rightCol, "ScenarioCard", ColCard);
            AddLayoutElement(scenCard, minH: 134, prefH: 138, flexH: 0);
            scenarioPanel = scenCard.gameObject;
            var scLayout = scenCard.gameObject.AddComponent<VerticalLayoutGroup>();
            scLayout.padding = new RectOffset(10, 10, 10, 10);
            scLayout.spacing = 6;
            scLayout.childControlWidth = true;
            scLayout.childControlHeight = true;
            scLayout.childForceExpandHeight = false;
            CreateText(scenCard, "AUTOMATED SHOWCASE JOURNEY", 18, FontStyle.Bold, ColAccent);
            CreateText(scenCard, "Audition the full adaptive arc: Soft → Loud → Battle 1 (+Melody) → Battle 2 → Battle 3 → Grand Finale.", 15, FontStyle.Normal, ColMuted);

            var scenBtnRow = CreateRow(scenCard, "ScenBtns", 6);
            AddLayoutElement(scenBtnRow, minH: 38, prefH: 38, flexH: 0);
            CreateButton(scenBtnRow, "▶ Play Full Journey", ColSuccess, ToggleFullJourney, minW: -1, out journeyButtonLabel, minH: 38, flexW: 1.4f);
            CreateButton(scenBtnRow, "Clear Trace", ColButton, () => { messages.Clear(); RefreshTraceView(); }, minH: 38, flexW: 0.7f);

            var traceContent = CreateScrollList(rightCol, "TraceScroll", flexH: 1f);
            traceScroll = traceContent.GetComponentInParent<ScrollRect>();
            traceScrollObject = traceScroll.gameObject;
            traceText = CreateText(traceContent, "Press ▶ Play to start auditioning Epic Adventure Orchestral.", 16, FontStyle.Normal, new Color(0.84f, 0.95f, 0.91f, 1f));
            traceText.lineSpacing = 1.16f;

            infoContent = CreateScrollList(rightCol, "InfoScroll", flexH: 1f);
            infoScroll = infoContent.GetComponentInParent<ScrollRect>();
            infoScrollObject = infoScroll.gameObject;
            BuildIntegrationInfoTab(infoContent);
            SetRightPanelTab(showInfo: false);
        }

        private void RefreshAllUi()
        {
            if (uiCanvas == null) return;
            RefreshArtwork();
            RefreshToggleButtons();
            UpdateRadarPaceUI();
            RefreshLiveIndicators();
            RefreshTraceView();
            RefreshIntegrationInfoContext();
        }

        private void RefreshArtwork()
        {
            if (heroArtImage != null)
            {
                heroArtImage.texture = heroArtwork;
                heroArtImage.enabled = heroArtwork != null;
                if (heroArtwork != null)
                {
                    float aspect = heroArtRect != null && heroArtRect.rect.width > 10 && heroArtRect.rect.height > 10
                        ? heroArtRect.rect.width / heroArtRect.rect.height
                        : 5.2f;
                    heroArtImage.uvRect = ComputeCoverUv(heroArtwork, aspect);
                }
            }
            if (ambientBackdropImage != null)
            {
                ambientBackdropImage.texture = heroArtwork;
                ambientBackdropImage.enabled = heroArtwork != null;
                if (heroArtwork != null)
                    ambientBackdropImage.uvRect = ComputeCoverUv(heroArtwork, (float)Screen.width / Math.Max(1, Screen.height));
            }
        }

        private void RefreshToggleButtons()
        {
            if (melodyToggleBg != null) melodyToggleBg.color = player.battle1MelodyEnabled ? ColSuccess : ColButton;
            if (melodyToggleLabel != null) melodyToggleLabel.text = player.battle1MelodyEnabled ? "● Battle 1 Melody" : "○ Battle 1 Melody";

            if (introToggleBg != null) introToggleBg.color = player.playIntroOnStart ? ColSuccess : ColButton;
            if (introToggleLabel != null) introToggleLabel.text = player.playIntroOnStart ? "● Intro on Start" : "○ Direct Start";

            if (keysToggleBg != null) keysToggleBg.color = player.enableKeyboardShortcuts ? ColAccentDim : ColButton;
            if (keysToggleLabel != null) keysToggleLabel.text = player.enableKeyboardShortcuts ? "● Legacy Keys (Z-F)" : "○ Legacy Keys (Z-F)";

            foreach (var fb in formatButtons)
            {
                bool active = player.ActiveAudioFormat == fb.Format;
                fb.Bg.color = active ? (fb.Format == EpicAudioFormat.Wav ? ColSuccess : ColAccentDim) : ColButton;
                string name = fb.Format == EpicAudioFormat.Wav ? "WAV (16-bit PCM)" : "OGG (Compact)";
                fb.Label.text = (active ? "● " : "○ ") + name;
            }
        }

        private void UpdateRadarPaceUI()
        {
            if (radarPaceLabel != null && radarWidget != null)
            {
                float effective = radarWidget.AutoCycleSeconds / Mathf.Max(0.25f, radarSpeedMult);
                radarPaceLabel.text = $"Auto cycle: {effective:F0}s  (5 orchestral rings)";
            }
            foreach (var item in radarSpeedButtons)
                item.Bg.color = Mathf.Approximately(item.Mult, radarSpeedMult) ? ColAccentDim : ColButton;
        }

        private void RefreshLiveIndicators()
        {
            if (uiCanvas == null) return;

            bool legacyPlaying = legacyComponent != null;
            bool playing = player.IsPlaying || legacyPlaying;

            if (statusBadgeText != null)
            {
                if (legacyPlaying) statusBadgeText.text = "● LEGACY A/B";
                else if (player.IsFinaleArmed) statusBadgeText.text = "★ FINALE";
                else if (player.IsStopping) statusBadgeText.text = "↘ ENDING";
                else statusBadgeText.text = player.IsPlaying ? "● PLAYING" : "■ STOPPED";
            }
            if (statusBadgeBg != null)
            {
                if (legacyPlaying) statusBadgeBg.color = ColWarn;
                else if (player.IsFinaleArmed) statusBadgeBg.color = ColWarn;
                else if (player.IsStopping) statusBadgeBg.color = ColDanger;
                else statusBadgeBg.color = player.IsPlaying ? ColSuccess : ColButton;
            }

            if (headerSubText != null)
                headerSubText.text = $"{player.EffectiveBpm:F1} BPM  •  4/4 Time  •  21 Clips [{player.AudioFormatLabel}]  •  Free Edition by Marma";

            if (stateReadoutText != null)
            {
                if (legacyPlaying)
                {
                    stateReadoutText.text = $"Legacy audio.cs  |  Selected: {EpicOrchestralPlayer.FormatState(selectedState)}";
                }
                else if (player.IsPlaying)
                {
                    string req = player.IsFinaleArmed ? "Grand Finale" : player.IsStopping ? "Ending" : EpicOrchestralPlayer.FormatState(player.RequestedState);
                    stateReadoutText.text = $"Current: {player.CurrentPhaseLabel} (Bar {player.CurrentPhaseBar}/{player.CurrentCycleBars})   |   Next: {req}";
                }
                else
                {
                    stateReadoutText.text = $"Current: Stopped   |   Ready: {EpicOrchestralPlayer.FormatState(selectedState)}";
                }
            }

            if (countdownText != null)
            {
                bool pendingSwitch = player.IsPlaying && !legacyPlaying &&
                                     (player.RequestedState != player.CurrentState || player.IsFinaleArmed || player.IsStopping);
                if (pendingSwitch)
                {
                    double secs = player.SecondsToNextExitPoint();
                    countdownText.text = $"Next cadence in ~{secs:F1}s";
                }
                else
                {
                    countdownText.text = "";
                }
            }

            foreach (var btn in stateButtons)
            {
                bool isCurrent = player.IsPlaying && player.CurrentState == btn.State;
                bool isSelected = selectedState == btn.State || (player.IsPlaying && player.RequestedState == btn.State);
                btn.Bg.color = isCurrent ? ColSuccess : isSelected ? ColAccentDim : ColButton;
            }

            foreach (var nav in sectionNavButtons)
            {
                bool isCurrent = player.IsPlaying && player.CurrentState == nav.State;
                bool isSelected = selectedState == nav.State;
                nav.Bg.color = isCurrent ? new Color(0.12f, 0.45f, 0.34f, 1f) : isSelected ? ColAccentDim : ColButton;
            }

            foreach (var tb in tempoButtons)
                tb.Bg.color = tb.Value == tempoIndex ? ColAccentDim : ColButton;

            if (radarWidget != null)
            {
                int curTier = playing ? (int)player.CurrentState : radarWidget.CurrentTier;
                foreach (var pill in radarTierPills)
                {
                    Color tc = EpicOrchestralRadarWidget.TierColor(pill.Tier, 5);
                    pill.Bg.color = pill.Tier == curTier
                        ? new Color(tc.r * 0.65f, tc.g * 0.65f, tc.b * 0.65f, 1f)
                        : new Color(tc.r * 0.22f, tc.g * 0.22f, tc.b * 0.22f, 0.90f);
                }
            }
        }

        private void RefreshTraceView()
        {
            if (traceText == null) return;
            traceText.text = messages.Count == 0
                ? "Press ▶ Play to start auditioning Epic Adventure Orchestral."
                : string.Join("\n", messages);
            if (traceScroll != null) traceScroll.verticalNormalizedPosition = 0f;
        }

        private void SetRightPanelTab(bool showInfo)
        {
            showingInfoTab = showInfo;
            if (scenarioPanel != null) scenarioPanel.SetActive(!showInfo);
            if (traceScrollObject != null) traceScrollObject.SetActive(!showInfo);
            if (infoScrollObject != null) infoScrollObject.SetActive(showInfo);
            if (traceTabBg != null) traceTabBg.color = showInfo ? ColButton : ColAccentDim;
            if (infoTabBg != null) infoTabBg.color = showInfo ? ColAccentDim : ColButton;

            if (showInfo)
            {
                RefreshIntegrationInfoContext();
                Canvas.ForceUpdateCanvases();
                if (infoContent != null)
                {
                    for (int i = 0; i < infoContent.childCount; i++)
                    {
                        var childRt = infoContent.GetChild(i) as RectTransform;
                        if (childRt != null) LayoutRebuilder.ForceRebuildLayoutImmediate(childRt);
                    }
                    LayoutRebuilder.ForceRebuildLayoutImmediate(infoContent);
                }
                if (infoScroll != null) infoScroll.verticalNormalizedPosition = 1f;
            }
        }

        private void BuildIntegrationInfoTab(RectTransform container)
        {
            var vl = container.GetComponent<VerticalLayoutGroup>();
            vl.padding = new RectOffset(8, 8, 8, 12);
            vl.spacing = 10;

            var ctxCard = CreatePanel(container, "InfoContextCard", new Color(0.10f, 0.22f, 0.30f, 0.95f));
            AddLayoutElement(ctxCard, flexH: 0);
            var ctxLayout = ctxCard.gameObject.AddComponent<VerticalLayoutGroup>();
            ctxLayout.padding = new RectOffset(14, 14, 12, 12);
            ctxLayout.spacing = 8;
            ctxLayout.childControlWidth = true;
            ctxLayout.childControlHeight = true;
            ctxLayout.childForceExpandHeight = false;
            CreateText(ctxCard, "INTEGRATION GUIDE  •  EPIC ORCHESTRAL", 20, FontStyle.Bold, ColAccent);
            infoContextSummaryText = CreateText(ctxCard, "", 17, FontStyle.Normal, ColText);
            infoContextSummaryText.lineSpacing = 1.2f;

            AddInfoSection(container, "1. 📋 COPY C# SNIPPET (1-LINE UNIVERSAL API)",
                "Click 'Copy C# Snippet' and paste inside any if (...) condition, trigger, boss AI, or UI button — zero scene setup required (TransitionTo automatically finds or creates an EpicOrchestralPlayer at Play time):\n" +
                "• EpicOrchestralPlayer.TransitionTo(EpicMusicState.ExplorationSoft);\n" +
                "• EpicOrchestralPlayer.TransitionTo(EpicMusicState.Battle1, melody: true);\n" +
                "• EpicOrchestralPlayer.TransitionTo(EpicMusicState.Battle3);\n" +
                "• EpicOrchestralPlayer.TriggerFinale();         // 6-bar battle_final Grand Finale\n" +
                "• EpicOrchestralPlayer.StopMusicWithEnding();   // Section ending cadence\n" +
                "• EpicOrchestralPlayer.FadeOutMusic(1.5f);      // Smooth fade out");

            AddInfoSection(container, "2. ⚡ 3D & 2D TRIGGER PREFABS (ZERO-SETUP ZONE TRIGGERS)",
                "Generates a ready-to-drop, color-coded zone trigger prefab under Assets/EpicOrchestralGenerated/Prefabs/ capturing your live State, Battle 1 Melody, Tempo, Intro setting, and dB Mix Trims.\n" +
                "• Launches audio directly: You do NOT need to place an EpicOrchestralPlayer in your scene first — the trigger automatically finds or creates one at Play time and includes a kinematic Rigidbody / Rigidbody2D so collisions fire even on players without a Rigidbody.\n" +
                "• Setup (2 steps): 1) Drag the prefab into your scene and resize its BoxCollider / BoxCollider2D.  2) Make sure your Player GameObject has tag 'Player' (or assign it to Accepted Player in the Inspector).\n" +
                "• Priority Stacking & Doorway Debounce: Overlapping triggers compare Priority (higher wins, e.g. Battle 3 Boss Room = 10 inside Exploration Dungeon = 1). Exiting automatically restores the previous active zone cleanly.\n" +
                "• Actions: Change 'Action' in the Inspector to PlayOrTransition, PlayFinale, StopWithEnding, or FadeOut — or call Activate() / Deactivate() from UnityEvents or Timeline Signals.");

            AddInfoSection(container, "3. ◎ PROXIMITY RINGS PREFAB (5 CONCENTRIC ORCHESTRAL RINGS)",
                "Generates a self-contained 5-ring distance controller under Assets/EpicOrchestralGenerated/Prefabs/ pre-wired from innermost peak to outermost calm:\n" +
                "  Battle 3 (10m) → Battle 2 (22m) → Battle 1 (34m) → Exploration Loud (46m) → Exploration Soft (58m).\n" +
                "• Launches audio directly: Automatically finds or creates an EpicOrchestralPlayer at Play time.\n" +
                "• Enemy / Boss / Location Mode (PointOfInterestToPlayer, default): Drag directly onto an Enemy/Boss OR place at a world landmark. Multiple Proximity Rings objects coordinate automatically so the closest active ring wins.\n" +
                "• Global Player-to-Threats Mode (PlayerToThreats): Place once on your Player and tag enemies 'Enemy' (or add them to Extra Targets).\n" +
                "• Scene View Drag Handles: Select the object in Scene View and drag the colored sphere handles to resize every ring visually. Per-ring Volume (dB), Hysteresis, Min Hold, and Ignore Y Axis (for 2D/top-down) are editable in the Inspector.");

            AddInfoSection(container, "4. ▶ AUTO-START PLAYER PREFAB (LEVEL / SCENE MUSIC)",
                "Starts your exact configured state, melody, tempo, intro, and dB trims automatically the instant a level/scene loads — zero code and zero triggers needed.\n" +
                "• Includes an embedded EpicOrchestralPlayer + OnEnable trigger: drag the _AutoPlayer.prefab into any scene's Hierarchy and press Play.");

            AddInfoSection(container, "5. 🎼 WAV / OGG FORMATS, STREAMLINED ENGINE & LEGACY KEYS",
                "Both uncompressed 16-bit 44.1 kHz PCM WAV (Resources/epic_battle_wav/) and compact Vorbis OGG (Resources/epic_battle/) versions of all 21 clips are included.\n" +
                "• Switch Format Live: Use the Format toggle (WAV / OGG) in the console, Inspector, or C# (`EpicOrchestralPlayer.TransitionTo(..., format: EpicAudioFormat.Ogg)`). Generated Triggers, Proximity Rings, and Auto-Start prefabs automatically store your chosen format.\n" +
                "• Build Size Tip: Before shipping your game, you may safely delete whichever Resources folder you don't need — the player automatically falls back to the remaining folder.\n" +
                "• Streamlined Engine: True sample-accurate PlayScheduled(nextBarDspTime), dual alternating AudioSources on every channel (including Battle 1 Melody), Inspector Proximity Targets, and clean bidirectional transitions.\n" +
                "• Optional Keyboard Shortcuts (enable 'Legacy Keys'): Z = Expl Soft | E = Expl Loud | R = Battle Start | T/Y/U = Battle 1/2/3 | F = Grand Finale | M/L = Melody On/Off.\n" +
                "• Original audio.cs remains intact for backwards compatibility (testable via ↔ Legacy A/B).");

            // Full Giga Pack Info Card with Live Buttons
            var gigaCard = CreatePanel(container, "InfoGigaCard", new Color(0.14f, 0.17f, 0.26f, 0.98f));
            AddLayoutElement(gigaCard, flexH: 0);
            var gvl = gigaCard.gameObject.AddComponent<VerticalLayoutGroup>();
            gvl.padding = new RectOffset(14, 14, 12, 12);
            gvl.spacing = 8;
            gvl.childControlWidth = true;
            gvl.childControlHeight = true;
            gvl.childForceExpandHeight = false;
            CreateText(gigaCard, "6. ★ DISCOVER GIGA INTERACTIVE MUSIC PACK", 20, FontStyle.Bold, ColWarn);
            var gigaBody = CreateText(gigaCard,
                "Need more adaptive music? Giga Interactive Music Pack includes 16 full interactive packs (85 adaptive cues), 467 standalone tracks, 314 WAV SFX, zero-code Trigger & Proximity Rings prefabs, and a Universal Modular Composer — 25+ hours of 100% human-composed music by Marma.",
                17, FontStyle.Normal, ColText);
            gigaBody.lineSpacing = 1.2f;
            var btnRow = CreateRow(gigaCard, "InfoGigaLinks", 8);
            AddLayoutElement(btnRow, minH: 40, prefH: 40);
            CreateButton(btnRow, "★ Unity Asset Store", ColGoldCta,
                () => OpenExternalLink(gigaAssetStoreUrl, "Giga Interactive Music Pack on Unity Asset Store"), minH: 40, flexW: 1);
            CreateButton(btnRow, "🌐 TEST IT ONLINE", ColAccentDim,
                () => OpenExternalLink(cloudflareDemoUrl, "Giga Interactive Music Pack Online Demo"), minH: 40, flexW: 1);
        }

        private void AddInfoSection(RectTransform parent, string heading, string body)
        {
            var card = CreatePanel(parent, "InfoSection", ColCard);
            AddLayoutElement(card, flexH: 0);
            var vl = card.gameObject.AddComponent<VerticalLayoutGroup>();
            vl.padding = new RectOffset(14, 14, 12, 12);
            vl.spacing = 8;
            vl.childControlWidth = true;
            vl.childControlHeight = true;
            vl.childForceExpandHeight = false;

            CreateText(card, heading, 19, FontStyle.Bold, ColWarn);
            var bodyTxt = CreateText(card, body, 17, FontStyle.Normal, new Color(0.95f, 0.97f, 1f, 1f));
            bodyTxt.lineSpacing = 1.2f;
        }

        private void RefreshIntegrationInfoContext()
        {
            if (infoContextSummaryText == null) return;
            infoContextSummaryText.text =
                $"Selected: {EpicOrchestralPlayer.FormatState(selectedState)}  •  Format: {player.AudioFormatLabel}  •  Tempo: {EpicOrchestralPlayer.TempoLabels[tempoIndex]} ({player.EffectiveBpm:F1} BPM)\n" +
                $"Battle 1 Melody: {(player.battle1MelodyEnabled ? "ON" : "OFF")}  •  Intro Pickup: {(player.playIntroOnStart ? "ON" : "OFF")}";
        }

        private void UpdateSpectrumVisualizer()
        {
            if (spectrumBars.Count == 0) return;
            bool playing = player.IsPlaying || legacyComponent != null;
#if UNITY_WEBGL && !UNITY_EDITOR
            float beatPhase = Time.unscaledTime * (player.EffectiveBpm / 60f);
            float beatPulse = Mathf.Pow(1f - Mathf.Repeat(beatPhase, 1f), 2.2f);
            float energy = 0.45f + 0.13f * (int)player.CurrentState;
#else
            if (playing) AudioListener.GetSpectrumData(spectrumBuffer, 0, FFTWindow.BlackmanHarris);
            else Array.Clear(spectrumBuffer, 0, spectrumBuffer.Length);
#endif

            float dt = Time.unscaledDeltaTime * 14f;
            for (int i = 0; i < spectrumBars.Count; i++)
            {
#if UNITY_WEBGL && !UNITY_EDITOR
                float norm = (float)i / Math.Max(1, spectrumBars.Count - 1);
                float wave = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * (3.1f + i * 0.27f) + i * 0.65f);
                float bell = 1f - 0.55f * Mathf.Abs(norm - 0.32f);
                float raw = playing ? Mathf.Clamp01((0.18f + 0.52f * beatPulse + 0.32f * wave) * energy * bell) : 0f;
#else
                float raw = playing ? Mathf.Sqrt(spectrumBuffer[i + 1]) * 3.2f : 0f;
#endif
                spectrumSmoothed[i] = Mathf.Lerp(spectrumSmoothed[i], Mathf.Clamp01(raw), dt);
                float h = Mathf.Lerp(4f, 34f, spectrumSmoothed[i]);
                var bar = spectrumBars[i];
                var rt = bar.rectTransform;
                rt.sizeDelta = new Vector2(rt.sizeDelta.x, h);
                bar.color = spectrumSmoothed[i] > 0.72f ? ColDanger : spectrumSmoothed[i] > 0.42f ? ColWarn : ColAccent;
            }
        }

        // =========================================================================
        // uGUI FACTORY HELPERS
        // =========================================================================

        private Button CreateSectionNavButton(Transform parent, string title, string subtitle, Action onClick)
        {
            var go = new GameObject("Sec_" + title, typeof(RectTransform), typeof(Image), typeof(Button), typeof(VerticalLayoutGroup));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<Image>();
            img.color = ColButton;
            var btn = go.GetComponent<Button>();
            btn.targetGraphic = img;
            btn.onClick.AddListener(() => onClick?.Invoke());
            AddLayoutElement(go.transform, minH: 52, prefH: 52, flexW: 1, flexH: 0);

            var vl = go.GetComponent<VerticalLayoutGroup>();
            vl.padding = new RectOffset(10, 10, 5, 5);
            vl.spacing = 2;
            vl.childAlignment = TextAnchor.MiddleLeft;
            vl.childControlWidth = true;
            vl.childControlHeight = true;
            vl.childForceExpandHeight = false;

            var t1 = CreateText(go.transform, title, 16, FontStyle.Bold, ColText);
            t1.raycastTarget = false;
            var t2 = CreateText(go.transform, subtitle, 13, FontStyle.Normal, ColMuted);
            t2.raycastTarget = false;
            return btn;
        }

        private static string FormatDb(float v) => v <= -39.5f ? "Mute" : $"{v:+#0.0;-#0.0;0.0} dB";

        private static Rect ComputeCoverUv(Texture2D tex, float targetAspect)
        {
            if (tex == null || tex.width <= 0 || tex.height <= 0 || targetAspect <= 0)
                return new Rect(0f, 0f, 1f, 1f);
            float texAspect = (float)tex.width / tex.height;
            if (texAspect > targetAspect)
            {
                float w = targetAspect / texAspect;
                return new Rect((1f - w) * 0.5f, 0f, w, 1f);
            }
            float h = texAspect / targetAspect;
            return new Rect(0f, (1f - h) * 0.5f, 1f, h);
        }

        private static Texture2D BuildVerticalScrimTexture()
        {
            const int h = 64;
            var tex = new Texture2D(1, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color[h];
            for (int y = 0; y < h; y++)
            {
                float t = 1f - (float)y / (h - 1);
                float alpha = Mathf.Lerp(0.18f, 0.90f, t * t);
                pixels[y] = new Color(0.055f, 0.075f, 0.115f, alpha);
            }
            tex.SetPixels(pixels);
            tex.Apply(false, true);
            return tex;
        }

        private static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        private static RectTransform CreatePanel(Transform parent, string name, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            go.GetComponent<Image>().color = color;
            return go.GetComponent<RectTransform>();
        }

        private static RectTransform CreateRow(Transform parent, string name, float spacing)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(HorizontalLayoutGroup));
            go.transform.SetParent(parent, false);
            var hl = go.GetComponent<HorizontalLayoutGroup>();
            hl.spacing = spacing;
            hl.childAlignment = TextAnchor.MiddleLeft;
            hl.childControlWidth = true;
            hl.childControlHeight = true;
            hl.childForceExpandWidth = false;
            hl.childForceExpandHeight = true;
            return go.GetComponent<RectTransform>();
        }

        private static void AddLayoutElement(Component c, float minW = -1, float prefW = -1, float minH = -1, float prefH = -1, float flexW = -1, float flexH = -1)
        {
            var le = c.gameObject.GetComponent<LayoutElement>() ?? c.gameObject.AddComponent<LayoutElement>();
            if (minW >= 0) le.minWidth = minW;
            if (prefW >= 0) le.preferredWidth = prefW;
            if (minH >= 0) le.minHeight = minH;
            if (prefH >= 0) le.preferredHeight = prefH;
            if (flexW >= 0) le.flexibleWidth = flexW;
            if (flexH >= 0) le.flexibleHeight = flexH;
        }

        private Text CreateText(Transform parent, string content, int size, FontStyle style, Color color,
            TextAnchor align = TextAnchor.MiddleLeft, float minW = -1, float flexW = -1)
        {
            var go = new GameObject("Text", typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var t = go.GetComponent<Text>();
            t.font = ResolveFont();
            t.text = content;
            t.fontSize = size;
            t.fontStyle = style;
            t.color = color;
            t.alignment = align;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            if (minW >= 0 || flexW >= 0) AddLayoutElement(t, minW: minW, flexW: flexW, flexH: 0);
            else AddLayoutElement(t, flexH: 0);
            return t;
        }

        private Button CreateButton(Transform parent, string label, Color color, Action onClick,
            float minW = -1, float minH = 32, float flexW = -1, TextAnchor align = TextAnchor.MiddleCenter)
        {
            return CreateButton(parent, label, color, onClick, minW, out _, minH, flexW, align);
        }

        private Button CreateButton(Transform parent, string label, Color color, Action onClick,
            float minW, out Text labelText, float minH = 32, float flexW = -1, TextAnchor align = TextAnchor.MiddleCenter)
        {
            var go = new GameObject("Btn_" + label, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<Image>();
            img.color = color;
            var btn = go.GetComponent<Button>();
            btn.targetGraphic = img;
            btn.onClick.AddListener(() => onClick?.Invoke());
            AddLayoutElement(go.transform, minW: minW, minH: minH, prefH: minH, flexW: flexW, flexH: 0);

            labelText = CreateText(go.transform, label, 16, FontStyle.Bold, ColText, align);
            labelText.resizeTextForBestFit = true;
            labelText.resizeTextMinSize = 12;
            labelText.resizeTextMaxSize = 16;
            labelText.raycastTarget = false;
            var lr = labelText.rectTransform;
            lr.anchorMin = Vector2.zero;
            lr.anchorMax = Vector2.one;
            lr.offsetMin = new Vector2(8, 2);
            lr.offsetMax = new Vector2(-8, -2);
            return btn;
        }

        private Slider CreateSliderRow(Transform parent, string label, float initial, float min, float max,
            Func<float, string> fmt, Action<float> onChanged)
        {
            var row = CreateRow(parent, "Slider_" + label, 8);
            AddLayoutElement(row, minH: 32, prefH: 32, flexH: 0);
            CreateText(row, label, 16, FontStyle.Normal, ColText, TextAnchor.MiddleLeft, minW: 136);

            var sliderGo = new GameObject("Slider", typeof(RectTransform), typeof(Slider));
            sliderGo.transform.SetParent(row, false);
            AddLayoutElement(sliderGo.transform, flexW: 1, minH: 22, prefH: 22, flexH: 0);
            var slider = sliderGo.GetComponent<Slider>();
            slider.minValue = min;
            slider.maxValue = max;
            slider.value = initial;

            var bg = CreatePanel(sliderGo.transform, "Bg", new Color(0.05f, 0.07f, 0.11f, 1f));
            bg.anchorMin = new Vector2(0, 0.35f);
            bg.anchorMax = new Vector2(1, 0.65f);
            bg.offsetMin = bg.offsetMax = Vector2.zero;

            var fillArea = new GameObject("FillArea", typeof(RectTransform)).GetComponent<RectTransform>();
            fillArea.SetParent(sliderGo.transform, false);
            fillArea.anchorMin = new Vector2(0, 0.35f);
            fillArea.anchorMax = new Vector2(1, 0.65f);
            fillArea.offsetMin = fillArea.offsetMax = Vector2.zero;
            var fill = CreatePanel(fillArea, "Fill", ColAccent);
            Stretch(fill);

            var handleArea = new GameObject("HandleArea", typeof(RectTransform)).GetComponent<RectTransform>();
            handleArea.SetParent(sliderGo.transform, false);
            Stretch(handleArea);
            var handle = CreatePanel(handleArea, "Handle", ColText);
            handle.sizeDelta = new Vector2(14, 20);

            slider.fillRect = fill;
            slider.handleRect = handle;
            slider.targetGraphic = handle.GetComponent<Image>();

            var valLabel = CreateText(row, fmt(initial), 15, FontStyle.Normal, ColMuted, TextAnchor.MiddleRight, minW: 80);
            slider.onValueChanged.AddListener(v =>
            {
                valLabel.text = fmt(v);
                onChanged?.Invoke(v);
            });
            return slider;
        }

        private RectTransform CreateScrollList(Transform parent, string name, float flexH)
        {
            var scrollGo = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(ScrollRect));
            scrollGo.transform.SetParent(parent, false);
            scrollGo.GetComponent<Image>().color = new Color(0.065f, 0.085f, 0.130f, 0.9f);
            AddLayoutElement(scrollGo.transform, flexW: 1, flexH: flexH);

            var viewport = new GameObject("Viewport", typeof(RectTransform), typeof(Image), typeof(Mask)).GetComponent<RectTransform>();
            viewport.SetParent(scrollGo.transform, false);
            Stretch(viewport);
            viewport.GetComponent<Image>().color = Color.white;
            viewport.GetComponent<Mask>().showMaskGraphic = false;

            var content = new GameObject("Content", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter)).GetComponent<RectTransform>();
            content.SetParent(viewport, false);
            content.anchorMin = new Vector2(0, 1);
            content.anchorMax = new Vector2(1, 1);
            content.pivot = new Vector2(0.5f, 1);
            content.offsetMin = content.offsetMax = Vector2.zero;

            var vl = content.GetComponent<VerticalLayoutGroup>();
            vl.padding = new RectOffset(6, 6, 6, 6);
            vl.spacing = 4;
            vl.childControlWidth = true;
            vl.childControlHeight = true;
            vl.childForceExpandWidth = true;
            vl.childForceExpandHeight = false;

            var csf = content.GetComponent<ContentSizeFitter>();
            csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var sr = scrollGo.GetComponent<ScrollRect>();
            sr.viewport = viewport;
            sr.content = content;
            sr.horizontal = false;
            sr.vertical = true;
            sr.scrollSensitivity = 28f;
            return content;
        }
    }
}
