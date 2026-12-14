// Think Fuel: the OrbitNorth holiday theme calendar (HOLIDAY-STANDARD.md, Dec 11 2026).
// Reads the studio's shared holidays.json and says which theme is on for a date: themes run from 00:00 on their start date
// to the end of their end date, in the player's local time; a range whose end is before its start runs over New Year;
// Easter and Thanksgiving move, so they use the calendar's table of dates and fall back to the rule for years past it;
// when two overlap the higher priority wins, and a game that hasn't got the winner shows the next one down.
// The look itself is in UI/HolidayLook.cs. Separate from Holidays.cs, which is the holiday daily puzzles (Christmas week etc.).
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

namespace ThinkFuel.Core
{
    public class HolidayCalendar
    {
        public class Entry
        {
            public string Id, Name; public int Priority; public bool Required;
            public string Start, End;                                  // "MM-DD" for fixed holidays
            public Dictionary<int, string[]> Dates = new Dictionary<int, string[]>();   // moving holidays: year -> [start, end]
        }

        public int Version; public string Updated = "";
        public List<Entry> Holidays = new List<Entry>();
        public HashSet<string> Off = new HashSet<string>();

        /// <summary>The themes Think Fuel has built (level 2: menu and UI). The three required ones.</summary>
        public static readonly string[] Supported = { "winter", "halloween", "canada_day" };

        /// <summary>Parses holidays.json; null if it can't.</summary>
        public static HolidayCalendar Parse(string json)
        {
            try
            {
                var root = new Json(json).Value() as Dictionary<string, object>;
                if (root == null) return null;
                var c = new HolidayCalendar();
                object v;
                if (root.TryGetValue("version", out v) && v is double) c.Version = (int)(double)v;
                if (root.TryGetValue("updated", out v) && v is string) c.Updated = (string)v;
                if (root.TryGetValue("off", out v) && v is List<object>) foreach (var o in (List<object>)v) if (o is string) c.Off.Add((string)o);
                if (!root.TryGetValue("holidays", out v) || !(v is List<object>)) return null;
                foreach (var o in (List<object>)v)
                {
                    var h = o as Dictionary<string, object>; if (h == null) continue;
                    var e = new Entry();
                    e.Id = Str(h, "id"); e.Name = Str(h, "name"); e.Start = Str(h, "start"); e.End = Str(h, "end");
                    if (h.TryGetValue("priority", out v) && v is double) e.Priority = (int)(double)v;
                    if (h.TryGetValue("required", out v) && v is bool) e.Required = (bool)v;
                    if (h.TryGetValue("dates", out v) && v is Dictionary<string, object>)
                        foreach (var kv in (Dictionary<string, object>)v)
                        {
                            int year; var pair = kv.Value as List<object>;
                            if (int.TryParse(kv.Key, out year) && pair != null && pair.Count == 2) e.Dates[year] = new[] { (string)pair[0], (string)pair[1] };
                        }
                    if (!string.IsNullOrEmpty(e.Id)) c.Holidays.Add(e);
                }
                return c;
            }
            catch (Exception) { return null; }
        }

        static string Str(Dictionary<string, object> h, string k) { object v; return h.TryGetValue(k, out v) ? v as string : null; }

        /// <summary>True if this copy is newer than the other (by version, then updated).</summary>
        public bool NewerThan(HolidayCalendar other)
        {
            if (other == null) return true;
            if (Version != other.Version) return Version > other.Version;
            return string.CompareOrdinal(Updated ?? "", other.Updated ?? "") > 0;
        }

        /// <summary>The theme for this local date among the ones the game has, by priority; null for none.</summary>
        public string ThemeFor(DateTime local, IEnumerable<string> supported)
        {
            var have = new HashSet<string>(supported);
            Entry best = null;
            foreach (var h in Holidays)
            {
                if (!have.Contains(h.Id) || Off.Contains(h.Id) || !IsOn(h, local.Date)) continue;
                if (best == null || h.Priority > best.Priority) best = h;
            }
            return best == null ? null : best.Id;
        }

