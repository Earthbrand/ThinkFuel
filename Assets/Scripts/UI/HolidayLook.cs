// Think Fuel: holiday themes (OrbitNorth holiday standard, level 2: menu and UI). Dec 11 2026.
// Winter (Dec 1 to Jan 15): icy header with a snow cap and snow falling. Halloween (Oct 15 to Nov 1): orange and purple,
// falling leaves. Canada Day (Jun 28 to Jul 2): red and white, falling maple leaves. The header always shows it; the home
// screen gets a light fall of the same. Nothing covers a puzzle or a card table, and nothing takes a tap.
// The calendar: Core/HolidayThemes.cs reads the studio's holidays.json (the copy in Resources/Holidays, or the server's newer
// one from holidays_get, kept on the phone). Settings > Holiday themes switches it off (thinkfuel.holidays).
using System.Collections.Generic;
using ThinkFuel.Core;
using ThinkFuel.Online;
using UnityEngine;
using UnityEngine.UI;

namespace ThinkFuel.UI
{
    public static class HolidayTheme
    {
        const string ToggleKey = "thinkfuel.holidays", SavedKey = "thinkfuel.holidays_calendar";
        static HolidayCalendar calendar;
        static string cached; static System.DateTime cachedDay;

        /// <summary>Settings > Holiday themes (default on).</summary>
        public static bool Enabled
        {
            get { return PlayerPrefs.GetInt(ToggleKey, 1) == 1; }
            set { PlayerPrefs.SetInt(ToggleKey, value ? 1 : 0); PlayerPrefs.Save(); cachedDay = default(System.DateTime); }
        }

        /// <summary>The theme on now (winter, halloween, canada_day) or null. The one place that decides it.</summary>
        public static string Current
        {
            get
            {
                if (!Enabled) return null;
                var today = System.DateTime.Now.Date;
                if (today == cachedDay) return cached;
                Load();
                cached = calendar == null ? null : calendar.ThemeFor(today, HolidayCalendar.Supported);
                cachedDay = today;
                return cached;
            }
        }

        /// <summary>For tests and date checks: the theme for any date, ignoring the toggle.</summary>
        public static string For(System.DateTime day) { Load(); return calendar == null ? null : calendar.ThemeFor(day, HolidayCalendar.Supported); }

        static void Load()
        {
            if (calendar != null) return;
            var ta = Resources.Load<TextAsset>("Holidays/holidays");
            var shipped = ta != null ? HolidayCalendar.Parse(ta.text) : null;
            var saved = HolidayCalendar.Parse(PlayerPrefs.GetString(SavedKey, ""));
            calendar = saved != null && saved.NewerThan(shipped) ? saved : shipped;
        }

        /// <summary>After connecting: the server's copy of the shared calendar, kept if it's newer. True if the theme changed.</summary>
        public static async System.Threading.Tasks.Task<bool> Refresh()
        {
            var json = await ServerLink.HolidaysGet();
            var fresh = HolidayCalendar.Parse(json);
            Load();
            if (fresh == null || !fresh.NewerThan(calendar)) return false;
            var before = Current;
            calendar = fresh; cachedDay = default(System.DateTime);
            PlayerPrefs.SetString(SavedKey, json); PlayerPrefs.Save();
            return Current != before;
        }

        /// <summary>Forget today's answer (the app came back from the background; the date may have changed).</summary>
        public static void Recheck() { cachedDay = default(System.DateTime); }

        // ---------- the look ----------
        public struct Look { public Color rule, slash; public Color[] bits; public bool leaves, cap; }

        public static bool TryLook(string id, out Look look)
        {
            look = new Look();
            switch (id)
            {
                case "winter":
                    look.rule = Theme.Hex("8fd0f5"); look.slash = Theme.Hex("d8f0ff"); look.cap = true;
                    look.bits = new[] { Color.white, Theme.Hex("dff2ff") }; return true;
                case "halloween":
                    look.rule = Theme.Hex("ff7a00"); look.slash = Theme.Hex("7a35b0"); look.leaves = true;
                    look.bits = new[] { Theme.Hex("ff8a1c"), Theme.Hex("c4521a"), Theme.Hex("8a4bc4"), Theme.Hex("e0a030") }; return true;
                case "canada_day":
                    look.rule = Theme.Hex("d52b1e"); look.slash = Color.white; look.leaves = true;
                    look.bits = new[] { Theme.Hex("d52b1e"), Color.white, Theme.Hex("e8473b") }; return true;
            }
            return false;
        }

        static Texture2D leaf;
        /// <summary>A small maple leaf, drawn once (white, tinted per particle).</summary>
        public static Texture2D Leaf
        {
            get
            {
                if (leaf != null) return leaf;
                const int n = 64; leaf = new Texture2D(n, n, TextureFormat.RGBA32, false); leaf.wrapMode = TextureWrapMode.Clamp;
                // Outline of a maple leaf (11 points a side, mirrored), in 0..1, stem at the bottom.
                float[] half = { .5f,1f, .58f,.86f, .7f,.9f, .66f,.72f, .9f,.78f, .84f,.62f, .98f,.58f, .76f,.42f, .8f,.3f, .56f,.34f, .53f,.12f, .5f,.12f };
                var poly = new List<Vector2>();
                for (int k = 0; k < half.Length; k += 2) poly.Add(new Vector2(half[k], half[k + 1]));
                for (int k = half.Length - 2; k >= 0; k -= 2) poly.Add(new Vector2(1 - half[k], half[k + 1]));
                var px = new Color32[n * n];
                for (int y = 0; y < n; y++)
                    for (int x = 0; x < n; x++)
                    {
                        float fx = (x + .5f) / n, fy = (y + .5f) / n;
                        bool inside = Inside(poly, fx, fy) || (Mathf.Abs(fx - .5f) < .025f && fy < .14f && fy > .02f);   // the stem
                        px[y * n + x] = inside ? new Color32(255, 255, 255, 255) : new Color32(255, 255, 255, 0);
                    }
                leaf.SetPixels32(px); leaf.Apply();
                return leaf;
            }
        }

