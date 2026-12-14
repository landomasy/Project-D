using System;
using UnityEditor;
using UnityEngine;

namespace Marma.EpicOrchestral.Editor
{
    /// <summary>
    /// Generates zero-setup, ready-to-drop 3D Trigger, 2D Trigger, 5-Ring Proximity Rings,
    /// and Auto-Start Player prefabs directly from the live Adaptive Audio Studio console.
    /// Every generated prefab includes everything necessary to launch the orchestral music
    /// automatically at Play time (even in a scene with no pre-placed player).
    /// </summary>
    [InitializeOnLoad]
    public static class EpicOrchestralPrefabFactory
    {
        public const string GeneratedRoot = "Assets/EpicOrchestralGenerated";
        public const string PrefabsFolder = GeneratedRoot + "/Prefabs";

        static EpicOrchestralPrefabFactory()
        {
            EpicOrchestralStudioUI.EditorIntegrationHook = HandleStudioRequest;
        }

        private static string HandleStudioRequest(string action, EpicOrchestralPlayer player, EpicMusicState state, int tempoIndex)
        {
            if (player == null)
                return "No EpicOrchestralPlayer found.";

            switch (action)
            {
                case "Trigger3D":
                {
                    string path = GenerateTriggerPrefab(player, state, tempoIndex, is2D: false);
                    return $"Generated 3D Trigger Prefab (self-contained, auto-launches audio) → {path}";
                }
                case "Trigger2D":
                {
                    string path = GenerateTriggerPrefab(player, state, tempoIndex, is2D: true);
                    return $"Generated 2D Trigger Prefab (self-contained, auto-launches audio) → {path}";
                }
                case "ProximityPrefab":
                {
                    string path = GenerateProximityRingsPrefab(player, tempoIndex);
                    return $"Generated 5-Ring Proximity Prefab (Soft → Loud → Battle 1–3) → {path}";
                }
                case "AutoPlayerPrefab":
                {
                    string path = GenerateAutoStartPlayerPrefab(player, state, tempoIndex);
                    return $"Generated Auto-Start Player Prefab → {path}";
                }
                default:
                    return $"Unknown generator action: {action}";
            }
        }

        public static string GenerateTriggerPrefab(EpicOrchestralPlayer source, EpicMusicState state, int tempoIndex, bool is2D)
        {
            EnsureFolder(PrefabsFolder);
            string statePart = SanitizeFileName(EpicOrchestralPlayer.FormatState(state));
            string suffix = is2D ? "Trigger2D" : "Trigger3D";
            string prefabPath = AssetDatabase.GenerateUniqueAssetPath($"{PrefabsFolder}/EpicOrchestral_{statePart}_{suffix}.prefab");

            var go = new GameObject($"EpicOrchestral_{statePart}_{suffix}");
            try
            {
                if (is2D)
                {
                    var col = go.AddComponent<BoxCollider2D>();
                    col.isTrigger = true;
                    col.size = new Vector2(10f, 10f);

                    var rb2d = go.AddComponent<Rigidbody2D>();
                    rb2d.bodyType = RigidbodyType2D.Kinematic;
                    rb2d.gravityScale = 0f;
                }
                else
                {
                    var col = go.AddComponent<BoxCollider>();
                    col.isTrigger = true;
                    col.size = new Vector3(12f, 6f, 12f);

                    var rb = go.AddComponent<Rigidbody>();
                    rb.isKinematic = true;
                    rb.useGravity = false;
                }

                var trigger = go.AddComponent<EpicOrchestralTrigger>();
                CopyLiveSettingsToTrigger(source, state, tempoIndex, trigger);
                trigger.priority = DefaultPriorityFor(state);
                trigger.triggerOnColliderEnter = true;
                trigger.triggerOnEnable = false;
                trigger.restoreOnExit = true;
                trigger.exitDebounceSeconds = 0.25f;
                trigger.gizmoColor = RecommendColorFor(state);

                var prefab = PrefabUtility.SaveAsPrefabAsset(go, prefabPath);
                AssetDatabase.SaveAssets();
                if (prefab != null)
                {
                    Selection.activeObject = prefab;
                    EditorGUIUtility.PingObject(prefab);
                }
                return prefabPath;
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(go);
            }
        }

