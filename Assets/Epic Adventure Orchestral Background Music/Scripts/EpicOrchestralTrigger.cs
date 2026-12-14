using System.Collections.Generic;
using UnityEngine;

namespace Marma.EpicOrchestral
{
    /// <summary>
    /// Zero-code, self-contained 3D/2D music zone trigger for Epic Adventure Orchestral Background Music.
    /// Automatically finds or creates an <see cref="EpicOrchestralPlayer"/> at Play time so dropping a
    /// generated Trigger prefab into any scene launches the audio directly with zero manual wiring.
    /// Supports priority stacking, exit restoration, doorway debounce, and Scene View wireframe gizmos.
    /// </summary>
    [AddComponentMenu("Epic Orchestral/Epic Orchestral Trigger")]
    public sealed class EpicOrchestralTrigger : MonoBehaviour
    {
        public enum TriggerAction
        {
            [Tooltip("Launch or smoothly transition to Target State and push onto the priority zone stack.")]
            PlayOrTransition = 0,
            [Tooltip("Arm and play the 6-bar battle_final Grand Finale cadence.")]
            PlayFinale = 1,
            [Tooltip("Finish the current section with its musical ending cadence.")]
            StopWithEnding = 2,
            [Tooltip("Smoothly fade out the active music.")]
            FadeOut = 3,
        }

        [Header("Target Music (Self-Contained — Launches Audio Directly)")]
        [Tooltip("Optional explicit player. If left empty, automatically finds or creates an EpicOrchestralPlayer at Play time.")]
        public EpicOrchestralPlayer player;
        public TriggerAction action = TriggerAction.PlayOrTransition;
        public EpicMusicState targetState = EpicMusicState.ExplorationSoft;
        [Tooltip("Choose uncompressed 16-bit PCM WAV or compact OGG Vorbis clips.")]
        public EpicAudioFormat audioFormat = EpicAudioFormat.Wav;
        [Tooltip("Enable the melodic overlay during Battle 1.")]
        public bool battle1Melody;
        [Range(0, 2), Tooltip("0 = Slower (-2 st), 1 = Normal (150 BPM), 2 = Faster (+2 st).")]
        public int tempoModifier = 1;
        [Tooltip("Play the 4-bar Exploration Intro or 1-bar Battle Start pickup when starting from silence.")]
        public bool playIntroOnStart = true;

        [Header("Optional Mix Trims (dB)")]
        public bool applyMixTrims;
        [Range(-40f, 6f)] public float masterVolumeDb;
        [Range(-40f, 6f)] public float explorationVolumeDb;
        [Range(-40f, 6f)] public float battleVolumeDb;
        [Range(-40f, 6f)] public float melodyVolumeDb;
        [Range(-40f, 6f)] public float transitionVolumeDb;

        [Header("Priority & Activation")]
        [Tooltip("Higher priority zones override lower priority overlapping zones (e.g. Boss Room = 10 inside Dungeon = 1).")]
        public int priority = 1;
        public bool triggerOnColliderEnter = true;
        public bool triggerOnEnable;
        public bool oneShot;
        [Tooltip("Optional explicit Player Transform. If left empty, matches any collider whose GameObject or parent has Player Tag.")]
        public Transform acceptedPlayer;
        public string playerTag = "Player";

        [Header("Exit Behavior")]
        [Tooltip("When the player exits this zone, restore the highest-priority remaining active trigger (or Exit Fallback State if enabled).")]
        public bool restoreOnExit = true;
        public bool useExitFallbackState;
        public EpicMusicState exitFallbackState = EpicMusicState.ExplorationSoft;
        [Tooltip("Instead of restoring a previous zone, smoothly end the music with its cadence when exiting the last zone.")]
        public bool stopWithEndingOnExit;
        [Min(0f), Tooltip("Delay before applying exit transition to avoid jitter when straddling a doorway.")]
        public float exitDebounceSeconds = 0.25f;

        [Header("Scene Gizmo")]
        public Color gizmoColor = new Color(0.18f, 0.85f, 0.95f, 0.85f);

        private static readonly List<EpicOrchestralTrigger> ActiveStack = new List<EpicOrchestralTrigger>();
        private static EpicOrchestralTrigger CurrentlyApplied;

        private readonly HashSet<Component> occupants = new HashSet<Component>();
        private bool consumed;
        private bool previewing;
        private float pendingExitAt = -1f;

        public bool IsActive => previewing || occupants.Count > 0;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            ActiveStack.Clear();
            CurrentlyApplied = null;
        }

