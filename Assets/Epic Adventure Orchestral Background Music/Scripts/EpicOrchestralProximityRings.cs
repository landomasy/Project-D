using System;
using System.Collections.Generic;
using UnityEngine;

namespace Marma.EpicOrchestral
{
    /// <summary>
    /// Zero-code, self-contained 5-ring concentric Proximity Rings controller for
    /// Epic Adventure Orchestral Background Music. Automatically finds or creates an
    /// <see cref="EpicOrchestralPlayer"/> at Play time so dropping the generated prefab onto
    /// an Enemy, Boss, World Location, or Player launches and adapts the music directly.
    /// </summary>
    [AddComponentMenu("Epic Orchestral/Epic Orchestral Proximity Rings")]
    public sealed class EpicOrchestralProximityRings : MonoBehaviour
    {
        public enum TrackingMode
        {
            [Tooltip("Attach to an Enemy, Boss, or World Location: measures distance from this Transform to the Player. Multiple instances coordinate automatically so the closest active ring wins.")]
            PointOfInterestToPlayer = 0,
            [Tooltip("Attach once to the Player or Music Manager: measures distance to the nearest tagged Enemy or Extra Target.")]
            PlayerToThreats = 1,
        }

        [Serializable]
        public sealed class Ring
        {
            public string label = "Ring";
            [Min(0.5f)] public float radius = 15f;
            public EpicMusicState state = EpicMusicState.ExplorationSoft;
            public bool battle1Melody;
            [Range(-40f, 6f), Tooltip("Optional per-ring Master Volume offset in dB (0 dB = default, -40 dB = mute).")]
            public float volumeDb;
            public Color gizmoColor = new Color(0.20f, 0.80f, 0.95f, 0.85f);
        }

        [Header("Player & Mode (Self-Contained — Launches Audio Directly)")]
        [Tooltip("Optional explicit player. Automatically finds or creates an EpicOrchestralPlayer at Play time if empty.")]
        public EpicOrchestralPlayer player;
        public TrackingMode mode = TrackingMode.PointOfInterestToPlayer;
        [Tooltip("Optional explicit Player Transform. Auto-locates by Listener Tag ('Player') if left empty.")]
        public Transform listenerTransform;
        public string listenerTag = "Player";

        [Header("Shared Musical Settings")]
        [Tooltip("Choose uncompressed 16-bit PCM WAV or compact OGG Vorbis clips.")]
        public EpicAudioFormat audioFormat = EpicAudioFormat.Wav;
        [Range(0, 2), Tooltip("0 = Slower (-2 st), 1 = Normal (150 BPM), 2 = Faster (+2 st).")]
        public int tempoModifier = 1;
        public bool playIntroOnStart = true;
        public bool applyMixTrims;
        [Range(-40f, 6f)] public float baseMasterVolumeDb;
        [Range(-40f, 6f)] public float explorationVolumeDb;
        [Range(-40f, 6f)] public float battleVolumeDb;
        [Range(-40f, 6f)] public float melodyVolumeDb;
        [Range(-40f, 6f)] public float transitionVolumeDb;

        [Header("Threat Discovery (PlayerToThreats Mode Only)")]
        public bool findTargetsByTag = true;
        public string targetTag = "Enemy";
        [Min(0.1f)] public float tagScanInterval = 0.5f;
        public List<Transform> extraTargets = new List<Transform>();

        [Header("Distance Rings (Innermost Peak -> Outermost Calm)")]
        public List<Ring> rings = new List<Ring>
        {
            new Ring { label = "Battle 3",         radius = 10f, state = EpicMusicState.Battle3,         gizmoColor = new Color(0.96f, 0.25f, 0.34f, 0.92f) },
            new Ring { label = "Battle 2",         radius = 22f, state = EpicMusicState.Battle2,         gizmoColor = new Color(0.98f, 0.56f, 0.18f, 0.88f) },
            new Ring { label = "Battle 1",         radius = 34f, state = EpicMusicState.Battle1,         gizmoColor = new Color(0.95f, 0.80f, 0.24f, 0.85f) },
            new Ring { label = "Exploration Loud", radius = 46f, state = EpicMusicState.ExplorationLoud, gizmoColor = new Color(0.32f, 0.82f, 0.96f, 0.82f) },
            new Ring { label = "Exploration Soft", radius = 58f, state = EpicMusicState.ExplorationSoft, gizmoColor = new Color(0.18f, 0.86f, 0.68f, 0.78f) },
        };

