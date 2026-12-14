using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Marma.EpicOrchestral.Editor
{
    public static class EpicOrchestralStudioSetup
    {
        private const string PackRoot = "Assets/Epic Adventure Orchestral Background Music";
        private const string StudioScenePath = PackRoot + "/Epic Orchestral Studio.unity";
        private const string FontPath = PackRoot + "/Demo/Fonts/Inter-Regular.ttf";
        private const string BannerPath = PackRoot + "/Demo/Art/EpicOrchestralBanner.png";

        [MenuItem("Tools/Epic Orchestral/Open Adaptive Audio Studio", priority = 10)]
        public static void OpenStudioScene()
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(StudioScenePath) != null)
            {
                if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                    EditorSceneManager.OpenScene(StudioScenePath);
                return;
            }

            CreateOrRebuildStudioScene();
        }

        [MenuItem("Tools/Epic Orchestral/Rebuild Adaptive Audio Studio Scene", priority = 11)]
        public static void CreateOrRebuildStudioScene()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var host = new GameObject("Epic Orchestral Studio");
            host.tag = "MainCamera";

            var cam = host.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.063f, 0.078f, 0.102f, 1f);
            cam.orthographic = true;
            cam.cullingMask = 0;
            cam.depth = -1;

            host.AddComponent<AudioListener>();
            var player = host.AddComponent<EpicOrchestralPlayer>();
            var studio = host.AddComponent<EpicOrchestralStudioUI>();
            studio.player = player;
            studio.uiFont = AssetDatabase.LoadAssetAtPath<Font>(FontPath);
            studio.heroArtwork = AssetDatabase.LoadAssetAtPath<Texture2D>(BannerPath);
            studio.gigaAssetStoreUrl = EpicOrchestralStudioUI.DefaultGigaAssetStoreUrl;
            studio.cloudflareDemoUrl = EpicOrchestralStudioUI.DefaultCloudflareDemoUrl;

            EditorSceneManager.SaveScene(scene, StudioScenePath);
            AssetDatabase.Refresh();
            Debug.Log($"[Epic Orchestral] Built Adaptive Audio Studio scene at {StudioScenePath}");
        }

        [MenuItem("Tools/Epic Orchestral/Add Streamlined Player to Current Scene", priority = 20)]
        public static void AddPlayerToCurrentScene()
        {
#if UNITY_2023_1_OR_NEWER
            var existing = Object.FindFirstObjectByType<EpicOrchestralPlayer>();
#else
            var existing = Object.FindObjectOfType<EpicOrchestralPlayer>();
#endif
            if (existing != null)
            {
                Selection.activeGameObject = existing.gameObject;
                EditorGUIUtility.PingObject(existing.gameObject);
                Debug.Log("[Epic Orchestral] Scene already contains an EpicOrchestralPlayer.");
                return;
            }

            var go = new GameObject("EpicOrchestralPlayer");
            go.AddComponent<EpicOrchestralPlayer>();
            Undo.RegisterCreatedObjectUndo(go, "Create EpicOrchestralPlayer");
            Selection.activeGameObject = go;
            Debug.Log("[Epic Orchestral] Added EpicOrchestralPlayer to the current scene.");
        }

        [MenuItem("Tools/Epic Orchestral/Open Giga Pack on Unity Asset Store", priority = 40)]
        public static void OpenUnityAssetStore()
        {
            Application.OpenURL(EpicOrchestralStudioUI.DefaultGigaAssetStoreUrl);
        }

        [MenuItem("Tools/Epic Orchestral/TEST IT ONLINE (Giga 16-Pack Demo)", priority = 41)]
        public static void OpenCloudflareDemo()
        {
            Application.OpenURL(EpicOrchestralStudioUI.DefaultCloudflareDemoUrl);
        }
    }
}