        static bool Inside(List<Vector2> p, float x, float y)
        {
            bool c = false;
            for (int i = 0, j = p.Count - 1; i < p.Count; j = i++)
                if ((p[i].y > y) != (p[j].y > y) && x < (p[j].x - p[i].x) * (y - p[i].y) / (p[j].y - p[i].y) + p[i].x) c = !c;
            return c;
        }
    }

    /// <summary>Snow or leaves drifting down inside a rect. Light: a few dozen images, no taps.</summary>
    public class HolidayFall : MonoBehaviour
    {
        RectTransform area; readonly List<RectTransform> bits = new List<RectTransform>();
        readonly List<Vector3> motion = new List<Vector3>();   // x drift, fall speed, spin
        float t;

        public static void Add(RectTransform parent, HolidayTheme.Look look, int count, float size, float alpha)
        {
            var layer = K.Rect(parent, "HolidayFall"); layer.SetAsLastSibling();
            layer.gameObject.AddComponent<RectMask2D>();
            var f = layer.gameObject.AddComponent<HolidayFall>(); f.area = layer;
            var rnd = new System.Random(System.DateTime.Now.Millisecond);
            for (int i = 0; i < count; i++)
            {
                var c = look.bits[i % look.bits.Length]; c.a = alpha * (.6f + .4f * (float)rnd.NextDouble());
                var img = K.Raw(layer, "Bit", look.leaves ? (Texture)HolidayTheme.Leaf : Theme.Circle, c); img.raycastTarget = false;
                var rt = img.rectTransform; rt.anchorMin = rt.anchorMax = new Vector2((float)rnd.NextDouble(), (float)rnd.NextDouble());
                float s = size * (.55f + .6f * (float)rnd.NextDouble()); rt.sizeDelta = new Vector2(s, s);
                f.bits.Add(rt);
                f.motion.Add(new Vector3(((float)rnd.NextDouble() - .5f) * .02f, .03f + .05f * (float)rnd.NextDouble(), look.leaves ? ((float)rnd.NextDouble() - .5f) * 90 : 0));
            }
        }

        void Update()
        {
            if (area == null) return;
            float dt = Mathf.Min(Time.unscaledDeltaTime, .1f); t += dt;
            for (int i = 0; i < bits.Count; i++)
            {
                var rt = bits[i]; var m = motion[i]; var a = rt.anchorMin;
                a.y -= m.y * dt; a.x += (m.x + Mathf.Sin(t * .8f + i) * .01f) * dt;
                if (a.y < -.05f) { a.y = 1.05f; a.x = Random.value; }
                if (a.x < -.05f) a.x = 1.05f; else if (a.x > 1.05f) a.x = -.05f;
                rt.anchorMin = rt.anchorMax = a;
                if (m.z != 0) rt.localEulerAngles = new Vector3(0, 0, rt.localEulerAngles.z + m.z * dt);
            }
        }
    }

    public partial class App
    {
        /// <summary>BuildHeader: the holiday colours, a snow cap in winter, and a few flakes or leaves falling in the bar.</summary>
        string holidayDrawn;   // the theme the header shows now (so a date change can redraw it)

        void HolidayHeader(Image bar)
        {
            holidayDrawn = HolidayTheme.Current;
            HolidayTheme.Look look;
            if (!HolidayTheme.TryLook(holidayDrawn, out look)) return;
            var slash = bar.transform.Find("Slash"); if (slash != null) slash.GetComponent<Image>().color = look.slash;
            var rule = bar.transform.Find("Underline"); if (rule != null) rule.GetComponent<Image>().color = look.rule;
            if (look.cap && rule != null)
            {
                // A row of snow lumps sitting on the line.
                var cap = K.Rect(bar.transform, "SnowCap"); cap.anchorMin = new Vector2(0, 0); cap.anchorMax = new Vector2(1, 0);
                cap.pivot = new Vector2(.5f, 0); cap.sizeDelta = new Vector2(0, 9); cap.anchoredPosition = new Vector2(0, 1);
                for (int i = 0; i < 26; i++)
                {
                    var lump = K.Raw(cap, "Lump", Theme.Circle, Color.white); lump.raycastTarget = false;
                    float x = i / 25f, w = .045f + .02f * Mathf.Abs(Mathf.Sin(i * 2.3f));
                    K.Place(lump.rectTransform, x - w / 2, 0, x + w / 2, .75f + .25f * Mathf.Abs(Mathf.Sin(i * 1.7f)));
                }
            }
            HolidayFall.Add((RectTransform)bar.transform, look, 14, 9, .7f);
        }

        /// <summary>Home: a light fall over the screen (no taps, behind nothing the player needs).</summary>
        void HolidayHome(RectTransform area)
        {
            HolidayTheme.Look look;
            if (!HolidayTheme.TryLook(HolidayTheme.Current, out look)) return;
            HolidayFall.Add(area, look, 26, look.leaves ? 18 : 10, look.leaves ? .55f : .6f);
        }

        /// <summary>After connecting: pick up a newer calendar from the server, and redraw if the theme changed.</summary>
        async void RefreshHolidays()
        {
            bool changed = await HolidayTheme.Refresh();
            if (changed) { BuildHeader(); if (currentScreen == (System.Action)Home) Show(Home, currentTab); }
        }
    }
}
