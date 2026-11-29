// Checks the shared OrbitNorth intro is in the project before a build (README in C:\Server\studio\intro).
// Version in use: 2026-11-28. The clips live in Assets/OrbitNorth/Resources/OrbitNorth/ and are never edited here.
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;
using UnityEngine.Video;

namespace ThinkFuel.Editor
{
    public static class IntroCheck
    {
        public const string IntroVersion = "2026-11-28";

        /// <summary>True when both intro clips load from Resources. Logs an error for each missing clip.</summary>
        public static bool ClipsPresent()
        {
            bool ok = true;
            foreach (var path in new[] { OrbitNorth.Studio.OrbitNorthIntro.PortraitClip, OrbitNorth.Studio.OrbitNorthIntro.LandscapeClip })
            {
                if (Resources.Load<VideoClip>(path) == null) { Debug.LogError("[Think Fuel] OrbitNorth intro clip missing: Resources/" + path + ".mp4"); ok = false; }
            }
            return ok;
        }

        /// <summary>Stops a build that would ship without the studio intro.</summary>
        public static void RequireClips()
        {
            if (!ClipsPresent()) throw new BuildFailedException("The OrbitNorth intro clips are missing (copy them from C:\\Server\\studio\\intro).");
            Debug.Log("[Think Fuel] OrbitNorth intro " + IntroVersion + " present.");
        }

        [MenuItem("Think Fuel/Check OrbitNorth intro")]
        static void Menu()
        {
            EditorUtility.DisplayDialog("OrbitNorth intro", ClipsPresent() ? "Both intro clips load. Version " + IntroVersion + "." : "A clip is missing. See the Console.", "OK");
        }
    }
}
