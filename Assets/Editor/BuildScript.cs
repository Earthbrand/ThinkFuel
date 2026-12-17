// Called by the cloud build: exports the iOS Xcode project to Builds/iOS.
// You can also run it locally from the menu: Think Fuel > Build iOS (Xcode project).
using System;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace ThinkFuel.Editor
{
    public static class BuildScript
    {
        public const string BundleId = "ca.orbitnorthsoftware.thinkfuel";

        [MenuItem("Think Fuel/Build iOS (Xcode project)")]
        public static void BuildiOS()
        {
            // The workflow passes GitHub's run number so every upload gets a new build number.
            var buildNumber = Environment.GetEnvironmentVariable("BUILD_NUMBER");
            if (!string.IsNullOrEmpty(buildNumber)) PlayerSettings.iOS.buildNumber = buildNumber;
            CloudBuild.SetReleaseDefine(Environment.GetEnvironmentVariable("THINKFUEL_RELEASE") == "1");
            // Must match the App Store Connect record (registered 2026-11-28). Can't change after the first upload.
            PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.iOS, BundleId);
            PlayerSettings.productName = "Think Fuel";
            // The game is designed for portrait phones only.
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;

            ProjectSetup.EnsureUrp();
            ProjectSetup.EnsureMainScene();
            AppIcon.EnsureIcon();
            IntroCheck.RequireClips();
            ProjectSetup.EnsureNoUnitySplash();
            var scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
            if (scenes.Length == 0)
            {
                Debug.LogError("No scenes in File > Build Settings. Add your main scene before building.");
                if (Application.isBatchMode) EditorApplication.Exit(1);
                return;
            }

            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = "Builds/iOS",
                target = BuildTarget.iOS,
                options = BuildOptions.None
            });

            Debug.Log("iOS export: " + report.summary.result);
            if (report.summary.result != BuildResult.Succeeded && Application.isBatchMode) EditorApplication.Exit(1);
        }
    }
}
