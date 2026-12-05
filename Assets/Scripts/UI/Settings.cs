// Settings: opened from the account menu. Sound effects on/off, volume, and whether the puzzle clock shows.
// These are settings for this phone, kept in PlayerPrefs (they don't sync with the account).
using System;
using UnityEngine;
using UnityEngine.UI;

namespace ThinkFuel.UI
{
    public partial class App
    {
        string settingsFrom = "home";

        void OpenSettings() { CloseMenu(); settingsFrom = currentTab; Show(SettingsScreen, null); }

        /// <summary>Show the running clock on puzzles and card games (it still counts for scores when hidden).</summary>
        static bool ShowTimer { get { return PlayerPrefs.GetInt("tf.timer", 1) == 1; } set { PlayerPrefs.SetInt("tf.timer", value ? 1 : 0); PlayerPrefs.Save(); } }

        void SettingsScreen()
        {
            var col = HelpPage("SETTINGS", () => GoTab(settingsFrom));

            HelpHeading(col, "SOUND");
            SettingRow(col, "Sound effects", new[] { "ON", "OFF" }, Sfx.On ? 0 : 1, k => { Sfx.On = k == 0; if (Sfx.On) Sfx.Play("good"); });
            SettingRow(col, "Volume", new[] { "LOW", "MED", "HIGH" }, Sfx.Level, k => { Sfx.Level = k; Sfx.Play("good"); });

            HelpHeading(col, "PLAYING");
            SettingRow(col, "Puzzle clock", new[] { "SHOW", "HIDE" }, ShowTimer ? 0 : 1, k => ShowTimer = k == 0);
            HelpText(col, "Hidden or not, the clock still counts for points and par.", Theme.Soft);

            HelpHeading(col, "MORE");
            HelpButton(col, "HELP", Theme.Panel, OpenHelp, 54);
            HelpButton(col, "PRIVACY POLICY", Theme.Panel, OpenPrivacy, 54);
            HelpText(col, "Think Fuel " + AppVersion() + " · OrbitNorth Software · Made in Canada", Theme.Soft);
            if (Beta)   // for testers
            {
                HelpText(col, "Ads: " + ThinkFuel.Online.Ads.State + " · rewards " + adsMode + " mode", Theme.Soft);
                HelpButton(col, "AD TEST SUITE", Theme.Panel, () =>
                {
                    if (!ThinkFuel.Online.Ads.OpenTestSuite()) Toast(Application.isEditor ? "The ad test suite runs on a phone" : "Ads haven't started yet. Try again in a moment.");
                }, 54);
            }
        }

        /// <summary>A labelled row of choice buttons; the chosen one is yellow.</summary>
        void SettingRow(RectTransform col, string label, string[] choices, int chosen, Action<int> pick)
        {
            var row = K.Rect(col, "Setting");
            row.gameObject.AddComponent<LayoutElement>().minHeight = 58;
            var panel = K.Panel(row, Theme.Panel, 3, 2, .5f);
            var t = K.Label(panel, label.ToUpperInvariant(), Theme.Display, 19, Theme.Ink, TextAnchor.MiddleLeft, true);
            K.Place(t.rectTransform, 0, 0, .42f, 1); t.rectTransform.offsetMin = new Vector2(14, 0); t.raycastTarget = false;
            var buttons = new RectTransform[choices.Length];
            for (int k = 0; k < choices.Length; k++)
            {
                int kk = k; float w = .56f / choices.Length;
                var b = K.Rect(panel, "Choice" + k); K.Place(b, .43f + k * w, 0, .43f + (k + 1) * w, 1, 6);
                buttons[k] = b;
                K.TextButton(b, choices[k], k == chosen ? Theme.Yellow : Theme.News, Theme.Hex("141414"), () =>
                {
                    pick(kk);
                    for (int j = 0; j < buttons.Length; j++)
                    {
                        // Recolour in place (no redraw, so the page doesn't jump).
                        var fill = buttons[j].GetComponentsInChildren<Image>(true);
                        foreach (var img in fill) if (img.name == "Fill") img.color = j == kk ? Theme.Yellow : Theme.News;
                    }
                }, 16);
            }
        }
    }
}
