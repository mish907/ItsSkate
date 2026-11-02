using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace FlickCity.EditorTools
{
    /// <summary>
    /// "Flick City" menu: build the Android APK (to Builds/Skate v0.6.apk for version 0.6), or build it and
    /// install it on a phone plugged in with USB debugging on.
    /// From the command line:
    ///   Unity.exe -batchmode -quit -projectPath . -buildTarget Android
    ///             -executeMethod FlickCity.EditorTools.BuildTools.BuildApkBatch -logFile build.log
    /// </summary>
    public static class BuildTools
    {
        /// <summary>Named after the version (Builds/Skate v0.6.apk), so a new build never overwrites an older one.</summary>
        public static string ApkPath => "Builds/Skate v" + ProjectSetup.Version + ".apk";

        [MenuItem("Flick City/Build Android APK", priority = 1)]
        public static void BuildApk() => Build(false);

        [MenuItem("Flick City/Build And Run On Phone (USB)", priority = 2)]
        public static void BuildAndRun() => Build(true);

        public static void BuildApkBatch()
        {
            bool ok = Build(false);
            EditorApplication.Exit(ok ? 0 : 1);
        }

        static bool Build(bool run)
        {
            ProjectSetup.Run(false);
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android &&
                !EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android))
            {
                Debug.LogError("[Flick City] Couldn't switch to Android. Is Android Build Support installed in Unity Hub?");
                return false;
            }
            EditorUserBuildSettings.buildAppBundle = false;
            Directory.CreateDirectory(Path.GetDirectoryName(ApkPath));

            var options = new BuildPlayerOptions
            {
                scenes = new[] { ProjectSetup.ScenePath },
                locationPathName = ApkPath,
                target = BuildTarget.Android,
                targetGroup = BuildTargetGroup.Android,
                options = run ? BuildOptions.AutoRunPlayer : BuildOptions.None,
            };
            BuildReport report = BuildPipeline.BuildPlayer(options);
            BuildSummary s = report.summary;
            if (s.result == BuildResult.Succeeded)
            {
                Debug.Log("[Flick City] APK built: " + Path.GetFullPath(ApkPath) +
                          " (" + (s.totalSize / (1024.0 * 1024.0)).ToString("F1") + " MB, " +
                          s.totalTime.TotalMinutes.ToString("F1") + " min)");
                if (!Application.isBatchMode && !run) EditorUtility.RevealInFinder(ApkPath);
                return true;
            }
            Debug.LogError("[Flick City] Build " + s.result + " with " + s.totalErrors + " error(s). See the Console.");
            return false;
        }
    }
}
