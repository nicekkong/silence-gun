using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using SilenceGun.UI;

namespace SilenceGun.Editor
{
    public static class BootSceneBuilder
    {
        public const string BootScenePath = "Assets/_Project/Scenes/Stage00_Boot.unity";

        [MenuItem("SILENCE GUN/0. Build Boot Scene (Stage00_Boot)")]
        public static void BuildBootScene()
        {
            string dir = Path.GetDirectoryName(BootScenePath);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
            {
                Directory.CreateDirectory(dir);
            }

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color32(0x0D, 0x12, 0x0E, 0xFF);
            cam.cullingMask = 0;
            var urpCam = camGo.AddComponent<UniversalAdditionalCameraData>();
            urpCam.renderPostProcessing = false;
            urpCam.renderShadows = false;

            var loaderGo = new GameObject("[BootLoader]");
            loaderGo.AddComponent<BootSceneLoader>();

            // Keep RuntimeExceptionOverlay on its own GameObject so DontDestroyOnLoad never persists BootCanvas
            var overlayGo = new GameObject("[RuntimeExceptionOverlay]");
            overlayGo.AddComponent<RuntimeExceptionOverlay>();

            EditorSceneManager.SaveScene(scene, BootScenePath);
            Debug.Log($"[SILENCE GUN] Lightweight async boot scene built at {BootScenePath}");
        }
    }
}
