using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace SilenceGun.Editor
{
    public static class AndroidApkBuilder
    {
        private const string ApkFileName = "SilenceGun_Stage01_v0.1.5.apk";

        [MenuItem("SILENCE GUN/6. Build Android APK (ARM64)")]
        public static void BuildAndroidApk()
        {
            SilenceGunProjectSetup.ApplyAndroidProjectSettings();
            ProceduralPBRTextureFactory.GenerateAllMaterials();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
            {
                bool switched = EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);
                if (!switched)
                {
                    Fail("Failed to switch active build target to Android.");
                    return;
                }
            }

            EditorUserBuildSettings.buildAppBundle = false;
            EditorUserBuildSettings.androidBuildSubtarget = MobileTextureSubtarget.ASTC;

            var enabledScenes = new List<string>();
            foreach (EditorBuildSettingsScene s in EditorBuildSettings.scenes)
            {
                if (s != null && s.enabled && !string.IsNullOrEmpty(s.path))
                {
                    enabledScenes.Add(s.path);
                }
            }

            if (enabledScenes.Count == 0)
            {
                Fail("No enabled scenes found in EditorBuildSettings.");
                return;
            }

            string outDir = Path.GetFullPath(Path.Combine(Application.dataPath, "../../Builds/Android"));
            if (!Directory.Exists(outDir)) Directory.CreateDirectory(outDir);
            string apkPath = Path.Combine(outDir, ApkFileName);

            Debug.Log($"[SILENCE GUN] Starting Android ARM64 APK build -> {apkPath} (Scenes: {string.Join(", ", enabledScenes)})");

            var options = new BuildPlayerOptions
            {
                scenes = enabledScenes.ToArray(),
                locationPathName = apkPath,
                target = BuildTarget.Android,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            BuildSummary summary = report.summary;

            Debug.Log($"[SILENCE GUN] APK Build Result: {summary.result}, Size: {summary.totalSize / (1024f * 1024f):F2} MB, Time: {summary.totalTime}, Errors: {summary.totalErrors}, Warnings: {summary.totalWarnings}, Path: {apkPath}");

            if (report.steps != null)
            {
                foreach (var step in report.steps)
                {
                    if (step.messages == null) continue;
                    foreach (var msg in step.messages)
                    {
                        if (msg.type == LogType.Warning || msg.type == LogType.Error || msg.type == LogType.Exception)
                        {
                            Debug.Log($"[SILENCE GUN] BuildStep [{step.name}] {msg.type}: {msg.content}");
                        }
                    }
                }
            }

            if (summary.result != BuildResult.Succeeded)
            {
                Fail($"Android APK build failed: {summary.result} (Errors: {summary.totalErrors})");
            }
        }

        private static void Fail(string message)
        {
            Debug.LogError($"[SILENCE GUN] {message}");
            if (Application.isBatchMode)
            {
                EditorApplication.Exit(1);
            }
            else
            {
                throw new Exception(message);
            }
        }
    }
}
