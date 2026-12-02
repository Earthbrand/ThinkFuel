// Think Fuel: holiday-themed daily challenges. On a holiday the daily set is the three word games plus a
// holiday picture (Pixel Pop) and one logic puzzle, all built from the holiday's own words and pictures.
// Everyone gets the same puzzles on the same day, like any other daily.
//
// Calendar so far:
//   Christmas week: Monday to Sunday of the week with December 24 (Dec 21-27 in 2026), with Christmas Eve,
//                   Christmas Day and Boxing Day named on their days.
//   New Year's Day: January 1.
//   Martin Luther King Jr. Day (US): 3rd Monday of January. Hope, courage and service.
//   Family Day weekend: 3rd Monday of February (Family Day, Louis Riel Day, Islander Day, Heritage Day,
//                   Presidents' Day). Family and winter fun.
//   Easter: Good Friday to Easter Monday. Spring, eggs and chocolate.
//   Victoria Day: the Monday before May 25. May two-four: cottage, campfires and fireworks.
//   Memorial Day (US): last Monday of May. Remembrance, kept respectful.
// Themes agreed with Mike Dec 2 2026. More holidays (Canadian federal and provincial, US) get added here
// once their themes are agreed.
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

        static readonly string[] MlkWords = {
            "DREAM", "HOPE", "JUSTICE", "FREEDOM", "EQUALITY", "MARCH", "PEACE", "UNITY", "KINDNESS", "SERVICE",
            "COURAGE", "VOICE", "CHANGE", "LEADER", "SPEECH", "VOTE", "RIGHTS", "LIBERTY", "FAITH", "LOVE" };
        static readonly string[] FamilyWords = {
            "FAMILY", "COUSIN", "PARENT", "GRANDMA", "GRANDPA", "SISTER", "BROTHER", "SKATING", "SLEDDING", "HOCKEY",
            "CHILI", "MOVIE", "COCOA", "SNOWFORT", "TOBOGGAN", "PANCAKES", "BOARDGAME", "PUZZLE", "BLANKET", "LAUGH" };
        static readonly string[] EasterWords = {
            "BUNNY", "EGGS", "BASKET", "CHOCOLATE", "SPRING", "TULIP", "LILY", "CHICK", "LAMB", "HUNT",
            "BONNET", "JELLYBEAN", "DAFFODIL", "PASTEL", "BLOSSOM", "MEADOW", "CARROT", "HOP", "FEAST", "SUNRISE" };
        static readonly string[] VictoriaWords = {
            "FIREWORKS", "COTTAGE", "DOCK", "CANOE", "CAMPFIRE", "GARDEN", "LAKE", "BARBECUE", "PATIO", "FISHING",
            "SUNSHINE", "HAMMOCK", "MARSHMALLOW", "PLANTING", "TULIPS", "SPARKLER", "QUEEN", "PICNIC", "BLACKFLY", "PADDLE" };
        static readonly string[] MemorialWords = {
            "HONOR", "REMEMBER", "FLAG", "SERVICE", "VETERAN", "PARADE", "POPPY", "FREEDOM", "SALUTE", "HERO",
            "BRAVE", "DUTY", "MEMORIAL", "TRIBUTE", "COURAGE", "LIBERTY", "PEACE", "UNITY", "ANTHEM", "GRATITUDE" };

        static readonly string[] MlkFive = { "DREAM", "PEACE", "UNITY", "VOICE", "FAITH" };
        static readonly string[] FamilyFive = { "COCOA", "CHILI", "SKATE", "MOVIE", "GAMES", "LAUGH" };
        static readonly string[] EasterFive = { "BUNNY", "CHICK", "TULIP", "BLOOM", "GRASS", "SWEET" };
        static readonly string[] VictoriaFive = { "CANOE", "LAKES", "PATIO", "GRILL", "QUEEN", "BEACH" };
        static readonly string[] MemorialFive = { "HONOR", "BRAVE", "PEACE", "FLAGS", "UNITY" };
        static readonly string[] MlkHive = { "COURAGE", "HOPEFUL", "MARCHED" };
        static readonly string[] FamilyHive = { "BLANKET", "HOLIDAY", "THAWING" };
        static readonly string[] EasterHive = { "HATCHING", "JELLYBEAN", "BLOOMING" };
        static readonly string[] VictoriaHive = { "PADDLING", "FIREWORK", "CAMPING", "DOCKING" };
        static readonly string[] MemorialHive = { "MEMORIAL", "COURAGE", "DEVOTION", "LIBERTY" };

        static readonly string[][] HeartPictures = {
            new[] { ".#.#.", "#####", "#####", ".###.", "..#.." },   // heart
            new[] { "..#..", ".###.", "#####", ".#.#.", ".###." },   // house
        };
        static readonly string[][] DovePictures = {
            new[] { "..##.", ".####", "####.", ".##..", "#...." },   // dove
            new[] { ".#.#.", "#####", "#####", ".###.", "..#.." },   // heart
        };
        static readonly string[][] EasterPictures = {
            new[] { ".###.", "#####", "#...#", "#####", ".###." },   // painted egg
            new[] { "#...#", "#...#", ".###.", "#.#.#", ".###." },   // bunny
            new[] { "#.#.#", ".###.", "..#..", "..#..", ".##.." },   // tulip
        };
        static readonly string[][] VictoriaPictures = {
            new[] { "#.#.#", ".###.", "##.##", ".###.", "#.#.#" },   // firework burst
            new[] { "..#..", "..##.", "..#..", "#####", ".###." },   // canoe with a paddle
            new[] { "..#..", ".#.#.", "..#..", ".###.", "#####" },   // campfire
        };
        static readonly string[][] MemorialPictures = {
            new[] { "#####", "#.###", "#####", "#####", "#...." },   // flag
            new[] { "..#..", "#####", ".###.", ".#.#.", "#...#" },   // star
        };

        static DateTime NthMonday(int year, int month, int n)
        {
            var d = new DateTime(year, month, 1);
            while (d.DayOfWeek != DayOfWeek.Monday) d = d.AddDays(1);
            return d.AddDays(7 * (n - 1));
        }

        /// <summary>Easter Sunday (Western), by the anonymous Gregorian algorithm.</summary>
        public static DateTime EasterSunday(int y)
        {
            int a = y % 19, b = y / 100, c = y % 100, d = b / 4, e = b % 4, f = (b + 8) / 25, g = (b - f + 1) / 3;
            int h = (19 * a + b - d - g + 15) % 30, i = c / 4, k = c % 4, l = (32 + 2 * e + 2 * i - h - k) % 7;
            int m = (a + 11 * h + 22 * l) / 451, month = (h + l - 7 * m + 114) / 31, day = (h + l - 7 * m + 114) % 31 + 1;
            return new DateTime(y, month, day);
        }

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
            if (d == NthMonday(d.Year, 1, 3))
                return new Holiday { Key = "mlk", Name = "MARTIN LUTHER KING JR. DAY", Tagline = "Dream big. Today's puzzles celebrate hope, courage and service.", Colour = "6b4fa0", Day = 0,
                    SearchTheme = "DREAM", SearchWords = MlkWords, Five = MlkFive, Pangrams = MlkHive, Pictures = DovePictures };
            if (d == NthMonday(d.Year, 2, 3))
                return new Holiday { Key = "family", Name = "FAMILY DAY", Tagline = "Family Day, Louis Riel Day, Islander Day, Heritage Day and Presidents' Day: puzzles for the long weekend.", Colour = "c25a1c", Day = 0,
                    SearchTheme = "FAMILY DAY", SearchWords = FamilyWords, Five = FamilyFive, Pangrams = FamilyHive, Pictures = HeartPictures };
            var easter = EasterSunday(d.Year);
            if (d >= easter.AddDays(-2) && d <= easter.AddDays(1))
            {
                int day = (d - easter.AddDays(-2)).Days;
                string name = new[] { "GOOD FRIDAY", "EASTER WEEKEND", "EASTER SUNDAY", "EASTER MONDAY" }[day];
                return new Holiday { Key = "easter", Name = name, Tagline = "Spring is here. Hunt down today's puzzles.", Colour = "3f8f5a", Day = day,
                    SearchTheme = "EASTER", SearchWords = EasterWords, Five = EasterFive, Pangrams = EasterHive, Pictures = EasterPictures };
            }
            var may25 = new DateTime(d.Year, 5, 25);
            var victoria = may25.AddDays(-(((int)may25.DayOfWeek + 6) % 7 == 0 ? 7 : ((int)may25.DayOfWeek + 6) % 7));
            if (d == victoria)
                return new Holiday { Key = "victoria", Name = "VICTORIA DAY", Tagline = "May two-four: open the cottage, light the fire, fill your tank.", Colour = "1f6f8b", Day = 0,
                    SearchTheme = "MAY LONG WEEKEND", SearchWords = VictoriaWords, Five = VictoriaFive, Pangrams = VictoriaHive, Pictures = VictoriaPictures };
            var lastMay = new DateTime(d.Year, 5, 31);
            while (lastMay.DayOfWeek != DayOfWeek.Monday) lastMay = lastMay.AddDays(-1);
            if (d == lastMay)
                return new Holiday { Key = "memorial", Name = "MEMORIAL DAY", Tagline = "Remembering those who served.", Colour = "2b3f7a", Day = 0,
                    SearchTheme = "MEMORIAL DAY", SearchWords = MemorialWords, Five = MemorialFive, Pangrams = MemorialHive, Pictures = MemorialPictures };
            return null;
        }
    }
}