        /// <summary>Is this holiday on for the date (any game, ignoring priority)?</summary>
        public static bool IsOn(Entry h, DateTime day)
        {
            if (h.Start != null && h.End != null)
            {
                int s = MonthDay(h.Start), e = MonthDay(h.End), d = day.Month * 100 + day.Day;
                return s <= e ? d >= s && d <= e : d >= s || d <= e;   // end before start: runs over New Year
            }
            DateTime from, to;
            return Range(h, day.Year, out from, out to) && day >= from && day <= to;
        }

        /// <summary>A moving holiday's dates for a year: the calendar's table, or the rule past it.</summary>
        static bool Range(Entry h, int year, out DateTime from, out DateTime to)
        {
            string[] pair;
            if (h.Dates.TryGetValue(year, out pair))
            {
                from = Date(year, pair[0]); to = Date(year, pair[1]); return true;
            }
            if (h.Id == "easter") { var sunday = EasterSunday(year); from = sunday.AddDays(-9); to = sunday.AddDays(1); return true; }
            if (h.Id == "thanksgiving")
            {
                var first = new DateTime(year, 10, 1); int toMonday = ((int)DayOfWeek.Monday - (int)first.DayOfWeek + 7) % 7;
                var monday = first.AddDays(toMonday + 7);                 // the 2nd Monday of October
                from = monday.AddDays(-3); to = monday.AddDays(1); return true;
            }
            from = to = DateTime.MinValue; return false;
        }

        static int MonthDay(string mmdd) { var p = mmdd.Split('-'); return int.Parse(p[0]) * 100 + int.Parse(p[1]); }
        static DateTime Date(int year, string mmdd) { var p = mmdd.Split('-'); return new DateTime(year, int.Parse(p[0]), int.Parse(p[1])); }

        /// <summary>Western Easter Sunday (anonymous Gregorian algorithm).</summary>
        public static DateTime EasterSunday(int y)
        {
            int a = y % 19, b = y / 100, c = y % 100, d = b / 4, e = b % 4, f = (b + 8) / 25, g = (b - f + 1) / 3;
            int h = (19 * a + b - d - g + 15) % 30, i = c / 4, k = c % 4, l = (32 + 2 * e + 2 * i - h - k) % 7, m = (a + 11 * h + 22 * l) / 451;
            int month = (h + l - 7 * m + 114) / 31, day = (h + l - 7 * m + 114) % 31 + 1;
            return new DateTime(y, month, day);
        }

        // ---------- a small JSON reader (objects, arrays, strings, numbers, true/false/null) ----------
        class Json
        {
            readonly string s; int i;
            public Json(string text) { s = text ?? ""; }
            void Ws() { while (i < s.Length && char.IsWhiteSpace(s[i])) i++; }
            public object Value()
            {
                Ws(); if (i >= s.Length) throw new FormatException("end");
                char ch = s[i];
                if (ch == '{') { i++; var o = new Dictionary<string, object>(); Ws(); if (s[i] == '}') { i++; return o; }
                    while (true) { Ws(); var k = (string)Value(); Ws(); if (s[i++] != ':') throw new FormatException(":"); o[k] = Value(); Ws(); if (s[i] == ',') { i++; continue; } if (s[i++] == '}') return o; throw new FormatException("}"); } }
                if (ch == '[') { i++; var a = new List<object>(); Ws(); if (s[i] == ']') { i++; return a; }
                    while (true) { a.Add(Value()); Ws(); if (s[i] == ',') { i++; continue; } if (s[i++] == ']') return a; throw new FormatException("]"); } }
                if (ch == '"') { i++; var b = new StringBuilder();
                    while (s[i] != '"') { if (s[i] == '\\') { i++; char e = s[i++]; if (e == 'n') b.Append('\n'); else if (e == 't') b.Append('\t'); else if (e == 'u') { b.Append((char)Convert.ToInt32(s.Substring(i, 4), 16)); i += 4; } else b.Append(e); } else b.Append(s[i++]); }
                    i++; return b.ToString(); }
                if (s.Substring(i).StartsWith("true")) { i += 4; return true; }
                if (s.Substring(i).StartsWith("false")) { i += 5; return false; }
                if (s.Substring(i).StartsWith("null")) { i += 4; return null; }
                int st = i; while (i < s.Length && "+-0123456789.eE".IndexOf(s[i]) >= 0) i++;
                return double.Parse(s.Substring(st, i - st), CultureInfo.InvariantCulture);
            }
        }
    }
}
