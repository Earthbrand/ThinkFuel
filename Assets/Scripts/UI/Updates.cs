// Update check: when the app connects, it asks the server for the newest build (app_version) and compares it
// with its own build number.
//   older than the minimum -> UPDATE NEEDED: a dialog with only UPDATE (it comes back if they return without updating)
//   older than the latest  -> UPDATE AVAILABLE: UPDATE or LATER, asked at most once a day for each new build
// Builds with no build number (the editor, local builds) skip the check. UPDATE opens the server's url:
// TestFlight during the beta, the App Store page once the game is live.
using System;
using System.Threading.Tasks;
using ThinkFuel.Online;
using UnityEngine;

namespace ThinkFuel.UI
{
    public partial class App
    {
        AppVersionInfo mustUpdate;

        /// <summary>Where invites send people: set on the server (app_version.invite_url), so the TestFlight public link
        /// can be used during the beta and the App Store link after launch without a new build.</summary>
        static string InviteLink { get { return PlayerPrefs.GetString("tf.inviteUrl", "https://thinkfuel.app"); } }

        /// <summary>True when this build is below the minimum (the UPDATE NEEDED dialog is up).</summary>
        async Task<bool> CheckForUpdate()
        {
            int mine = BuildNumber();
            AppVersionInfo v;
            try { v = await ServerLink.AppVersion(); } catch (Exception) { return false; }
            if (v == null) return false;
            if (!string.IsNullOrEmpty(v.invite_url)) { PlayerPrefs.SetString("tf.inviteUrl", v.invite_url); PlayerPrefs.Save(); }
            if (mine <= 0) return false;   // no build number (editor, local builds): skip the update part
            if (v.minimum > 0 && mine < v.minimum) { mustUpdate = v; ShowMustUpdate(); return true; }
            if (v.latest <= mine) return false;
            string key = "tf.updateAsked." + v.latest;
            string today = DateTime.Today.ToString("yyyyMMdd");
            if (PlayerPrefs.GetString(key, "") == today) return false;
            PlayerPrefs.SetString(key, today); PlayerPrefs.Save();
            Sfx.Play("message_in");
            Dialog("UPDATE AVAILABLE", UpdateText(v, "A new version of Think Fuel is ready, with fixes and new puzzles."),
                new[] { "LATER", "UPDATE" },
                new Action[] { CloseDialog, () => { CloseDialog(); OpenUpdate(v); } },
                new[] { Theme.News, Theme.Gold });
            return false;
        }

        void ShowMustUpdate()
        {
            var v = mustUpdate; if (v == null) return;
            Dialog("UPDATE NEEDED", UpdateText(v, "This version of Think Fuel is too old to keep playing online. Update to carry on: your progress is safe."),
                new[] { "UPDATE" }, new Action[] { () => OpenUpdate(v) }, new[] { Theme.Gold });
        }

        static string UpdateText(AppVersionInfo v, string fallback)
        {
            return string.IsNullOrEmpty(v.message) ? fallback : v.message;
        }

        static void OpenUpdate(AppVersionInfo v)
        {
            Application.OpenURL(string.IsNullOrEmpty(v.url) ? "itms-beta://" : v.url);
        }
    }
}
