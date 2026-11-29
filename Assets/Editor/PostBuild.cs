// After an iOS export, marks the app as using only standard encryption (HTTPS),
// so App Store Connect stops asking the export compliance question on every build,
// and sets the message iOS shows when the player picks an account picture from Photos.
// Runs late (order 999) so it wins over the NativeGallery plugin's default message.
// Also turns on the Sign in with Apple capability (the App Store provisioning profile includes it).
#if UNITY_IOS
using System.IO;
using UnityEditor;
using UnityEditor.Callbacks;
using UnityEditor.iOS.Xcode;

namespace ThinkFuel.Editor
{
    public static class PostBuild
    {
        [PostProcessBuild(999)]
        public static void OnPostprocessBuild(BuildTarget target, string path)
        {
            if (target != BuildTarget.iOS) return;
            var plistPath = Path.Combine(path, "Info.plist");
            var plist = new PlistDocument();
            plist.ReadFromFile(plistPath);
            plist.root.SetBoolean("ITSAppUsesNonExemptEncryption", false);
            plist.root.SetString("NSPhotoLibraryUsageDescription", "Think Fuel uses a photo you pick as your account picture. It stays on your phone.");
            plist.WriteToFile(plistPath);

            var projectPath = PBXProject.GetPBXProjectPath(path);
            var project = new PBXProject();
            project.ReadFromFile(projectPath);
            var capabilities = new ProjectCapabilityManager(projectPath, "Unity-iPhone/ThinkFuel.entitlements", null, project.GetUnityMainTargetGuid());
            capabilities.AddSignInWithApple();
            capabilities.WriteToFile();
        }
    }
}
#endif
