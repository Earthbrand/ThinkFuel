// Settings: opened from the account menu. The studio's two sound sliders (Music, Sound effects), and whether the puzzle clock shows.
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
            // OrbitNorth sound standard: Music (default 70%) and Sound effects (default 80%), saved on this phone.
            SliderRow(col, "Music", Sfx.MusicVolume, v => Sfx.MusicVolume = v);
            SliderRow(col, "Sound effects", Sfx.Volume, v => { Sfx.Volume = v; Sfx.Play("ui_tap"); });

            HelpHeading(col, "LOOK");
            SettingRow(col, "Holiday themes", new[] { "ON", "OFF" }, HolidayTheme.Enabled ? 0 : 1, k => { HolidayTheme.Enabled = k == 0; BuildHeader(); });

            HelpHeading(col, "PLAYING");
            SettingRow(col, "Puzzle clock", new[] { "SHOW", "HIDE" }, ShowTimer ? 0 : 1, k => ShowTimer = k == 0);
            HelpText(col, "Hidden or not, the clock still counts for points and par.", Theme.Soft);

            HelpHeading(col, "MORE");
            HelpButton(col, "HELP", Theme.Panel, OpenHelp, 54);
            HelpButton(col, "PRIVACY POLICY", Theme.Panel, OpenPrivacy, 54);
            HelpButton(col, "TERMS OF USE", Theme.Panel, OpenTerms, 54);
            HelpText(col, "Think Fuel " + AppVersion() + " · OrbitNorth Software · Made in Canada", Theme.Soft);
            if (Beta)   // for testers
            {
                HelpText(col, "Ads: " + ThinkFuel.Online.Ads.State + " · rewards " + adsMode + " mode · tracking " + ThinkFuel.Online.Tracking.StatusName, Theme.Soft);
                HelpButton(col, "AD TEST SUITE", Theme.Panel, () =>
                {
                    if (!ThinkFuel.Online.Ads.OpenTestSuite()) Toast(Application.isEditor ? "The ad test suite runs on a phone" : "Ads haven't started yet. Try again in a moment.");
                }, 54);
            }
        }

        /// <summary>A labelled row of choice buttons; the chosen one is yellow.</summary>
        /// <summary>A labelled 0-100% slider; set is called as it moves.</summary>
        void SliderRow(RectTransform col, string label, float value, Action<float> set)
        {
            var row = K.Rect(col, "Setting");
            row.gameObject.AddComponent<LayoutElement>().minHeight = 58;
            var panel = K.Panel(row, Theme.Panel, 3, 2, .5f);
            var t = K.Label(panel, label.ToUpperInvariant(), Theme.Display, 19, Theme.Ink, TextAnchor.MiddleLeft, true);
            K.Place(t.rectTransform, 0, 0, .42f, 1); t.rectTransform.offsetMin = new Vector2(14, 0); t.raycastTarget = false;
            var pct = K.Label(panel, Mathf.RoundToInt(value * 100) + "%", Theme.Display, 18, Theme.Yellow, TextAnchor.MiddleRight, true);
            K.Place(pct.rectTransform, .84f, 0, 1, 1); pct.rectTransform.offsetMax = new Vector2(-14, 0); pct.raycastTarget = false;

            var area = K.Rect(panel, "Slider"); K.Place(area, .43f, .3f, .82f, .7f);
            var track = area.gameObject.AddComponent<Image>(); track.color = Theme.Hex("141414");
            var fillArea = K.Rect(area, "Fill Area"); K.Place(fillArea, 0, 0, 1, 1);
            var fill = K.Rect(fillArea, "Fill"); fill.gameObject.AddComponent<Image>().color = Theme.Yellow; fill.sizeDelta = Vector2.zero;
            var handleArea = K.Rect(area, "Handle Area"); K.Place(handleArea, 0, 0, 1, 1); handleArea.offsetMin = new Vector2(11, 0); handleArea.offsetMax = new Vector2(-11, 0);
            var handle = K.Rect(handleArea, "Handle");
            handle.anchorMin = new Vector2(0, 0); handle.anchorMax = new Vector2(0, 1); handle.sizeDelta = new Vector2(34, 14);   // a round knob a little taller than the track
            var knob = K.Raw(handle, "Knob", Theme.Circle, Theme.Ink);

            var s = area.gameObject.AddComponent<Slider>();
            s.fillRect = fill; s.handleRect = handle; s.targetGraphic = knob; s.direction = Slider.Direction.LeftToRight;
            s.minValue = 0; s.maxValue = 1; s.value = value;
            s.onValueChanged.AddListener(v => { pct.text = Mathf.RoundToInt(v * 100) + "%"; set(v); });
        }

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
