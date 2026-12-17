// Hooks for Unity Build Automation (the same route Static Frontier uses to reach TestFlight).
// Set the build target's Advanced settings > Pre-export method name to:
//     ThinkFuel.Editor.CloudBuild.PreExport
// It does two things on Unity's build Macs:
//  1. Stamps each build with Build Automation's build number (App Store Connect refuses a number it has seen).
//  2. Writes the server key into Resources/server_key.txt from the NAKAMA_SERVER_KEY environment variable
//     set in the build target, because that file is kept out of git. Without it the app plays offline only.
//  3. Makes it an App Store release build when the target sets THINKFUEL_RELEASE=1 (see SetReleaseDefine).
// The encryption answer for TestFlight is handled in PostBuild.cs.
using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace ThinkFuel.Editor
{
    public static class CloudBuild
    {
#if UNITY_CLOUD_BUILD
        public static void PreExport(UnityEngine.CloudBuild.BuildManifestObject manifest)
        {
            string n = manifest.GetValue<string>("buildNumber");
            if (string.IsNullOrEmpty(n)) n = "1";
            PlayerSettings.iOS.buildNumber = n;
            // So the app can show its build number (Help screen, bug reports).
            System.IO.Directory.CreateDirectory("Assets/Resources");
            System.IO.File.WriteAllText("Assets/Resources/build_number.txt", n);
            AssetDatabase.ImportAsset("Assets/Resources/build_number.txt", ImportAssetOptions.ForceSynchronousImport);
            PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.iOS, BuildScript.BundleId);
            PlayerSettings.productName = "Think Fuel";
            WriteServerKey();
            SetReleaseDefine(Environment.GetEnvironmentVariable("THINKFUEL_RELEASE") == "1");
            AppIcon.EnsureIcon();
            IntroCheck.RequireClips();
            ProjectSetup.EnsureNoUnitySplash();
            LockPortrait();
            Debug.Log("[Think Fuel] Cloud build number " + n + " (version " + PlayerSettings.bundleVersion + ").");
        }
#endif

        /// <summary>Think Fuel is portrait only (Mike, Dec 2 2026): no landscape or upside-down.</summary>
        public static void LockPortrait()
        {
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.allowedAutorotateToPortrait = true;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = false;
            PlayerSettings.allowedAutorotateToLandscapeRight = false;
        }

        /// <summary>App Store builds: a separate "release" build target with THINKFUEL_RELEASE=1 in its environment
        /// variables (or THINKFUEL_RELEASE in its Scripting Define Symbols). The define turns App.Beta off: no BETA strip,
        /// no ad test suite, real ads. Without it (the TestFlight beta target) the build stays a beta. If the variable
        /// isn't set this leaves the symbols alone, so a define set in the target's settings still counts.</summary>
        public static void SetReleaseDefine(bool release)
        {
            const string D = "THINKFUEL_RELEASE";
            var target = UnityEditor.Build.NamedBuildTarget.iOS;
            var list = new System.Collections.Generic.List<string>(PlayerSettings.GetScriptingDefineSymbols(target)
                .Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries));
            if (release && !list.Contains(D)) { list.Add(D); PlayerSettings.SetScriptingDefineSymbols(target, string.Join(";", list)); }
            Debug.Log("[Think Fuel] " + (list.Contains(D) ? "RELEASE build (App.Beta off)." : "Beta build (App.Beta on)."));
        }

        /// <summary>Writes Resources/server_key.txt from NAKAMA_SERVER_KEY, if it's set. Never logs the key.</summary>
        public static void WriteServerKey()
        {
            var key = Environment.GetEnvironmentVariable("NAKAMA_SERVER_KEY");
            if (string.IsNullOrEmpty(key)) { Debug.LogWarning("[Think Fuel] NAKAMA_SERVER_KEY isn't set: this build will play offline only."); return; }
            Directory.CreateDirectory("Assets/Resources");
            File.WriteAllText("Assets/Resources/server_key.txt", key.Trim());
            AssetDatabase.ImportAsset("Assets/Resources/server_key.txt", ImportAssetOptions.ForceSynchronousImport);
            Debug.Log("[Think Fuel] Server key added to the build (" + key.Trim().Length + " characters).");
        }
    }
}
