using UnityEditor;
using UnityEngine;

namespace Marma.EpicOrchestral.Editor
{
    [CustomEditor(typeof(EpicOrchestralProximityRings))]
    public sealed class EpicOrchestralProximityRingsEditor : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            var rings = (EpicOrchestralProximityRings)target;

            EditorGUILayout.HelpBox(
                "Zero-Setup Proximity Rings: Automatically finds or creates an EpicOrchestralPlayer at Play time.\n" +
                "• PointOfInterestToPlayer: Drop onto an Enemy, Boss, or World Location (multiple instances coordinate so the closest ring wins).\n" +
                "• PlayerToThreats: Attach once to your Player/Music Manager to track tagged 'Enemy' objects.\n" +
                "• Drag the colored handles in Scene View to resize any ring visually.",
                MessageType.Info);

            if (Application.isPlaying)
            {
                string dist = float.IsInfinity(rings.NearestDistance) ? "∞" : $"{rings.NearestDistance:F1} m";
                EditorGUILayout.HelpBox($"Live Proximity: {dist}  •  Active Ring: {rings.ActiveRingLabel}", MessageType.None);
            }

            DrawDefaultInspector();
        }

        private void OnSceneGUI()
        {
            var rings = (EpicOrchestralProximityRings)target;
            if (rings == null || rings.rings == null) return;

            Vector3 center = (rings.mode == EpicOrchestralProximityRings.TrackingMode.PlayerToThreats && rings.listenerTransform != null)
                ? rings.listenerTransform.position
                : rings.transform.position;

            for (int i = 0; i < rings.rings.Count; i++)
            {
                var ring = rings.rings[i];
                Handles.color = ring.gizmoColor;
                Handles.DrawWireDisc(center, Vector3.up, ring.radius);
                Handles.DrawWireDisc(center, Vector3.forward, ring.radius);

                Vector3 handlePos = center + Vector3.right * ring.radius;
                float size = HandleUtility.GetHandleSize(handlePos) * 0.08f;
                EditorGUI.BeginChangeCheck();
#if UNITY_2022_1_OR_NEWER
                var fmh_50_60_638000000000000000 = Quaternion.identity;
                Vector3 moved = Handles.FreeMoveHandle(handlePos, size, Vector3.zero, Handles.SphereHandleCap);
#else
                Vector3 moved = Handles.FreeMoveHandle(handlePos, Quaternion.identity, size, Vector3.zero, Handles.SphereHandleCap);
#endif
                if (EditorGUI.EndChangeCheck())
                {
                    Undo.RecordObject(rings, "Resize Proximity Ring");
                    ring.radius = Mathf.Max(0.5f, Vector3.Distance(center, moved));
                    EditorUtility.SetDirty(rings);
                }

                Handles.Label(handlePos + Vector3.up * (size * 1.4f),
                    $"{ring.label} ({ring.radius:F1} m)");
            }
        }
    }

    [CustomEditor(typeof(EpicOrchestralTrigger))]
    public sealed class EpicOrchestralTriggerEditor : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            var trig = (EpicOrchestralTrigger)target;

            EditorGUILayout.HelpBox(
                "Zero-Setup Music Trigger: Automatically finds or creates an EpicOrchestralPlayer at Play time and launches the audio directly.\n" +
                "• Make sure your Player GameObject is tagged 'Player' (or assign Accepted Player).\n" +
                "• Overlapping zones use Priority (higher wins) and restore the previous zone cleanly on exit.",
                MessageType.Info);

            if (Application.isPlaying)
            {
                EditorGUILayout.HelpBox($"Live Status: {(trig.IsActive ? "ACTIVE (Player Inside)" : "Idle")}", MessageType.None);
                EditorGUILayout.BeginHorizontal();
                if (GUILayout.Button("Test Enter / Activate")) trig.Activate();
                if (GUILayout.Button("Test Exit / Deactivate")) trig.Deactivate();
                EditorGUILayout.EndHorizontal();
            }

            DrawDefaultInspector();
        }
    }
}
