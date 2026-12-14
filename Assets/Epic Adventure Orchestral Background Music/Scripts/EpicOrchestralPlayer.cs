using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;

namespace Marma.EpicOrchestral
{
    public enum EpicMusicState
    {
        ExplorationSoft = 0,
        ExplorationLoud = 1,
        Battle1 = 2,
        Battle2 = 3,
        Battle3 = 4,
    }

    public enum EpicAudioFormat
    {
        [Tooltip("Uncompressed 16-bit 44.1 kHz PCM WAV clips (Resources/epic_battle_wav).")]
        Wav = 0,
        [Tooltip("Compact Vorbis OGG clips (Resources/epic_battle).")]
        Ogg = 1,
    }

    /// <summary>
    /// Streamlined, sample-accurate adaptive orchestral music engine for
    /// Epic Adventure Orchestral Background Music (150 BPM, 4/4, 21 seamless clips).
    /// Replicates the exact musical structure and reverb-tail overlaps of the legacy <c>audio.cs</c>
    /// script while eliminating scheduling jitter, flag collisions, cut-off melody tails, and
    /// fragile <c>Resources.LoadAll</c> index assumptions.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class EpicOrchestralPlayer : MonoBehaviour
    {
        public static readonly string[] StateDisplayNames =
        {
            "Exploration Soft",
            "Exploration Loud",
            "Battle 1",
            "Battle 2",
            "Battle 3",
        };

        // Exact ±1 whole tone (±2 semitones in 12-TET), matching Giga Interactive Music Pack.
        public static readonly float[] TempoPitchTable = { 0.8908987f, 1.0f, 1.1224620f };
        public static readonly string[] TempoLabels = { "Slower", "Normal", "Faster" };

        private const double ScheduleLeadSeconds = 0.22;

        [Header("Musical Timing")]
        [Min(40f)] public float bpm = 150f;
        [Range(1, 12)] public int beatsPerMeasure = 4;

        [Header("Playback Defaults")]
        public AudioMixerGroup outputMixerGroup;
        [Tooltip("Choose uncompressed 16-bit PCM WAV (epic_battle_wav) or compact OGG Vorbis (epic_battle). Automatically falls back if one folder is removed.")]
        public EpicAudioFormat audioFormat = EpicAudioFormat.Wav;
        public EpicMusicState initialState = EpicMusicState.ExplorationSoft;
        public bool playOnStart = false;
        [Tooltip("Play the 4-bar Exploration Intro or 1-bar Battle Start pickup when launching from silence.")]
        public bool playIntroOnStart = true;
        [Tooltip("Enable the optional melodic overlay during Battle 1 (legacy M / L keys).")]
        public bool battle1MelodyEnabled = false;
        [Min(0.05f)] public float fadeOutSeconds = 1.5f;

        [Header("Optional Keyboard Shortcuts (Demo / Testing Only)")]
        [Tooltip("Legacy keys: Z=Expl Soft, E=Expl Loud, R=Battle Start, T=Battle 1, Y=Battle 2, U=Battle 3, F=Finale, M/L=Melody On/Off.")]
        public bool enableKeyboardShortcuts = false;

        [Header("Optional Proximity Triggers (Streamlined audio.cs Replacement)")]
        [Tooltip("Assign your Player Transform and any target Transforms below to drive music transitions automatically by distance.")]
        public Transform playerTransform;
        public Transform softExplorationTarget;
        public Transform loudExplorationTarget;
        public Transform battleStartImmediateTarget;
        public Transform battle1Target;
        public Transform battle2Target;
        public Transform battle3Target;
        public Transform battleFinalTarget;
        [Min(0.1f)] public float triggerSensitivity = 15f;

        [Header("Optional Explicit Clip Overrides (Auto-Loaded from Resources/epic_battle_wav or epic_battle if Empty)")]
        public AudioClip introExplorationClip;
        public AudioClip exploration1A;
        public AudioClip exploration1B;
        public AudioClip exploration2A;
        public AudioClip exploration2B;
        public AudioClip battleStartClip;
        public AudioClip transSoftClip;
        public AudioClip transLoudClip;
        public AudioClip battle1A;
        public AudioClip battle1B;
        public AudioClip battle1End;
        public AudioClip battle1Melody;
        public AudioClip battle2A;
        public AudioClip battle2B;
        public AudioClip battle2End;
        public AudioClip battle3A;
        public AudioClip battle3B;
        public AudioClip battle3C;
        public AudioClip battle3D;
        public AudioClip battle3End;
        public AudioClip battleFinal;

        public event Action<string> Decision;
        public event Action<EpicMusicState> StateChanged;

        public static EpicOrchestralPlayer ActiveInstance { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            ActiveInstance = null;
        }

        private enum PlaybackPhase
        {
            Stopped,
            ExplorationIntro,
            ExplorationSoft,
            ExplorationLoud,
            BattleStartBridge,
            Battle1,
            Battle2,
            Battle3,
            EndingCooldown,
        }

        private enum ChannelKind
        {
            Exploration,
            Battle,
            Melody,
            Transition,
            StartEnd,
        }

        private sealed class ChannelPair
        {
            public readonly AudioSource A;
            public readonly AudioSource B;
            public readonly ChannelKind Kind;
            private bool toggle;

            public ChannelPair(GameObject host, string label, ChannelKind kind, AudioMixerGroup mixer)
            {
                Kind = kind;
                A = CreateSource(host, label + "_A", mixer);
                B = CreateSource(host, label + "_B", mixer);
            }

            public AudioSource Next()
            {
                toggle = !toggle;
                return toggle ? A : B;
            }

            public void ForEach(Action<AudioSource> action)
            {
                if (A != null) action(A);
                if (B != null) action(B);
            }

            private static AudioSource CreateSource(GameObject host, string name, AudioMixerGroup mixer)
            {
                var child = new GameObject(name);
                child.transform.SetParent(host.transform, false);
                var src = child.AddComponent<AudioSource>();
                src.playOnAwake = false;
                src.loop = false;
                src.spatialBlend = 0f;
                src.outputAudioMixerGroup = mixer;
                return src;
            }
        }

        private sealed class ScheduledVoice
        {
            public AudioSource Source;
            public double StartDsp;
            public double EndDsp;
        }

        private ChannelPair explorationPair;
        private ChannelPair battlePair;
        private ChannelPair melodyPair;
        private ChannelPair transPair;
        private ChannelPair startEndPair;
        private readonly List<ChannelPair> allPairs = new List<ChannelPair>(5);
        private readonly List<ScheduledVoice> pendingVoices = new List<ScheduledVoice>(12);

        private PlaybackPhase phase = PlaybackPhase.Stopped;
        private EpicMusicState currentState = EpicMusicState.ExplorationSoft;
        private EpicMusicState requestedState = EpicMusicState.ExplorationSoft;
        private bool stopRequested;
        private bool finaleRequested;
        private bool endingIsFinale;
        private int phaseBar;
        private int endingBarsRemaining;
        private double nextBarDspTime;

        private int tempoIndex = 1;
        private float masterDb;
        private float explorationDb;
        private float battleDb;
        private float melodyDb;
        private float transitionDb;

        // Smooth fade-out state
        private bool fadingOut;
        private double fadeStartDsp;
        private double fadeDuration;
        private readonly List<(AudioSource Source, float InitialVol)> fadeVoices = new List<(AudioSource, float)>(10);

        private bool initialized;
        private EpicAudioFormat loadedFormat = (EpicAudioFormat)(-1);
        private readonly HashSet<AudioClip> resourceLoadedClips = new HashSet<AudioClip>();

        public bool IsPlaying => phase != PlaybackPhase.Stopped;
        public EpicAudioFormat ActiveAudioFormat => audioFormat;
        public string AudioFormatLabel => audioFormat == EpicAudioFormat.Wav ? "WAV (16-bit PCM)" : "OGG (Compact)";
        public bool IsStopping => stopRequested || fadingOut;
        public bool IsInEndingCooldown => phase == PlaybackPhase.EndingCooldown;
        public bool IsFinaleArmed => finaleRequested || endingIsFinale;
        public EpicMusicState CurrentState => currentState;
        public EpicMusicState RequestedState => requestedState;
        public int TempoModifier => tempoIndex;
        public float EffectiveBpm => bpm * TempoPitchTable[tempoIndex];
        public double BarDurationSeconds => (60.0 / Math.Max(1.0, EffectiveBpm)) * Math.Max(1, beatsPerMeasure);
        public int CurrentPhaseBar => phaseBar;
        public int CurrentCycleBars => CycleLengthForPhase(phase);
        public double NextBarDspTime => nextBarDspTime;

        public float MasterVolumeDb
        {
            get => masterDb;
            set { masterDb = Mathf.Clamp(value, -40f, 6f); RefreshAllVolumes(); }
        }

        public float ExplorationVolumeDb
        {
            get => explorationDb;
            set { explorationDb = Mathf.Clamp(value, -40f, 6f); RefreshAllVolumes(); }
        }

        public float BattleVolumeDb
        {
            get => battleDb;
            set { battleDb = Mathf.Clamp(value, -40f, 6f); RefreshAllVolumes(); }
        }

        public float MelodyVolumeDb
        {
            get => melodyDb;
            set { melodyDb = Mathf.Clamp(value, -40f, 6f); RefreshAllVolumes(); }
        }

        public float TransitionVolumeDb
        {
            get => transitionDb;
            set { transitionDb = Mathf.Clamp(value, -40f, 6f); RefreshAllVolumes(); }
        }

        public string CurrentPhaseLabel
        {
            get
            {
                switch (phase)
                {
                    case PlaybackPhase.Stopped: return "Stopped";
                    case PlaybackPhase.ExplorationIntro: return "Exploration Intro";
                    case PlaybackPhase.ExplorationSoft: return "Exploration Soft";
                    case PlaybackPhase.ExplorationLoud: return "Exploration Loud";
                    case PlaybackPhase.BattleStartBridge: return "Battle Start";
                    case PlaybackPhase.Battle1: return battle1MelodyEnabled ? "Battle 1 (+Melody)" : "Battle 1";
                    case PlaybackPhase.Battle2: return "Battle 2";
                    case PlaybackPhase.Battle3: return "Battle 3";
                    case PlaybackPhase.EndingCooldown: return endingIsFinale ? "Grand Finale" : "Ending Cadence";
                    default: return phase.ToString();
                }
            }
        }

        public double SecondsToNextExitPoint()
        {
            if (phase == PlaybackPhase.Stopped) return 0.0;
            double barSec = BarDurationSeconds;
            double toNextBar = Math.Max(0.0, nextBarDspTime - AudioSettings.dspTime);
            int barsLeft = 0;

            switch (phase)
            {
                case PlaybackPhase.ExplorationIntro:
                    barsLeft = Math.Max(0, 4 - phaseBar);
                    break;
                case PlaybackPhase.ExplorationSoft:
                case PlaybackPhase.ExplorationLoud:
                    barsLeft = phaseBar < 8 ? (8 - phaseBar) : (16 - phaseBar);
                    break;
                case PlaybackPhase.BattleStartBridge:
                    barsLeft = Math.Max(0, 1 - phaseBar);
                    break;
                case PlaybackPhase.Battle1:
                case PlaybackPhase.Battle2:
                    if (IsExploration(requestedState) || stopRequested)
                        barsLeft = phaseBar < 4 ? (4 - phaseBar) : (8 - phaseBar);
                    else
                        barsLeft = Math.Max(0, 8 - phaseBar);
                    break;
                case PlaybackPhase.Battle3:
                    if (finaleRequested)
                        barsLeft = phaseBar < 8 ? (8 - phaseBar) : (16 - phaseBar);
                    else if (requestedState != EpicMusicState.Battle3 || stopRequested)
                    {
                        if (phaseBar < 2) barsLeft = 2 - phaseBar;
                        else if (phaseBar < 10) barsLeft = 10 - phaseBar;
                        else barsLeft = 16 - phaseBar;
                    }
                    else
                        barsLeft = Math.Max(0, 16 - phaseBar);
                    break;
                case PlaybackPhase.EndingCooldown:
                    barsLeft = Math.Max(0, endingBarsRemaining);
                    break;
            }

            return toNextBar + Math.Max(0, barsLeft - 1) * barSec;
        }

        // =========================================================================
        // UNIVERSAL 1-LINE STATIC API (Mirrors Giga Interactive Music Pack)
        // =========================================================================

        public static EpicOrchestralPlayer EnsureInstance()
        {
            if (ActiveInstance != null) return ActiveInstance;
#if UNITY_2023_1_OR_NEWER
            ActiveInstance = FindFirstObjectByType<EpicOrchestralPlayer>();
#else
            ActiveInstance = FindObjectOfType<EpicOrchestralPlayer>();
#endif
            if (ActiveInstance != null) return ActiveInstance;
            var go = new GameObject("EpicOrchestralPlayer");
            ActiveInstance = go.AddComponent<EpicOrchestralPlayer>();
            return ActiveInstance;
        }

        /// <summary>
        /// Universal paste-anywhere call: starts playback if stopped, or queues a seamless
        /// bar-quantized transition to <paramref name="state"/> without restarting if already playing.
        /// </summary>
        public static void TransitionTo(EpicMusicState state, bool? melody = null, int? tempo = null, bool? withIntro = null, EpicAudioFormat? format = null)
        {
            var inst = EnsureInstance();
            if (format.HasValue) inst.SetAudioFormat(format.Value);
            if (melody.HasValue) inst.SetMelodyEnabled(melody.Value);
            if (tempo.HasValue) inst.SetTempoModifier(tempo.Value);
            if (withIntro.HasValue) inst.playIntroOnStart = withIntro.Value;

            if (!inst.IsPlaying) inst.Play(state);
            else inst.RequestState(state);
        }

        public static void TriggerFinale() => EnsureInstance().PlayFinale();
        public static void StopMusicWithEnding() => ActiveInstance?.StopWithEnding();
        public static void FadeOutMusic(float seconds = -1f) => ActiveInstance?.FadeOut(seconds);

        // =========================================================================
        // LIFECYCLE
        // =========================================================================

        private void Awake()
        {
            if (ActiveInstance == null) ActiveInstance = this;
            EnsureInitialized();
        }

        private void OnEnable()
        {
            if (ActiveInstance == null) ActiveInstance = this;
            EnsureInitialized();
        }

        private void Start()
        {
            if (playOnStart && !IsPlaying)
                Play(initialState);
        }

        private void OnDestroy()
        {
            if (ActiveInstance == this) ActiveInstance = null;
        }

        private void EnsureInitialized()
        {
            if (initialized) return;
            initialized = true;

            LoadClipsFromResourcesIfMissing();

            explorationPair = new ChannelPair(gameObject, "Ch_Exploration", ChannelKind.Exploration, outputMixerGroup);
            battlePair = new ChannelPair(gameObject, "Ch_Battle", ChannelKind.Battle, outputMixerGroup);
            melodyPair = new ChannelPair(gameObject, "Ch_Melody", ChannelKind.Melody, outputMixerGroup);
            transPair = new ChannelPair(gameObject, "Ch_Transition", ChannelKind.Transition, outputMixerGroup);
            startEndPair = new ChannelPair(gameObject, "Ch_StartEnd", ChannelKind.StartEnd, outputMixerGroup);

            allPairs.Clear();
            allPairs.Add(explorationPair);
            allPairs.Add(battlePair);
            allPairs.Add(melodyPair);
            allPairs.Add(transPair);
            allPairs.Add(startEndPair);

            RefreshAllVolumes();
        }

        private void LoadClipsFromResourcesIfMissing(bool forceReloadResourceClips = false)
        {
            string primaryRoot = audioFormat == EpicAudioFormat.Wav ? "epic_battle_wav" : "epic_battle";
            string fallbackRoot = audioFormat == EpicAudioFormat.Wav ? "epic_battle" : "epic_battle_wav";

            introExplorationClip = ResolveClip(introExplorationClip, "trans/intro_exploration", primaryRoot, fallbackRoot, forceReloadResourceClips);
            exploration1A = ResolveClip(exploration1A, "intro/exploration_1A", primaryRoot, fallbackRoot, forceReloadResourceClips);
            exploration1B = ResolveClip(exploration1B, "intro/exploration_1B", primaryRoot, fallbackRoot, forceReloadResourceClips);
            exploration2A = ResolveClip(exploration2A, "intro/exploration_2A", primaryRoot, fallbackRoot, forceReloadResourceClips);
            exploration2B = ResolveClip(exploration2B, "intro/exploration_2B", primaryRoot, fallbackRoot, forceReloadResourceClips);

            battleStartClip = ResolveClip(battleStartClip, "trans/battle_start", primaryRoot, fallbackRoot, forceReloadResourceClips);
            transSoftClip = ResolveClip(transSoftClip, "trans/trans_soft", primaryRoot, fallbackRoot, forceReloadResourceClips);
            transLoudClip = ResolveClip(transLoudClip, "trans/trans_loud", primaryRoot, fallbackRoot, forceReloadResourceClips);

            battle1A = ResolveClip(battle1A, "battle1/battle1A", primaryRoot, fallbackRoot, forceReloadResourceClips);
            battle1B = ResolveClip(battle1B, "battle1/battle1B", primaryRoot, fallbackRoot, forceReloadResourceClips);
            battle1End = ResolveClip(battle1End, "battle1/battle1_end", primaryRoot, fallbackRoot, forceReloadResourceClips);
            battle1Melody = ResolveClip(battle1Melody, "battle1/melody", primaryRoot, fallbackRoot, forceReloadResourceClips);

            battle2A = ResolveClip(battle2A, "battle2/battle2A", primaryRoot, fallbackRoot, forceReloadResourceClips);
            battle2B = ResolveClip(battle2B, "battle2/battle2B", primaryRoot, fallbackRoot, forceReloadResourceClips);
            battle2End = ResolveClip(battle2End, "battle2/battle2_end", primaryRoot, fallbackRoot, forceReloadResourceClips);

            battle3A = ResolveClip(battle3A, "battle3/battle3A", primaryRoot, fallbackRoot, forceReloadResourceClips);
            battle3B = ResolveClip(battle3B, "battle3/battle3B", primaryRoot, fallbackRoot, forceReloadResourceClips);
            battle3C = ResolveClip(battle3C, "battle3/battle3C", primaryRoot, fallbackRoot, forceReloadResourceClips);
            battle3D = ResolveClip(battle3D, "battle3/battle3D", primaryRoot, fallbackRoot, forceReloadResourceClips);
            battle3End = ResolveClip(battle3End, "battle3/battle3_end", primaryRoot, fallbackRoot, forceReloadResourceClips);
            battleFinal = ResolveClip(battleFinal, "battle3/battle_final", primaryRoot, fallbackRoot, forceReloadResourceClips);

            loadedFormat = audioFormat;
        }

        private AudioClip ResolveClip(AudioClip existing, string relativePath, string primaryRoot, string fallbackRoot, bool forceReloadResourceClips)
        {
            if (existing != null && (!forceReloadResourceClips || !resourceLoadedClips.Contains(existing)))
                return existing;

            var clip = Resources.Load<AudioClip>($"{primaryRoot}/{relativePath}");
            if (clip == null)
                clip = Resources.Load<AudioClip>($"{fallbackRoot}/{relativePath}");
            if (clip == null)
                Debug.LogWarning($"[EpicOrchestralPlayer] Could not load AudioClip at Resources/{primaryRoot}/{relativePath} (or {fallbackRoot})");
            else
                resourceLoadedClips.Add(clip);
            return clip;
        }

        /// <summary>
        /// Switches between uncompressed 16-bit PCM WAV (<c>Resources/epic_battle_wav</c>) and
        /// compact Vorbis OGG (<c>Resources/epic_battle</c>). Safe to call live during playback —
        /// all upcoming scheduled bars immediately use the chosen format.
        /// </summary>
        public void SetAudioFormat(EpicAudioFormat format)
        {
            EnsureInitialized();
            if (audioFormat == format && loadedFormat == format) return;
            audioFormat = format;
            LoadClipsFromResourcesIfMissing(forceReloadResourceClips: true);
            Report($"♫ Audio format → {AudioFormatLabel} (applies immediately to all upcoming bars)");
        }

        // =========================================================================
        // PUBLIC PLAYBACK CONTROLS
        // =========================================================================

        public void Play(EpicMusicState state)
        {
            EnsureInitialized();
            CancelFadeOut();
            StopAllSourcesImmediate();

            requestedState = state;
            currentState = state;
            stopRequested = false;
            finaleRequested = false;
            endingIsFinale = false;
            phaseBar = 0;
            endingBarsRemaining = 0;

            double startAt = AudioSettings.dspTime + 0.08;
            nextBarDspTime = startAt;

            if (IsExploration(state))
            {
                if (playIntroOnStart && introExplorationClip != null)
                {
                    phase = PlaybackPhase.ExplorationIntro;
                    Report($"▶ Start {FormatState(state)} (with 4-bar Exploration Intro @ {EffectiveBpm:F1} BPM)");
                }
                else
                {
                    phase = state == EpicMusicState.ExplorationSoft
                        ? PlaybackPhase.ExplorationSoft
                        : PlaybackPhase.ExplorationLoud;
                    Report($"▶ Start {FormatState(state)} directly @ {EffectiveBpm:F1} BPM");
                }
            }
            else
            {
                if (playIntroOnStart && battleStartClip != null)
                {
                    phase = PlaybackPhase.BattleStartBridge;
                    Report($"▶ Start {FormatState(state)} (with 1-bar Battle Start pickup @ {EffectiveBpm:F1} BPM)");
                }
                else
                {
                    phase = PhaseForState(state);
                    Report($"▶ Start {FormatState(state)} directly @ {EffectiveBpm:F1} BPM");
                }
            }

            StateChanged?.Invoke(currentState);
            // Schedule bar 0 immediately so audio begins cleanly right at startAt.
            ScheduleCurrentBar(nextBarDspTime);
            nextBarDspTime += BarDurationSeconds;
        }

        public void RequestState(EpicMusicState next)
        {
            EnsureInitialized();
            if (!IsPlaying || fadingOut)
            {
                Play(next);
                return;
            }

            bool changed = requestedState != next || stopRequested || finaleRequested;
            requestedState = next;
            stopRequested = false;
            finaleRequested = false;

            if (changed)
                Report($"→ Requested {FormatState(next)} (current: {CurrentPhaseLabel}, bar {phaseBar}/{Math.Max(1, CurrentCycleBars)})");
        }

        public void SetMelodyEnabled(bool enabled)
        {
            if (battle1MelodyEnabled == enabled) return;
            battle1MelodyEnabled = enabled;
            Report(enabled ? "♪ Battle 1 Melody layer armed (plays on next 2-bar Battle 1 beat)" : "♪ Battle 1 Melody layer muted");
        }

        public void PlayFinale()
        {
            EnsureInitialized();
            if (!IsPlaying || fadingOut)
            {
                CancelFadeOut();
                StopAllSourcesImmediate();
                requestedState = EpicMusicState.Battle3;
                currentState = EpicMusicState.Battle3;
                stopRequested = false;
                finaleRequested = true;
                endingIsFinale = true;
                phase = PlaybackPhase.EndingCooldown;
                phaseBar = 0;
                endingBarsRemaining = 6;
                nextBarDspTime = AudioSettings.dspTime + 0.08;
                ScheduleClip(startEndPair, battleFinal, nextBarDspTime, "Grand Finale");
                nextBarDspTime += BarDurationSeconds;
                StateChanged?.Invoke(currentState);
                return;
            }

            finaleRequested = true;
            if (phase != PlaybackPhase.EndingCooldown)
                stopRequested = false;

            if (phase == PlaybackPhase.Battle3)
                Report($"★ Grand Finale armed (will launch battle_final on bar {(phaseBar < 8 ? 8 : 16)} of Battle 3)");
            else if (phase == PlaybackPhase.Battle1 || phase == PlaybackPhase.Battle2)
                Report($"★ Grand Finale armed (will launch battle_final at bar 8 of {CurrentPhaseLabel})");
            else if (phase == PlaybackPhase.EndingCooldown && !endingIsFinale)
                Report("★ Grand Finale armed (will launch battle_final as soon as the current cadence resolves)");
            else
                Report("★ Grand Finale armed (will launch battle_final at next musical boundary)");
        }

        public void StopWithEnding()
        {
            if (!IsPlaying || fadingOut) return;
            stopRequested = true;
            finaleRequested = false;
            Report($"■ Stop w/ Ending armed (finishing {CurrentPhaseLabel} at next natural cadence)");
        }

        public void FadeOut(float customSeconds = -1f)
        {
            if (!IsPlaying && !fadingOut) return;
            double dur = customSeconds > 0f ? customSeconds : Math.Max(0.05f, fadeOutSeconds);
            phase = PlaybackPhase.Stopped;
            stopRequested = false;
            finaleRequested = false;
            endingIsFinale = false;
            pendingVoices.Clear();

            fadeVoices.Clear();
            foreach (var pair in allPairs)
            {
                pair.ForEach(src =>
                {
                    if (src != null && src.isPlaying)
                        fadeVoices.Add((src, src.volume));
                });
            }

            if (fadeVoices.Count == 0)
            {
                fadingOut = false;
                Report("↘ Faded out (already silent)");
                return;
            }

            fadingOut = true;
            fadeStartDsp = AudioSettings.dspTime;
            fadeDuration = dur;
            Report($"↘ Fading out over {dur:F1}s");
        }

        public void StopImmediately()
        {
            CancelFadeOut();
            StopAllSourcesImmediate();
            phase = PlaybackPhase.Stopped;
            stopRequested = false;
            finaleRequested = false;
            endingIsFinale = false;
            phaseBar = 0;
            endingBarsRemaining = 0;
        }

        public void SetTempoModifier(int index)
        {
            int clamped = Mathf.Clamp(index, 0, TempoPitchTable.Length - 1);
            if (tempoIndex == clamped) return;

            float prevPitch = TempoPitchTable[tempoIndex];
            float nextPitch = TempoPitchTable[clamped];
            tempoIndex = clamped;

            double now = AudioSettings.dspTime;
            double ratio = prevPitch / nextPitch;

            if (IsPlaying)
            {
                if (nextBarDspTime > now)
                    nextBarDspTime = now + (nextBarDspTime - now) * ratio;

                foreach (var pair in allPairs)
                {
                    pair.ForEach(src =>
                    {
                        if (src != null) src.pitch = nextPitch;
                    });
                }

                // Reschedule any lookahead voices not yet audible so they stay locked to the new tempo grid.
                for (int i = pendingVoices.Count - 1; i >= 0; i--)
                {
                    var v = pendingVoices[i];
                    if (v.Source == null || v.StartDsp <= now)
                    {
                        pendingVoices.RemoveAt(i);
                        continue;
                    }
                    double newStart = now + (v.StartDsp - now) * ratio;
                    v.Source.Stop();
                    v.Source.pitch = nextPitch;
                    v.Source.PlayScheduled(newStart);
                    v.StartDsp = newStart;
                }
            }

            Report($"♩ Tempo → {TempoLabels[tempoIndex]} ({EffectiveBpm:F1} BPM, pitch {nextPitch:F3}x)");
        }

        public void ResetMixTrims()
        {
            masterDb = 0f;
            explorationDb = 0f;
            battleDb = 0f;
            melodyDb = 0f;
            transitionDb = 0f;
            RefreshAllVolumes();
            Report("Mixer trims reset to 0.0 dB");
        }

        // =========================================================================
        // UPDATE LOOP: METRONOME + FADES + OPTIONAL INPUT / PROXIMITY
        // =========================================================================

        private void Update()
        {
            UpdateFadeOut();
            if (enableKeyboardShortcuts) PollLegacyKeyboardShortcuts();

            if (!IsPlaying) return;

            double now = AudioSettings.dspTime;
            PrunePendingVoices(now);

            // Guard against Unity Editor pauses / window drags causing past-scheduled bursts
            if (nextBarDspTime < now - 0.05)
                nextBarDspTime = now + 0.05;

            // Sample-accurate lookahead scheduling loop
            int safety = 0;
            while (IsPlaying && now + ScheduleLeadSeconds >= nextBarDspTime && safety++ < 2)
            {
                if (playerTransform != null) EvaluateProximityTargets();
                AdvanceBarAndSchedule(nextBarDspTime);
                if (IsPlaying) nextBarDspTime += BarDurationSeconds;
            }
        }

        private void AdvanceBarAndSchedule(double barDspTime)
        {
            phaseBar++;
            ScheduleCurrentBar(barDspTime);
        }

        /// <summary>
        /// Exact bar-by-bar musical state machine replicating every phrase, pickup, cadence,
        /// and natural reverb-tail overlap of <c>audio.cs</c> with zero deadlocks.
        /// </summary>
        private void ScheduleCurrentBar(double barTime)
        {
            switch (phase)
            {
                case PlaybackPhase.ExplorationIntro:
                    StepExplorationIntro(barTime);
                    break;
                case PlaybackPhase.ExplorationSoft:
                    StepExplorationSoft(barTime);
                    break;
                case PlaybackPhase.ExplorationLoud:
                    StepExplorationLoud(barTime);
                    break;
                case PlaybackPhase.BattleStartBridge:
                    StepBattleStartBridge(barTime);
                    break;
                case PlaybackPhase.Battle1:
                    StepBattle1(barTime);
                    break;
                case PlaybackPhase.Battle2:
                    StepBattle2(barTime);
                    break;
                case PlaybackPhase.Battle3:
                    StepBattle3(barTime);
                    break;
                case PlaybackPhase.EndingCooldown:
                    StepEndingCooldown(barTime);
                    break;
            }
        }

        private void StepExplorationIntro(double barTime)
        {
            if (phaseBar == 0)
            {
                ScheduleClip(startEndPair, introExplorationClip, barTime, "Intro (4 bars)");
                return;
            }

            if (phaseBar == 3 && !stopRequested && !finaleRequested && requestedState == EpicMusicState.ExplorationLoud)
            {
                ScheduleClip(transPair, transSoftClip, barTime, "Pickup -> Exploration Loud");
                return;
            }

            if (phaseBar >= 4)
            {
                if (stopRequested)
                {
                    EnterCooldown(1, isFinale: false, "Intro tail");
                }
                else if (finaleRequested)
                {
                    LaunchGrandFinale(barTime);
                }
                else if (IsExploration(requestedState))
                {
                    EnterPhase(requestedState == EpicMusicState.ExplorationSoft
                        ? PlaybackPhase.ExplorationSoft
                        : PlaybackPhase.ExplorationLoud, requestedState, barTime);
                }
                else
                {
                    EnterBattleStartBridge(barTime);
                }
            }
        }

        private void StepExplorationSoft(double barTime)
        {
            if (phaseBar == 0)
            {
                ScheduleClip(explorationPair, exploration1A, barTime, "Exploration Soft A (8 bars)");
                return;
            }

            bool leaving = stopRequested || finaleRequested || requestedState != EpicMusicState.ExplorationSoft;

            if (phaseBar == 7 && leaving && !stopRequested)
            {
                ScheduleClip(transPair, transSoftClip, barTime, "Pickup out of Exploration Soft");
                return;
            }

            if (phaseBar == 8)
            {
                if (!leaving)
                {
                    ScheduleClip(explorationPair, exploration1B, barTime, "Exploration Soft B (8 bars)");
                }
                else
                {
                    ExitExploration(barTime);
                }
                return;
            }

            if (phaseBar == 15 && leaving && !stopRequested)
            {
                ScheduleClip(transPair, transSoftClip, barTime, "Pickup out of Exploration Soft");
                return;
            }

            if (phaseBar >= 16)
            {
                if (!leaving)
                {
                    phaseBar = 0;
                    ScheduleClip(explorationPair, exploration1A, barTime, "Exploration Soft A (loop)");
                }
                else
                {
                    ExitExploration(barTime);
                }
            }
        }

        private void StepExplorationLoud(double barTime)
        {
            if (phaseBar == 0)
            {
                ScheduleClip(explorationPair, exploration2A, barTime, "Exploration Loud A (8 bars)");
                return;
            }

            bool leaving = stopRequested || finaleRequested || requestedState != EpicMusicState.ExplorationLoud;

            if (phaseBar == 7 && leaving && !stopRequested)
            {
                ScheduleClip(transPair, transSoftClip, barTime, "Pickup out of Exploration Loud");
                return;
            }

            if (phaseBar == 8)
            {
                if (!leaving)
                {
                    ScheduleClip(explorationPair, exploration2B, barTime, "Exploration Loud B (8 bars)");
                }
                else
                {
                    ExitExploration(barTime);
                }
                return;
            }

            // Original audio.cs line 554: trans_soft always punctuates bar 15 of Exploration Loud
            if (phaseBar == 15 && !stopRequested)
            {
                ScheduleClip(transPair, transSoftClip, barTime, leaving ? "Pickup out of Exploration Loud" : "Exploration Loud cycle pickup");
                return;
            }

            if (phaseBar >= 16)
            {
                if (!leaving)
                {
                    phaseBar = 0;
                    ScheduleClip(explorationPair, exploration2A, barTime, "Exploration Loud A (loop)");
                }
                else
                {
                    ExitExploration(barTime);
                }
            }
        }

        private void ExitExploration(double barTime)
        {
            if (stopRequested)
            {
                EnterCooldown(1, isFinale: false, "Exploration natural reverb tail");
            }
            else if (finaleRequested)
            {
                LaunchGrandFinale(barTime);
            }
            else if (IsExploration(requestedState))
            {
                EnterPhase(requestedState == EpicMusicState.ExplorationSoft
                    ? PlaybackPhase.ExplorationSoft
                    : PlaybackPhase.ExplorationLoud, requestedState, barTime);
            }
            else
            {
                EnterBattleStartBridge(barTime);
            }
        }

        private void EnterBattleStartBridge(double barTime)
        {
            phase = PlaybackPhase.BattleStartBridge;
            phaseBar = 0;
            ScheduleClip(startEndPair, battleStartClip, barTime, $"Battle Start bridge -> {FormatState(requestedState)}");
        }

        private void StepBattleStartBridge(double barTime)
        {
            if (phaseBar == 0)
            {
                ScheduleClip(startEndPair, battleStartClip, barTime, $"Battle Start pickup -> {FormatState(requestedState)}");
                return;
            }

            if (phaseBar >= 1)
            {
                if (stopRequested)
                {
                    EnterCooldown(1, isFinale: false, "Battle Start tail");
                }
                else if (finaleRequested)
                {
                    LaunchGrandFinale(barTime);
                }
                else if (IsExploration(requestedState))
                {
                    EnterPhase(requestedState == EpicMusicState.ExplorationSoft
                        ? PlaybackPhase.ExplorationSoft
                        : PlaybackPhase.ExplorationLoud, requestedState, barTime);
                }
                else
                {
                    EnterPhase(PhaseForState(requestedState), requestedState, barTime);
                }
            }
        }

        private void StepBattle1(double barTime)
        {
            bool leavingBattleCompletely = !finaleRequested && (stopRequested || IsExploration(requestedState));
            bool switchingBattle = !leavingBattleCompletely && !finaleRequested && requestedState != EpicMusicState.Battle1;

            if (phaseBar == 0)
            {
                ScheduleClip(battlePair, battle1A, barTime, "Battle 1A (1/2)");
                MaybeScheduleBattle1Melody(barTime);
                return;
            }

            if (phaseBar == 2)
            {
                ScheduleClip(battlePair, battle1A, barTime, "Battle 1A (2/2)");
                MaybeScheduleBattle1Melody(barTime);
                return;
            }

            if (phaseBar == 4)
            {
                if (leavingBattleCompletely)
                {
                    ScheduleClip(startEndPair, battle1End, barTime, "Battle 1 Ending (2 bars)");
                    EnterCooldown(2, isFinale: false, "Battle 1 Ending");
                    return;
                }
                ScheduleClip(battlePair, battle1B, barTime, "Battle 1B (1/2)");
                MaybeScheduleBattle1Melody(barTime);
                return;
            }

            if (phaseBar == 6)
            {
                ScheduleClip(battlePair, battle1B, barTime, "Battle 1B (2/2)");
                MaybeScheduleBattle1Melody(barTime);
                return;
            }

            if (phaseBar == 7)
            {
                if (switchingBattle || finaleRequested)
                    ScheduleClip(transPair, transLoudClip, barTime, $"Loud pickup -> {(finaleRequested ? "Grand Finale" : FormatState(requestedState))}");
                else if (!leavingBattleCompletely)
                    ScheduleClip(transPair, transSoftClip, barTime, "Battle 1 loop pickup");
                return;
            }

            if (phaseBar >= 8)
            {
                if (finaleRequested)
                {
                    LaunchGrandFinale(barTime);
                }
                else if (leavingBattleCompletely)
                {
                    ScheduleClip(startEndPair, battle1End, barTime, "Battle 1 Ending (2 bars)");
                    EnterCooldown(2, isFinale: false, "Battle 1 Ending");
                }
                else if (switchingBattle)
                {
                    EnterPhase(PhaseForState(requestedState), requestedState, barTime);
                }
                else
                {
                    phaseBar = 0;
                    ScheduleClip(battlePair, battle1A, barTime, "Battle 1A (loop 1/2)");
                    MaybeScheduleBattle1Melody(barTime);
                }
            }
        }

        private void MaybeScheduleBattle1Melody(double barTime)
        {
            if (battle1MelodyEnabled && battle1Melody != null)
                ScheduleClip(melodyPair, battle1Melody, barTime, "Battle 1 Melody overlay");
        }

        private void StepBattle2(double barTime)
        {
            bool leavingBattleCompletely = !finaleRequested && (stopRequested || IsExploration(requestedState));
            bool switchingBattle = !leavingBattleCompletely && !finaleRequested && requestedState != EpicMusicState.Battle2;

            if (phaseBar == 0)
            {
                ScheduleClip(battlePair, battle2A, barTime, "Battle 2A (1/2)");
                return;
            }

            if (phaseBar == 2)
            {
                ScheduleClip(battlePair, battle2A, barTime, "Battle 2A (2/2)");
                return;
            }

            if (phaseBar == 4)
            {
                if (leavingBattleCompletely)
                {
                    ScheduleClip(startEndPair, battle2End, barTime, "Battle 2 Ending (4 bars)");
                    EnterCooldown(4, isFinale: false, "Battle 2 Ending");
                    return;
                }
                ScheduleClip(battlePair, battle2B, barTime, "Battle 2B (1/2)");
                return;
            }

            if (phaseBar == 6)
            {
                ScheduleClip(battlePair, battle2B, barTime, "Battle 2B (2/2)");
                return;
            }

            if (phaseBar == 7)
            {
                if (switchingBattle || finaleRequested)
                    ScheduleClip(transPair, transLoudClip, barTime, $"Loud pickup -> {(finaleRequested ? "Grand Finale" : FormatState(requestedState))}");
                else if (!leavingBattleCompletely)
                    ScheduleClip(transPair, transSoftClip, barTime, "Battle 2 loop pickup");
                return;
            }

            if (phaseBar >= 8)
            {
                if (finaleRequested)
                {
                    LaunchGrandFinale(barTime);
                }
                else if (leavingBattleCompletely)
                {
                    ScheduleClip(startEndPair, battle2End, barTime, "Battle 2 Ending (4 bars)");
                    EnterCooldown(4, isFinale: false, "Battle 2 Ending");
                }
                else if (switchingBattle)
                {
                    EnterPhase(PhaseForState(requestedState), requestedState, barTime);
                }
                else
                {
                    phaseBar = 0;
                    ScheduleClip(battlePair, battle2A, barTime, "Battle 2A (loop 1/2)");
                }
            }
        }

        private void StepBattle3(double barTime)
        {
            bool leavingBattle3 = (stopRequested || requestedState != EpicMusicState.Battle3) && !finaleRequested;

            switch (phaseBar)
            {
                case 0:
                    ScheduleClip(battlePair, battle3A, barTime, "Battle 3A (phrase 1/8)");
                    break;
                case 2:
                    if (leavingBattle3)
                    {
                        ScheduleClip(startEndPair, battle3End, barTime, "Battle 3 Ending");
                        EnterCooldown(stopRequested ? 4 : 3, isFinale: false, "Battle 3 Ending");
                    }
                    else
                    {
                        ScheduleClip(battlePair, battle3A, barTime, "Battle 3A (phrase 2/8)");
                    }
                    break;
                case 4:
                    ScheduleClip(battlePair, battle3B, barTime, "Battle 3B (phrase 3/8)");
                    break;
                case 6:
                    ScheduleClip(battlePair, battle3C, barTime, "Battle 3C (phrase 4/8)");
                    break;
                case 8:
                    if (finaleRequested)
                    {
                        LaunchGrandFinale(barTime);
                    }
                    else
                    {
                        ScheduleClip(battlePair, battle3A, barTime, "Battle 3A (phrase 5/8)");
                    }
                    break;
                case 10:
                    if (leavingBattle3)
                    {
                        ScheduleClip(startEndPair, battle3End, barTime, "Battle 3 Ending");
                        EnterCooldown(stopRequested ? 4 : 3, isFinale: false, "Battle 3 Ending");
                    }
                    else
                    {
                        ScheduleClip(battlePair, battle3A, barTime, "Battle 3A (phrase 6/8)");
                    }
                    break;
                case 12:
                    ScheduleClip(battlePair, battle3A, barTime, "Battle 3A (phrase 7/8)");
                    break;
                case 14:
                    ScheduleClip(battlePair, battle3D, barTime, "Battle 3D (phrase 8/8)");
                    break;
                case 15:
                    if (!leavingBattle3 && !finaleRequested)
                        ScheduleClip(transPair, transLoudClip, barTime, "Battle 3 loop loud pickup");
                    break;
                default:
                    if (phaseBar >= 16)
                    {
                        if (finaleRequested)
                        {
                            LaunchGrandFinale(barTime);
                        }
                        else if (leavingBattle3)
                        {
                            ScheduleClip(startEndPair, battle3End, barTime, "Battle 3 Ending");
                            EnterCooldown(stopRequested ? 4 : 3, isFinale: false, "Battle 3 Ending");
                        }
                        else
                        {
                            phaseBar = 0;
                            ScheduleClip(battlePair, battle3A, barTime, "Battle 3A (loop 1/8)");
                        }
                    }
                    break;
            }
        }

        private void LaunchGrandFinale(double barTime)
        {
            finaleRequested = false;
            stopRequested = true;
            ScheduleClip(startEndPair, battleFinal, barTime, "★ GRAND FINALE (battle_final, 6 bars)");
            EnterCooldown(6, isFinale: true, "Grand Finale");
        }

        private void EnterCooldown(int bars, bool isFinale, string reason)
        {
            phase = PlaybackPhase.EndingCooldown;
            phaseBar = 0;
            endingBarsRemaining = Math.Max(1, bars);
            endingIsFinale = isFinale;
            string nextInfo = (stopRequested || isFinale) ? "stopping cleanly" : $"next: {FormatState(requestedState)}";
            Report($"↳ {reason} resolving ({endingBarsRemaining} bar{(endingBarsRemaining == 1 ? "" : "s")}, {nextInfo})");
        }

        private void StepEndingCooldown(double barTime)
        {
            endingBarsRemaining--;
            if (endingBarsRemaining > 0) return;

            bool wasFinale = endingIsFinale;
            endingIsFinale = false;

            if (finaleRequested && !wasFinale)
            {
                LaunchGrandFinale(barTime);
                return;
            }

            if (stopRequested || wasFinale)
            {
                phase = PlaybackPhase.Stopped;
                stopRequested = false;
                finaleRequested = false;
                Report(wasFinale ? "★ Grand Finale complete — playback stopped cleanly." : "■ Ending cadence complete — playback stopped cleanly.");
                return;
            }

            // Transition seamlessly into the newly requested section after the ending cadence resolved!
            if (IsExploration(requestedState))
            {
                if (playIntroOnStart && introExplorationClip != null)
                {
                    phase = PlaybackPhase.ExplorationIntro;
                    phaseBar = 0;
                    currentState = requestedState;
                    StateChanged?.Invoke(currentState);
                    ScheduleCurrentBar(barTime);
                }
                else
                {
                    EnterPhase(requestedState == EpicMusicState.ExplorationSoft
                        ? PlaybackPhase.ExplorationSoft
                        : PlaybackPhase.ExplorationLoud, requestedState, barTime);
                }
            }
            else
            {
                EnterBattleStartBridge(barTime);
            }
        }

        private void EnterPhase(PlaybackPhase nextPhase, EpicMusicState nextState, double barTime)
        {
            phase = nextPhase;
            phaseBar = 0;
            bool stateChanged = currentState != nextState;
            currentState = nextState;
            if (stateChanged) StateChanged?.Invoke(currentState);
            ScheduleCurrentBar(barTime);
        }

        // =========================================================================
        // AUDIO SCHEDULING & VOLUME HELPERS
        // =========================================================================

        private void ScheduleClip(ChannelPair pair, AudioClip clip, double startDspTime, string label)
        {
            if (pair == null || clip == null) return;
            var src = pair.Next();
            src.Stop();
            src.clip = clip;
            src.pitch = TempoPitchTable[tempoIndex];
            src.volume = GainForChannel(pair.Kind);
            src.PlayScheduled(startDspTime);

            pendingVoices.Add(new ScheduledVoice
            {
                Source = src,
                StartDsp = startDspTime,
                EndDsp = startDspTime + clip.length / Math.Max(0.1f, src.pitch),
            });

            Report($"Bar {phaseBar:D2} | {label}  [{clip.name}]");
        }

        private float GainForChannel(ChannelKind kind)
        {
            float chDb;
            switch (kind)
            {
                case ChannelKind.Exploration: chDb = explorationDb; break;
                case ChannelKind.Battle: chDb = battleDb; break;
                case ChannelKind.Melody: chDb = melodyDb; break;
                case ChannelKind.Transition:
                case ChannelKind.StartEnd: chDb = transitionDb; break;
                default: chDb = 0f; break;
            }
            float totalDb = masterDb + chDb;
            if (masterDb <= -39.5f || chDb <= -39.5f) return 0f;
            return Mathf.Pow(10f, totalDb / 20f);
        }

        private void RefreshAllVolumes()
        {
            if (fadingOut) return;
            foreach (var pair in allPairs)
            {
                float vol = GainForChannel(pair.Kind);
                pair.ForEach(src =>
                {
                    if (src != null) src.volume = vol;
                });
            }
        }

        private void UpdateFadeOut()
        {
            if (!fadingOut) return;
            float remaining = Mathf.Clamp01((float)(1.0 - (AudioSettings.dspTime - fadeStartDsp) / Math.Max(0.05, fadeDuration)));
            float gain = remaining * Mathf.Sqrt(remaining);

            for (int i = 0; i < fadeVoices.Count; i++)
            {
                var (src, initialVol) = fadeVoices[i];
                if (src != null) src.volume = initialVol * gain;
            }

            if (remaining <= 0f)
            {
                StopAllSourcesImmediate();
                fadingOut = false;
                fadeVoices.Clear();
                RefreshAllVolumes();
                Report("■ Fade out complete.");
            }
        }

        private void CancelFadeOut()
        {
            fadingOut = false;
            fadeVoices.Clear();
        }

        private void StopAllSourcesImmediate()
        {
            pendingVoices.Clear();
            foreach (var pair in allPairs)
            {
                pair.ForEach(src =>
                {
                    if (src != null) src.Stop();
                });
            }
            RefreshAllVolumes();
        }

        private void PrunePendingVoices(double now)
        {
            for (int i = pendingVoices.Count - 1; i >= 0; i--)
                if (pendingVoices[i].StartDsp <= now)
                    pendingVoices.RemoveAt(i);
        }

        // =========================================================================
        // OPTIONAL PROXIMITY DRIVER & LEGACY KEYBOARD SHORTCUTS
        // =========================================================================

        private void EvaluateProximityTargets()
        {
            if (playerTransform == null) return;
            Vector3 p = playerTransform.position;

            float bestDist = float.MaxValue;
            int bestIndex = -1;

            ConsiderTarget(p, softExplorationTarget, 0, ref bestDist, ref bestIndex);
            ConsiderTarget(p, loudExplorationTarget, 1, ref bestDist, ref bestIndex);
            ConsiderTarget(p, battleStartImmediateTarget, 2, ref bestDist, ref bestIndex);
            ConsiderTarget(p, battle1Target, 3, ref bestDist, ref bestIndex);
            ConsiderTarget(p, battle2Target, 4, ref bestDist, ref bestIndex);
            ConsiderTarget(p, battle3Target, 5, ref bestDist, ref bestIndex);
            ConsiderTarget(p, battleFinalTarget, 6, ref bestDist, ref bestIndex);

            if (bestIndex < 0 || bestDist >= triggerSensitivity) return;

            switch (bestIndex)
            {
                case 0: RequestState(EpicMusicState.ExplorationSoft); break;
                case 1: RequestState(EpicMusicState.ExplorationLoud); break;
                case 2:
                case 3: RequestState(EpicMusicState.Battle1); break;
                case 4: RequestState(EpicMusicState.Battle2); break;
                case 5: RequestState(EpicMusicState.Battle3); break;
                case 6: if (!finaleRequested) PlayFinale(); break;
            }
        }

        private static void ConsiderTarget(Vector3 playerPos, Transform target, int index, ref float bestDist, ref int bestIndex)
        {
            if (target == null) return;
            float d = Vector3.Distance(playerPos, target.position);
            if (d < bestDist)
            {
                bestDist = d;
                bestIndex = index;
            }
        }

        private void PollLegacyKeyboardShortcuts()
        {
#if ENABLE_LEGACY_INPUT_MANAGER || !ENABLE_INPUT_SYSTEM
            if (Input.GetKeyDown(KeyCode.Z)) RequestState(EpicMusicState.ExplorationSoft);
            else if (Input.GetKeyDown(KeyCode.E)) RequestState(EpicMusicState.ExplorationLoud);
            else if (Input.GetKeyDown(KeyCode.R)) Play(EpicMusicState.Battle1);
            else if (Input.GetKeyDown(KeyCode.T)) RequestState(EpicMusicState.Battle1);
            else if (Input.GetKeyDown(KeyCode.Y)) RequestState(EpicMusicState.Battle2);
            else if (Input.GetKeyDown(KeyCode.U)) RequestState(EpicMusicState.Battle3);
            else if (Input.GetKeyDown(KeyCode.F)) PlayFinale();
            else if (Input.GetKeyDown(KeyCode.M)) SetMelodyEnabled(true);
            else if (Input.GetKeyDown(KeyCode.L)) SetMelodyEnabled(false);
#endif
        }

        // =========================================================================
        // STATIC HELPERS
        // =========================================================================

        public static string FormatState(EpicMusicState state)
        {
            int idx = (int)state;
            return idx >= 0 && idx < StateDisplayNames.Length ? StateDisplayNames[idx] : state.ToString();
        }

        private static bool IsExploration(EpicMusicState state) =>
            state == EpicMusicState.ExplorationSoft || state == EpicMusicState.ExplorationLoud;

        private static PlaybackPhase PhaseForState(EpicMusicState state)
        {
            switch (state)
            {
                case EpicMusicState.ExplorationSoft: return PlaybackPhase.ExplorationSoft;
                case EpicMusicState.ExplorationLoud: return PlaybackPhase.ExplorationLoud;
                case EpicMusicState.Battle1: return PlaybackPhase.Battle1;
                case EpicMusicState.Battle2: return PlaybackPhase.Battle2;
                case EpicMusicState.Battle3: return PlaybackPhase.Battle3;
                default: return PlaybackPhase.ExplorationSoft;
            }
        }

        private static int CycleLengthForPhase(PlaybackPhase p)
        {
            switch (p)
            {
                case PlaybackPhase.ExplorationIntro: return 4;
                case PlaybackPhase.ExplorationSoft:
                case PlaybackPhase.ExplorationLoud:
                case PlaybackPhase.Battle3: return 16;
                case PlaybackPhase.Battle1:
                case PlaybackPhase.Battle2: return 8;
                case PlaybackPhase.BattleStartBridge: return 1;
                default: return 1;
            }
        }

        private void Report(string line) => Decision?.Invoke(line);
    }
}
