// Think Fuel: holiday-themed daily challenges. On a holiday the daily set is the three word games plus a
// holiday picture (Pixel Pop) and one logic puzzle, all built from the holiday's own words and pictures.
// Everyone gets the same puzzles on the same day, like any other daily.
//
// Calendar so far:
//   Christmas week: Monday to Sunday of the week with December 24 (Dec 21-27 in 2026), with Christmas Eve,
//                   Christmas Day and Boxing Day named on their days.
//   New Year's Day: January 1.
// More holidays (Canadian federal and provincial, US) get added here once their themes are agreed.
using System;
using System.Collections.Generic;
using System.Linq;

namespace ThinkFuel.Core
{
    public class Holiday
    {
        public string Key;           // "christmas", "newyear"
        public string Name;          // shown on the Daily screen: "CHRISTMAS EVE"
        public string Tagline;       // one line under it
        public string Colour;        // hex accent for the Daily screen
        public int Day;              // day number within the event (0 = first), used to rotate content
        public string SearchTheme; public string[] SearchWords;
        public string[] Five;        // Five Letters answers, in order of the days
        public string[] Pangrams;    // Word Hive words with exactly 7 different letters
        public string[][] Pictures;  // Pixel Pop pictures, 5 x 5

        /// <summary>The holiday version of a daily puzzle type, or null to use the normal one.</summary>
        public IPuzzle Create(string key, long seed)
        {
            var r = new Rng(seed);
            switch (key)
            {
                case "search":
                    if (!WordData.Loaded || SearchWords == null) return null;
                    return new WordSearch(r, 1, SearchTheme, SearchWords);
                case "five":
                    if (!WordData.Loaded || Five == null) return null;
                    var fives = Five.Where(w => w.Length == 5 && WordData.Valid5.Contains(w)).ToList();
                    if (fives.Count == 0) return null;
                    return new FiveLetters(fives[Day % fives.Count], 1);
                case "hive":
                    if (!WordData.Loaded || Pangrams == null) return null;
                    for (int k = 0; k < Pangrams.Length; k++)
                    {
                        var h = WordHive.Themed(r, 1, Pangrams[(Day + k) % Pangrams.Length]);
                        if (h != null) return h;
                    }
                    return null;
                case "pixel":
                    if (Pictures == null || Pictures.Length == 0) return null;
                    return new PixelPop(Pictures[Day % Pictures.Length]);
            }
            return null;
        }
    }

    public static class Holidays
    {
        static readonly string[] ChristmasWords = {
            "REINDEER", "SLEIGH", "TINSEL", "WREATH", "CAROL", "STOCKING", "CHIMNEY", "PRESENT", "RIBBON", "ORNAMENT",
            "HOLLY", "SNOWMAN", "COOKIES", "CANDLE", "ANGEL", "STAR", "BELLS", "ELVES", "MITTENS", "COCOA", "EGGNOG",
            "FROST", "JOLLY", "MERRY", "GIFT", "LIGHTS", "PINE", "SLED", "TOBOGGAN", "TOQUE", "GARLAND", "CANDYCANE",
            "NORTHPOLE", "FEAST", "WINTER", "SNOWFLAKE", "TURKEY", "PUDDING", "GINGER", "CHEER" };
        static readonly string[] BoxingDayWords = {
            "LEFTOVERS", "HOCKEY", "SKATES", "TOBOGGAN", "SNOWSHOE", "COCOA", "PAJAMAS", "NAP", "MOVIE", "PUZZLE",
            "SLED", "TOQUE", "MITTENS", "RINK", "SALE", "BOXES", "FAMILY", "REST", "BLANKET", "COOKIES" };
        static readonly string[] NewYearWords = {
            "MIDNIGHT", "COUNTDOWN", "CONFETTI", "FIREWORKS", "TOAST", "CHEERS", "PARTY", "BALLOON", "CALENDAR",
            "SPARKLER", "DANCE", "MUSIC", "HAPPY", "JANUARY", "GOALS", "CLOCK", "STREAMER", "HATS", "RESOLVE",
            "FRESH", "START", "HOPES", "TWELVE", "BELLS" };