        private EpicOrchestralPlayer ResolvePlayer(bool createIfMissing)
        {
            if (player != null) return player;
            if (EpicOrchestralPlayer.ActiveInstance != null && EpicOrchestralPlayer.ActiveInstance.isActiveAndEnabled)
                return EpicOrchestralPlayer.ActiveInstance;
#if UNITY_2023_1_OR_NEWER
            var found = FindFirstObjectByType<EpicOrchestralPlayer>();
#else
            var found = FindObjectOfType<EpicOrchestralPlayer>();
#endif
            if (found != null) return found;
            if (createIfMissing && Application.isPlaying && isActiveAndEnabled)
                return EpicOrchestralPlayer.EnsureInstance();
            return null;
        }

        private void OnEnable()
        {
            if (triggerOnEnable) Activate();
        }

        private void OnDisable()
        {
            occupants.Clear();
            previewing = false;
            pendingExitAt = -1f;
            DeactivateImmediate();
        }

        private void Update()
        {
            if (occupants.Count > 0)
            {
                occupants.RemoveWhere(IsInactive);
                if (occupants.Count == 0 && !previewing && pendingExitAt < 0f)
                    ScheduleExit();
            }

            if (pendingExitAt >= 0f && Time.unscaledTime >= pendingExitAt)
            {
                pendingExitAt = -1f;
                if (!IsActive) DeactivateImmediate();
            }
        }

        /// <summary>
        /// Public entry point for UnityEvents, Timeline Signals, Dialogue hooks, or C# scripts.
        /// Automatically creates an <see cref="EpicOrchestralPlayer"/> if none exists in the scene yet.
        /// </summary>
        public void Activate()
        {
            if (oneShot && consumed) return;
            consumed = true;
            pendingExitAt = -1f;

            if (action == TriggerAction.PlayFinale)
            {
                ActiveStack.Clear();
                CurrentlyApplied = null;
                var finalePlayer = ResolvePlayer(createIfMissing: true);
                if (finalePlayer != null)
                {
                    ApplyMixSettings(finalePlayer);
                    finalePlayer.PlayFinale();
                }
                return;
            }

            if (action == TriggerAction.StopWithEnding)
            {
                ActiveStack.Clear();
                CurrentlyApplied = null;
                var stopPlayer = ResolvePlayer(createIfMissing: false);
                if (stopPlayer != null) stopPlayer.StopWithEnding();
                return;
            }

            if (action == TriggerAction.FadeOut)
            {
                ActiveStack.Clear();
                CurrentlyApplied = null;
                var fadePlayer = ResolvePlayer(createIfMissing: false);
                if (fadePlayer != null) fadePlayer.FadeOut();
                return;
            }

            ActiveStack.Remove(this);
            ActiveStack.Add(this);
            EvaluateStack(ResolvePlayer(createIfMissing: true));
        }

        /// <summary>
        /// Public exit point for UnityEvents or C# scripts.
        /// </summary>
        public void Deactivate()
        {
            previewing = false;
            occupants.Clear();
            pendingExitAt = -1f;
            DeactivateImmediate();
        }

        private void ScheduleExit()
        {
            if (exitDebounceSeconds <= 0f) DeactivateImmediate();
            else pendingExitAt = Time.unscaledTime + exitDebounceSeconds;
        }

        private void DeactivateImmediate()
        {
            bool wasTop = CurrentlyApplied == this;
            ActiveStack.Remove(this);
            if (!wasTop) return;

            var targetPlayer = ResolvePlayer(createIfMissing: false);
            if (targetPlayer == null)
            {
                CurrentlyApplied = null;
                return;
            }

            if (stopWithEndingOnExit && ActiveStack.Count == 0)
            {
                CurrentlyApplied = null;
                targetPlayer.StopWithEnding();
                return;
            }

            if (!restoreOnExit)
            {
                CurrentlyApplied = null;
                return;
            }

            EvaluateStack(targetPlayer);
            if (CurrentlyApplied == null && useExitFallbackState)
            {
                if (!targetPlayer.IsPlaying) targetPlayer.Play(exitFallbackState);
                else targetPlayer.RequestState(exitFallbackState);
            }
        }

        private static void EvaluateStack(EpicOrchestralPlayer targetPlayer)
        {
            ActiveStack.RemoveAll(t => t == null || !t.isActiveAndEnabled);
            EpicOrchestralTrigger winner = null;
            for (int i = 0; i < ActiveStack.Count; i++)
            {
                var candidate = ActiveStack[i];
                if (winner == null || candidate.priority >= winner.priority)
                    winner = candidate;
            }

            if (winner == null)
            {
                CurrentlyApplied = null;
                return;
            }
            if (winner == CurrentlyApplied && targetPlayer != null && targetPlayer.IsPlaying) return;

            if (targetPlayer == null && Application.isPlaying)
                targetPlayer = EpicOrchestralPlayer.EnsureInstance();
            if (targetPlayer == null) return;

            CurrentlyApplied = winner;
            winner.ApplyTo(targetPlayer);
        }