        public static string GenerateProximityRingsPrefab(EpicOrchestralPlayer source, int tempoIndex)
        {
            EnsureFolder(PrefabsFolder);
            string prefabPath = AssetDatabase.GenerateUniqueAssetPath($"{PrefabsFolder}/EpicOrchestral_ProximityRings.prefab");

            var go = new GameObject("EpicOrchestral_ProximityRings");
            try
            {
                var rings = go.AddComponent<EpicOrchestralProximityRings>();
                rings.mode = EpicOrchestralProximityRings.TrackingMode.PointOfInterestToPlayer;
                rings.listenerTag = "Player";
                rings.findTargetsByTag = true;
                rings.targetTag = "Enemy";
                rings.audioFormat = source != null ? source.audioFormat : EpicAudioFormat.Wav;
                rings.tempoModifier = Mathf.Clamp(tempoIndex, 0, 2);
                rings.playIntroOnStart = source != null && source.playIntroOnStart;

                bool hasTrims = HasNonZeroMixTrims(source);
                rings.applyMixTrims = hasTrims;
                if (hasTrims && source != null)
                {
                    rings.baseMasterVolumeDb = source.MasterVolumeDb;
                    rings.explorationVolumeDb = source.ExplorationVolumeDb;
                    rings.battleVolumeDb = source.BattleVolumeDb;
                    rings.melodyVolumeDb = source.MelodyVolumeDb;
                    rings.transitionVolumeDb = source.TransitionVolumeDb;
                }

                bool melodyOn = source != null && source.battle1MelodyEnabled;
                rings.rings.Clear();
                // Ordered innermost (peak intensity, smallest radius) -> outermost (calmest, largest radius)
                for (int r = 0; r < 5; r++)
                {
                    int tierIdx = 4 - r; // 4 = Battle3 .. 0 = ExplorationSoft
                    var st = (EpicMusicState)tierIdx;
                    rings.rings.Add(new EpicOrchestralProximityRings.Ring
                    {
                        label = EpicOrchestralPlayer.FormatState(st),
                        radius = 10f + r * 12f,
                        state = st,
                        battle1Melody = st == EpicMusicState.Battle1 && melodyOn,
                        volumeDb = 0f,
                        gizmoColor = EpicOrchestralRadarWidget.TierColor(tierIdx, 5),
                    });
                }

                rings.playOutsideAllRings = true;
                rings.outsideState = EpicMusicState.ExplorationSoft;
                rings.outsideVolumeDb = 0f;
                rings.hysteresis = 1.5f;
                rings.minHoldSeconds = 2.0f;

                var prefab = PrefabUtility.SaveAsPrefabAsset(go, prefabPath);
                AssetDatabase.SaveAssets();
                if (prefab != null)
                {
                    Selection.activeObject = prefab;
                    EditorGUIUtility.PingObject(prefab);
                }
                return prefabPath;
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(go);
            }
        }