        static readonly string[] ChristmasFive = { "MERRY", "CAROL", "JOLLY", "HOLLY", "ANGEL", "FROST", "CHEER", "COCOA", "CANDY", "FEAST", "PEACE", "SNOWY", "ICING", "SCARF" };
        static readonly string[] NewYearFive = { "PARTY", "TOAST", "CHEER", "CLOCK", "DANCE", "HAPPY", "START" };
        static readonly string[] ChristmasHive = { "CHIMNEY", "HOLIDAY", "ANGELIC", "TWINKLE", "CHEERFUL" };
        static readonly string[] NewYearHive = { "MIDNIGHT", "COUNTDOWN", "CONFETTI" };

        static readonly string[][] ChristmasPictures = {
            new[] { "..#..", ".###.", "#####", "..#..", ".###." },   // tree
            new[] { "..#..", "#####", ".###.", ".#.#.", "#...#" },   // star
            new[] { "..#..", ".###.", ".###.", "#####", "..#.." },   // bell
            new[] { ".#.#.", "..#..", "#####", "#.#.#", "#####" },   // present with a bow
            new[] { "#.#.#", ".###.", "#####", ".###.", "#.#.#" },   // snowflake
            new[] { ".###.", "#...#", "#....", "#....", "#...." },   // candy cane
            new[] { "..#..", ".###.", "#####", "#####", ".###." },   // ornament
        };
        static readonly string[][] NewYearPictures = {
            new[] { "#.#.#", ".###.", "##.##", ".###.", "#.#.#" },   // firework burst
            new[] { "#...#", "#...#", ".###.", "..#..", ".###." },   // glass for a toast
        };

        /// <summary>The holiday on this date, or null for an ordinary day.</summary>
        public static Holiday For(DateTime d)
        {
            d = d.Date;
            // Christmas week: Monday to Sunday of the week that has December 24 in it.
            var eve = new DateTime(d.Year, 12, 24);
            var monday = eve.AddDays(-(((int)eve.DayOfWeek + 6) % 7));
            if (d >= monday && d <= monday.AddDays(6))
            {
                int day = (d - monday).Days;
                if (d.Month == 12 && d.Day == 26)
                    return new Holiday { Key = "boxingday", Name = "BOXING DAY", Tagline = "Leftovers, hockey and a puzzle on the couch.", Colour = "1f6f8b", Day = day,
                        SearchTheme = "BOXING DAY", SearchWords = BoxingDayWords, Five = ChristmasFive, Pangrams = ChristmasHive, Pictures = ChristmasPictures };
                string name = d.Month == 12 && d.Day == 24 ? "CHRISTMAS EVE" : d.Month == 12 && d.Day == 25 ? "CHRISTMAS DAY" : "CHRISTMAS WEEK";
                string line = d.Month == 12 && d.Day == 25 ? "Merry Christmas! Today's puzzles are a gift from us."
                    : d.Month == 12 && d.Day == 24 ? "The sleigh's loaded. Fill your tank before midnight."
                    : "Festive puzzles every day this week.";
                return new Holiday { Key = "christmas", Name = name, Tagline = line, Colour = "b3202a", Day = day,
                    SearchTheme = "CHRISTMAS", SearchWords = ChristmasWords, Five = ChristmasFive, Pangrams = ChristmasHive, Pictures = ChristmasPictures };
            }
            if (d.Month == 1 && d.Day == 1)
                return new Holiday { Key = "newyear", Name = "NEW YEAR'S DAY", Tagline = "Happy New Year! Start " + d.Year + " with a full tank.", Colour = "c9a227", Day = 0,
                    SearchTheme = "NEW YEAR", SearchWords = NewYearWords, Five = NewYearFive, Pangrams = NewYearHive, Pictures = NewYearPictures };
            return null;
        }
    }
}
