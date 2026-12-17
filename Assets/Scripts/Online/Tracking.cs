// Think Fuel: the App Tracking Transparency question (Mike, Dec 15 2026). Asked once, at first launch, right after the
// OrbitNorth intro and before the menu, so LevelPlay starts knowing the answer. iOS keeps the answer and never shows the
// prompt twice; players can change it later in iOS Settings > Privacy & Security > Tracking.
// The prompt's text is NSUserTrackingUsageDescription, set in Editor/PostBuild.cs. The native half is
// Plugins/iOS/ThinkFuelTracking.mm. In the editor and on other platforms this does nothing.
using System;
using System.Collections;
using UnityEngine;
#if UNITY_IOS && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif

namespace ThinkFuel.Online
{
    public static class Tracking
    {
#if UNITY_IOS && !UNITY_EDITOR
        [DllImport("__Internal")] static extern int TF_AttStatus();
        [DllImport("__Internal")] static extern void TF_AttRequest();
        [DllImport("__Internal")] static extern int TF_AttAnswered();
#endif

        /// <summary>Apple's status: 0 not asked yet, 1 restricted, 2 denied, 3 allowed (also on iOS before 14, and off iOS).</summary>
        public static int Status
        {
            get
            {
#if UNITY_IOS && !UNITY_EDITOR
                try { return TF_AttStatus(); } catch (Exception) { return 3; }
#else
                return 3;
#endif
            }
        }

        public static string StatusName { get { switch (Status) { case 0: return "not asked"; case 1: return "restricted"; case 2: return "not allowed"; default: return "allowed"; } } }

        /// <summary>Shows the prompt if the player hasn't answered yet, waits for the answer, then runs done.
        /// Already answered (or not an iPhone): done runs straight away.</summary>
        public static IEnumerator Ask(Action done)
        {
#if UNITY_IOS && !UNITY_EDITOR
            if (Status == 0)
            {
                // iOS ignores the request while the app isn't active yet (it then answers "not asked" at once), so
                // try up to twice, a moment apart. If it's still unanswered, the menu goes on and it's asked next launch.
                for (int attempt = 0; attempt < 2 && Status == 0; attempt++)
                {
                    float wait = 0;
                    while (!Application.isFocused && wait < 3f) { wait += Time.unscaledDeltaTime; yield return null; }
                    bool ok = true;
                    try { TF_AttRequest(); } catch (Exception e) { Debug.LogWarning("[Think Fuel] Tracking prompt: " + e.Message); ok = false; }
                    if (!ok) break;
                    while (TF_AttAnswered() == 0) yield return null;   // the system prompt is up: wait for the player
                    if (Status == 0) yield return new WaitForSecondsRealtime(.5f);
                }
                Debug.Log("[Think Fuel] Tracking: " + StatusName);
            }
#endif
            if (done != null) done();
            yield break;
        }
    }
}