        [Header("Outside All Rings (Calm Default)")]
        [Tooltip("If enabled, plays Outside State when the player is beyond the outermost ring. Disable to only trigger music once the player enters a ring.")]
        public bool playOutsideAllRings = true;
        public EpicMusicState outsideState = EpicMusicState.ExplorationSoft;
        [Range(-40f, 6f)] public float outsideVolumeDb;

        [Header("Stability")]
        [Min(0f), Tooltip("Extra exit distance in meters to prevent rapid switching on a ring boundary.")]
        public float hysteresis = 1.5f;
        [Min(0f), Tooltip("Minimum seconds to hold a higher-intensity ring before stepping back down.")]
        public float minHoldSeconds = 2.0f;
        [Tooltip("Enable for 2D / top-down games to ignore height (Y axis) differences.")]
        public bool ignoreYAxis;

        private static readonly List<EpicOrchestralProximityRings> ActivePoiDrivers = new List<EpicOrchestralProximityRings>();
        private static EpicOrchestralProximityRings CurrentPoiOwner;

        private readonly List<Transform> taggedCache = new List<Transform>();
        private float nextScanTime;
        private int activeRingIndex = -2; // -2 uninitialized, -1 outside all rings, 0..N-1 ring index
        private float lastStepUpTime = -999f;
        private int lastEvaluatedPoiRing = -1;

        public float NearestDistance { get; private set; } = float.PositiveInfinity;
        public int ActiveRingIndex => activeRingIndex;
        public string ActiveRingLabel =>
            activeRingIndex >= 0 && activeRingIndex < rings.Count
                ? rings[activeRingIndex].label
                : "Outside All Rings";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            ActivePoiDrivers.Clear();
            CurrentPoiOwner = null;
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
            if (!ActivePoiDrivers.Contains(this)) ActivePoiDrivers.Add(this);
            activeRingIndex = -2;
            lastEvaluatedPoiRing = -1;
            nextScanTime = 0f;
        }

        private void OnDisable()
        {
            ActivePoiDrivers.Remove(this);
            if (CurrentPoiOwner == this) CurrentPoiOwner = null;
            lastEvaluatedPoiRing = -1;
        }

        private void Update()
        {
            if (listenerTransform == null && !string.IsNullOrWhiteSpace(listenerTag))
            {
                try
                {
                    var go = GameObject.FindWithTag(listenerTag);
                    if (go != null) listenerTransform = go.transform;
                }
                catch (UnityException) { }
            }

            Transform origin = mode == TrackingMode.PointOfInterestToPlayer
                ? transform
                : (listenerTransform != null ? listenerTransform : transform);

            float nearest = float.PositiveInfinity;

            if (mode == TrackingMode.PointOfInterestToPlayer)
            {
                if (listenerTransform == null) return;
                nearest = Measure(origin.position, listenerTransform.position);
            }
            else
            {
                extraTargets.RemoveAll(t => t == null);
                for (int i = 0; i < extraTargets.Count; i++)
                {
                    var t = extraTargets[i];
                    if (!t.gameObject.activeInHierarchy) continue;
                    float d = Measure(origin.position, t.position);
                    if (d < nearest) nearest = d;
                }

                if (findTargetsByTag && !string.IsNullOrWhiteSpace(targetTag))
                {
                    if (Time.unscaledTime >= nextScanTime)
                    {
                        nextScanTime = Time.unscaledTime + tagScanInterval;
                        taggedCache.Clear();
                        try
                        {
                            var found = GameObject.FindGameObjectsWithTag(targetTag);
                            for (int i = 0; i < found.Length; i++)
                                if (found[i] != null && found[i].activeInHierarchy)
                                    taggedCache.Add(found[i].transform);
                        }
                        catch (UnityException)
                        {
                            findTargetsByTag = false;
                        }
                    }

                    for (int i = 0; i < taggedCache.Count; i++)
                    {
                        var t = taggedCache[i];
                        if (t == null || !t.gameObject.activeInHierarchy) continue;
                        float d = Measure(origin.position, t.position);
                        if (d < nearest) nearest = d;
                    }
                }
            }

            NearestDistance = nearest;
            int desired = EvaluateRing(nearest);
            lastEvaluatedPoiRing = mode == TrackingMode.PointOfInterestToPlayer ? desired : -1;

            if (mode == TrackingMode.PointOfInterestToPlayer)
            {
                var closestActive = FindClosestActivePoi();
                if (closestActive != null)
                {
                    if (closestActive != this)
                    {
                        activeRingIndex = -2;
                        return;
                    }
                    CurrentPoiOwner = this;
                }
                else
                {
                    if (CurrentPoiOwner != null && CurrentPoiOwner != this)
                    {
                        activeRingIndex = -1;
                        return;
                    }
                    CurrentPoiOwner = null;
                }
            }

            if (desired == activeRingIndex) return;

            bool steppingDown = activeRingIndex >= 0 && (desired < 0 || desired > activeRingIndex);
            if (steppingDown && Time.unscaledTime - lastStepUpTime < minHoldSeconds) return;

            if (!steppingDown) lastStepUpTime = Time.unscaledTime;
            activeRingIndex = desired;

            if (desired < 0 && !playOutsideAllRings) return;

            var targetPlayer = ResolvePlayer(createIfMissing: true);
            if (targetPlayer == null) return;
            ApplyRing(targetPlayer, desired);
        }

