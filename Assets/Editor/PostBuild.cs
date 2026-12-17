// After an iOS export, marks the app as using only standard encryption (HTTPS),
// so App Store Connect stops asking the export compliance question on every build,
// and sets the message iOS shows when the player picks an account picture from Photos.
// Runs late (order 999) so it wins over the NativeGallery plugin's default message.
// Also turns on the Sign in with Apple capability (the App Store provisioning profile includes it).
// Ads and tracking (Mike, Dec 15 2026: ask App Tracking Transparency at first launch):
//  • NSUserTrackingUsageDescription: the text in Apple's tracking prompt (Online/Tracking.cs asks it).
//  • SKAdNetworkItems from Editor/iOS/SKAdNetworkIds.txt (LevelPlay's official lists for ironSource and Unity Ads).
//  • AppTrackingTransparency.framework for Plugins/iOS/ThinkFuelTracking.mm.
//  • The app's privacy manifest, PrivacyInfo.xcprivacy, from Editor/iOS/PrivacyInfo.xcprivacy.txt.
#if UNITY_IOS
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Callbacks;
using UnityEditor.iOS.Xcode;
using UnityEngine;

namespace ThinkFuel.Editor
{
    public static class PostBuild
    {
        public const string TrackingText = "Allow tracking so Think Fuel can show ads that fit you. Ads keep the game free.";
        const string SkanFile = "Assets/Editor/iOS/SKAdNetworkIds.txt";
        const string ManifestFile = "Assets/Editor/iOS/PrivacyInfo.xcprivacy.txt";

        [PostProcessBuild(999)]
        public static void OnPostprocessBuild(BuildTarget target, string path)
        {
            if (target != BuildTarget.iOS) return;
            var plistPath = Path.Combine(path, "Info.plist");
            var plist = new PlistDocument();
            plist.ReadFromFile(plistPath);
            plist.root.SetBoolean("ITSAppUsesNonExemptEncryption", false);
            plist.root.SetString("NSPhotoLibraryUsageDescription", "Think Fuel uses a photo you pick as your account picture. It stays on your phone.");
            plist.root.SetString("NSUserTrackingUsageDescription", TrackingText);
            int added = AddSkAdNetworkIds(plist.root);
            plist.WriteToFile(plistPath);
            Debug.Log("[Think Fuel] Info.plist: tracking prompt text set, " + added + " SKAdNetwork IDs added.");

            var projectPath = PBXProject.GetPBXProjectPath(path);
            var project = new PBXProject();
            project.ReadFromFile(projectPath);
            // Weak link: the framework only exists from iOS 14 (the app needs iOS 15 anyway).
            project.AddFrameworkToProject(project.GetUnityFrameworkTargetGuid(), "AppTrackingTransparency.framework", true);
            AddPrivacyManifest(project, path);
            project.WriteToFile(projectPath);

            var capabilities = new ProjectCapabilityManager(projectPath, "Unity-iPhone/ThinkFuel.entitlements", null, project.GetUnityMainTargetGuid());
            capabilities.AddSignInWithApple();
            capabilities.WriteToFile();
        }

        /// <summary>Adds each ID from SKAdNetworkIds.txt that Info.plist doesn't have yet; returns how many it added.</summary>
        static int AddSkAdNetworkIds(PlistElementDict root)
        {
            if (!File.Exists(SkanFile)) { Debug.LogWarning("[Think Fuel] " + SkanFile + " is missing: no SKAdNetwork IDs added."); return 0; }
            var items = root.values.ContainsKey("SKAdNetworkItems") ? root["SKAdNetworkItems"].AsArray() : root.CreateArray("SKAdNetworkItems");
            var have = new HashSet<string>();
            foreach (var v in items.values)
            {
                var d = v.AsDict();
                if (d != null && d.values.ContainsKey("SKAdNetworkIdentifier")) have.Add(d["SKAdNetworkIdentifier"].AsString().ToLowerInvariant());
            }
            int added = 0;
            foreach (var raw in File.ReadAllLines(SkanFile))
            {
                var id = raw.Trim().ToLowerInvariant();
                if (id.Length == 0 || id.StartsWith("#") || have.Contains(id)) continue;
                items.AddDict().SetString("SKAdNetworkIdentifier", id);
                have.Add(id); added++;
            }
            return added;
        }

        /// <summary>Copies the app's privacy manifest into the Xcode project and adds it to the app's resources,
        /// unless the export already has one there.</summary>
        static void AddPrivacyManifest(PBXProject project, string path)
        {
            if (!File.Exists(ManifestFile)) { Debug.LogWarning("[Think Fuel] " + ManifestFile + " is missing: no app privacy manifest."); return; }
            const string name = "PrivacyInfo.xcprivacy";
            if (project.FindFileGuidByProjectPath(name) != null) { Debug.Log("[Think Fuel] The Xcode project already has " + name + ": left as it is."); return; }
            File.Copy(ManifestFile, Path.Combine(path, name), true);
            var guid = project.AddFile(name, name, PBXSourceTree.Source);
            project.AddFileToBuild(project.GetUnityMainTargetGuid(), guid);
            Debug.Log("[Think Fuel] App privacy manifest added (" + name + ", tracking on).");
        }
    }
}
#endif