        public static string GenerateAutoStartPlayerPrefab(EpicOrchestralPlayer source, EpicMusicState state, int tempoIndex)
        {
            EnsureFolder(PrefabsFolder);
            string statePart = SanitizeFileName(EpicOrchestralPlayer.FormatState(state));
            string prefabPath = AssetDatabase.GenerateUniqueAssetPath($"{PrefabsFolder}/EpicOrchestral_{statePart}_AutoPlayer.prefab");

            var go = new GameObject($"EpicOrchestral_{statePart}_AutoPlayer");
            try
            {
                var player = go.AddComponent<EpicOrchestralPlayer>();
                player.bpm = source != null ? source.bpm : 150f;
                player.beatsPerMeasure = source != null ? source.beatsPerMeasure : 4;
                player.audioFormat = source != null ? source.audioFormat : EpicAudioFormat.Wav;
                player.initialState = state;
                player.playOnStart = false;
                player.playIntroOnStart = source == null || source.playIntroOnStart;
                player.battle1MelodyEnabled = source != null && source.battle1MelodyEnabled;

                var trigger = go.AddComponent<EpicOrchestralTrigger>();
                trigger.player = player;
                CopyLiveSettingsToTrigger(source, state, tempoIndex, trigger);
                trigger.priority = 0;
                trigger.triggerOnColliderEnter = false;
                trigger.triggerOnEnable = true;
                trigger.restoreOnExit = false;
                trigger.gizmoColor = RecommendColorFor(state);

                var prefab = PrefabUtility.SaveAsPrefabAsset(go, prefabPath);
                AssetDatabase.SaveAssets();
                if (prefab != null)
                {
                    Selection.activeObject = prefab;
                    EditorGUIUtility.PingObject(prefab);
                }
                return prefabPath;
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(go);
            }
        }

        private static void CopyLiveSettingsToTrigger(EpicOrchestralPlayer source, EpicMusicState state, int tempoIndex, EpicOrchestralTrigger trigger)
        {
            trigger.action = EpicOrchestralTrigger.TriggerAction.PlayOrTransition;
            trigger.targetState = state;
            trigger.audioFormat = source != null ? source.audioFormat : EpicAudioFormat.Wav;
            trigger.battle1Melody = source != null && source.battle1MelodyEnabled;
            trigger.tempoModifier = Mathf.Clamp(tempoIndex, 0, 2);
            trigger.playIntroOnStart = source == null || source.playIntroOnStart;

            bool hasTrims = HasNonZeroMixTrims(source);
            trigger.applyMixTrims = hasTrims;
            if (hasTrims && source != null)
            {
                trigger.masterVolumeDb = source.MasterVolumeDb;
                trigger.explorationVolumeDb = source.ExplorationVolumeDb;
                trigger.battleVolumeDb = source.BattleVolumeDb;
                trigger.melodyVolumeDb = source.MelodyVolumeDb;
                trigger.transitionVolumeDb = source.TransitionVolumeDb;
            }
        }

        private static bool HasNonZeroMixTrims(EpicOrchestralPlayer source)
        {
            if (source == null) return false;
            return Mathf.Abs(source.MasterVolumeDb) > 0.05f ||
                   Mathf.Abs(source.ExplorationVolumeDb) > 0.05f ||
                   Mathf.Abs(source.BattleVolumeDb) > 0.05f ||
                   Mathf.Abs(source.MelodyVolumeDb) > 0.05f ||
                   Mathf.Abs(source.TransitionVolumeDb) > 0.05f;
        }

        private static int DefaultPriorityFor(EpicMusicState state)
        {
            switch (state)
            {
                case EpicMusicState.ExplorationSoft: return 1;
                case EpicMusicState.ExplorationLoud: return 2;
                case EpicMusicState.Battle1: return 5;
                case EpicMusicState.Battle2: return 7;
                case EpicMusicState.Battle3: return 10;
                default: return 1;
            }
        }

        private static Color RecommendColorFor(EpicMusicState state) =>
            EpicOrchestralRadarWidget.TierColor((int)state, 5);

        private static void EnsureFolder(string assetPath)
        {
            string[] parts = assetPath.Split('/');
            string current = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = current + "/" + parts[i];
                if (!AssetDatabase.IsValidFolder(next))
                    AssetDatabase.CreateFolder(current, parts[i]);
                current = next;
            }
        }

        private static string SanitizeFileName(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw)) return "Music";
            var chars = raw.ToCharArray();
            for (int i = 0; i < chars.Length; i++)
                if (!char.IsLetterOrDigit(chars[i]) && chars[i] != '_' && chars[i] != '-')
                    chars[i] = '_';
            return new string(chars).Trim('_');
        }
    }
}