        /// <summary>
        /// Call from a Boss death UnityEvent or script to finish the battle with the 6-bar Grand Finale.
        /// </summary>
        public void TriggerGrandFinale()
        {
            var targetPlayer = ResolvePlayer(createIfMissing: true);
            if (targetPlayer != null) targetPlayer.PlayFinale();
        }

        private static EpicOrchestralProximityRings FindClosestActivePoi()
        {
            EpicOrchestralProximityRings best = null;
            for (int i = ActivePoiDrivers.Count - 1; i >= 0; i--)
            {
                var d = ActivePoiDrivers[i];
                if (d == null || !d.isActiveAndEnabled)
                {
                    ActivePoiDrivers.RemoveAt(i);
                    continue;
                }
                if (d.mode != TrackingMode.PointOfInterestToPlayer || d.lastEvaluatedPoiRing < 0) continue;
                if (best == null || d.NearestDistance < best.NearestDistance)
                    best = d;
            }
            return best;
        }

        private int EvaluateRing(float distance)
        {
            if (rings == null || rings.Count == 0 || float.IsInfinity(distance)) return -1;
            for (int i = 0; i < rings.Count; i++)
            {
                float r = rings[i].radius;
                float limit = (activeRingIndex >= 0 && activeRingIndex <= i) ? r + hysteresis : r;
                if (distance <= limit) return i;
            }
            return -1;
        }

        private void ApplyRing(EpicOrchestralPlayer targetPlayer, int ringIdx)
        {
            targetPlayer.SetAudioFormat(audioFormat);
            targetPlayer.playIntroOnStart = playIntroOnStart;
            targetPlayer.SetTempoModifier(tempoModifier);

            if (applyMixTrims)
            {
                targetPlayer.ExplorationVolumeDb = explorationVolumeDb;
                targetPlayer.BattleVolumeDb = battleVolumeDb;
                targetPlayer.MelodyVolumeDb = melodyVolumeDb;
                targetPlayer.TransitionVolumeDb = transitionVolumeDb;
            }

            float baseMaster = applyMixTrims ? baseMasterVolumeDb : 0f;

            if (ringIdx >= 0 && ringIdx < rings.Count)
            {
                var ring = rings[ringIdx];
                targetPlayer.SetMelodyEnabled(ring.battle1Melody);
                targetPlayer.MasterVolumeDb = Mathf.Clamp(baseMaster + ring.volumeDb, -40f, 6f);
                if (!targetPlayer.IsPlaying) targetPlayer.Play(ring.state);
                else targetPlayer.RequestState(ring.state);
            }
            else if (playOutsideAllRings)
            {
                targetPlayer.SetMelodyEnabled(false);
                targetPlayer.MasterVolumeDb = Mathf.Clamp(baseMaster + outsideVolumeDb, -40f, 6f);
                if (!targetPlayer.IsPlaying) targetPlayer.Play(outsideState);
                else targetPlayer.RequestState(outsideState);
            }
        }

        private float Measure(Vector3 a, Vector3 b)
        {
            if (ignoreYAxis)
            {
                float dx = a.x - b.x;
                float dz = a.z - b.z;
                return Mathf.Sqrt(dx * dx + dz * dz);
            }
            return Vector3.Distance(a, b);
        }

        private void OnDrawGizmosSelected()
        {
            if (rings == null) return;
            Vector3 center = (mode == TrackingMode.PlayerToThreats && listenerTransform != null)
                ? listenerTransform.position
                : transform.position;
            for (int i = 0; i < rings.Count; i++)
            {
                Gizmos.color = rings[i].gizmoColor;
                Gizmos.DrawWireSphere(center, rings[i].radius);
            }
        }
    }
}