        private void ApplyTo(EpicOrchestralPlayer targetPlayer)
        {
            targetPlayer.SetAudioFormat(audioFormat);
            targetPlayer.playIntroOnStart = playIntroOnStart;
            targetPlayer.SetMelodyEnabled(battle1Melody);
            targetPlayer.SetTempoModifier(tempoModifier);
            ApplyMixSettings(targetPlayer);

            if (!targetPlayer.IsPlaying) targetPlayer.Play(targetState);
            else targetPlayer.RequestState(targetState);
        }

        private void ApplyMixSettings(EpicOrchestralPlayer targetPlayer)
        {
            if (!applyMixTrims) return;
            targetPlayer.MasterVolumeDb = masterVolumeDb;
            targetPlayer.ExplorationVolumeDb = explorationVolumeDb;
            targetPlayer.BattleVolumeDb = battleVolumeDb;
            targetPlayer.MelodyVolumeDb = melodyVolumeDb;
            targetPlayer.TransitionVolumeDb = transitionVolumeDb;
        }

        private bool Accepts(Transform target)
        {
            if (target == null) return false;
            if (acceptedPlayer != null) return target == acceptedPlayer || target.IsChildOf(acceptedPlayer);
            if (string.IsNullOrWhiteSpace(playerTag)) return false;
            while (target != null)
            {
                if (target.gameObject.CompareTag(playerTag)) return true;
                target = target.parent;
            }
            return false;
        }

        private void HandleEnter(Component other)
        {
            if (!triggerOnColliderEnter || other == null || !Accepts(other.transform)) return;
            occupants.RemoveWhere(IsInactive);
            bool wasEmpty = occupants.Count == 0;
            occupants.Add(other);
            pendingExitAt = -1f;
            if (wasEmpty) Activate();
        }

        private void HandleExit(Component other)
        {
            if (!triggerOnColliderEnter) return;
            occupants.Remove(other);
            occupants.RemoveWhere(IsInactive);
            if (occupants.Count == 0 && !previewing) ScheduleExit();
        }

        private static bool IsInactive(Component c)
        {
            if (c == null || c.gameObject == null || !c.gameObject.activeInHierarchy) return true;
            if (c is Collider c3d) return !c3d.enabled;
            if (c is Collider2D c2d) return !c2d.enabled;
            return false;
        }

        private void OnTriggerEnter(Collider other) => HandleEnter(other);
        private void OnTriggerExit(Collider other) => HandleExit(other);
        private void OnTriggerEnter2D(Collider2D other) => HandleEnter(other);
        private void OnTriggerExit2D(Collider2D other) => HandleExit(other);

        private void OnDrawGizmos()
        {
            var prev = Gizmos.matrix;
            Gizmos.matrix = transform.localToWorldMatrix;
            var fill = new Color(gizmoColor.r, gizmoColor.g, gizmoColor.b, 0.14f);

            if (TryGetComponent<BoxCollider>(out var box3d))
            {
                Gizmos.color = fill;
                Gizmos.DrawCube(box3d.center, box3d.size);
                Gizmos.color = gizmoColor;
                Gizmos.DrawWireCube(box3d.center, box3d.size);
            }
            else if (TryGetComponent<SphereCollider>(out var sphere3d))
            {
                Gizmos.color = fill;
                Gizmos.DrawSphere(sphere3d.center, sphere3d.radius);
                Gizmos.color = gizmoColor;
                Gizmos.DrawWireSphere(sphere3d.center, sphere3d.radius);
            }
            else if (TryGetComponent<BoxCollider2D>(out var box2d))
            {
                var center = new Vector3(box2d.offset.x, box2d.offset.y, 0f);
                var size = new Vector3(box2d.size.x, box2d.size.y, 0.1f);
                Gizmos.color = fill;
                Gizmos.DrawCube(center, size);
                Gizmos.color = gizmoColor;
                Gizmos.DrawWireCube(center, size);
            }
            else if (TryGetComponent<CircleCollider2D>(out var circle2d))
            {
                var center = new Vector3(circle2d.offset.x, circle2d.offset.y, 0f);
                Gizmos.color = gizmoColor;
                Gizmos.DrawWireSphere(center, circle2d.radius);
            }

            Gizmos.matrix = prev;
        }
    }
}
