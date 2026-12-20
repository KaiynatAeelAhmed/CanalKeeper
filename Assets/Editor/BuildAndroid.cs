using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace CanalKeeper.Editor
{
    /// <summary>
    /// Configures Android Player Settings and builds the Canal Keeper APK
    /// to Builds/Android/CanalKeeper.apk (via menu item or Unity CLI -executeMethod).
    /// </summary>
    public static class BuildAndroid
    {
        private const string ProductName = "Canal Keeper";
        private const string CompanyName = "Kaiynat Aqeel";
        private const string PackageName = "com.kaiynataqeel.canalkeeper";
        private const string MainScenePath = "Assets/Scenes/CanalKeeper_Main.unity";
        private const string OutputRelativePath = "Builds/Android/CanalKeeper.apk";

        [MenuItem("CanalKeeper/Configure Android Player Settings", false, 100)]
        public static void ConfigureAndroidPlayerSettings()
        {
            PlayerSettings.productName = ProductName;
            PlayerSettings.companyName = CompanyName;

            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, PackageName);

            // Portrait-only orientation matching 1080x1920 reference resolution
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.allowedAutorotateToPortrait = true;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = false;
            PlayerSettings.allowedAutorotateToLandscapeRight = false;

            // Android 8.0 (API 26) minimum for Unity 6 URP compatibility
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;

            // Output standard APK (not AAB)
            EditorUserBuildSettings.buildAppBundle = false;

            EnsureMainSceneInBuildSettings();
            AssetDatabase.SaveAssets();

            Debug.Log($"[BuildAndroid] Android Player Settings configured: {ProductName} ({PackageName}), Portrait only, Min API 26.");
        }

        [MenuItem("CanalKeeper/Build Android APK", false, 101)]
        public static void BuildAPK()
        {
            ConfigureAndroidPlayerSettings();

            if (!File.Exists(MainScenePath))
            {
                string err = $"[BuildAndroid] Main scene not found at '{MainScenePath}'.";
                Debug.LogError(err);
                if (Application.isBatchMode) EditorApplication.Exit(1);
                return;
            }

            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
            {
                Debug.Log("[BuildAndroid] Switching active build target to Android...");
                bool switched = EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);
                if (!switched)
                {
                    Debug.LogError("[BuildAndroid] Failed to switch build target to Android. Ensure Android Build Support is installed in Unity Hub.");
                    if (Application.isBatchMode) EditorApplication.Exit(1);
                    return;
                }
            }

            string projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            string outputFullPath = Path.Combine(projectRoot, OutputRelativePath);
            string outputDir = Path.GetDirectoryName(outputFullPath);
            if (!string.IsNullOrEmpty(outputDir) && !Directory.Exists(outputDir))
            {
                Directory.CreateDirectory(outputDir);
            }

            string[] scenes = EditorBuildSettings.scenes
                .Where(s => s.enabled && !string.IsNullOrEmpty(s.path))
                .Select(s => s.path)
                .ToArray();

            if (scenes.Length == 0)
            {
                scenes = new[] { MainScenePath };
            }

            var buildPlayerOptions = new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = OutputRelativePath,
                target = BuildTarget.Android,
                options = BuildOptions.None
            };

            Debug.Log($"[BuildAndroid] Building Android APK to '{outputFullPath}' with scenes: {string.Join(", ", scenes)}");

            BuildReport report = BuildPipeline.BuildPlayer(buildPlayerOptions);
            BuildSummary summary = report.summary;

            if (summary.result == BuildResult.Succeeded)
            {
                double sizeMb = summary.totalSize / (1024.0 * 1024.0);
                Debug.Log($"[BuildAndroid] APK build SUCCEEDED: {outputFullPath} ({sizeMb:F2} MB, {summary.totalTime.TotalSeconds:F1}s)");
                if (Application.isBatchMode) EditorApplication.Exit(0);
            }
            else
            {
                Debug.LogError($"[BuildAndroid] APK build FAILED ({summary.result}) with {summary.totalErrors} error(s).");
                if (Application.isBatchMode) EditorApplication.Exit(1);
            }
        }

        private static void EnsureMainSceneInBuildSettings()
        {
            List<EditorBuildSettingsScene> scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            bool found = false;

            for (int i = 0; i < scenes.Count; i++)
            {
                if (string.Equals(scenes[i].path, MainScenePath, StringComparison.OrdinalIgnoreCase))
                {
                    scenes[i].enabled = true;
                    found = true;
                    break;
                }
            }

            if (!found)
            {
                scenes.Insert(0, new EditorBuildSettingsScene(MainScenePath, true));
            }

            EditorBuildSettings.scenes = scenes.ToArray();
        }
    }
}
