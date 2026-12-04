// Think Fuel: puzzle packs. Every puzzle and word game has numbered packs of 9 puzzles:
// 3 easy, 3 medium, 3 hard. Each puzzle comes from a fixed seed, so pack 4 of Bridges is the same
// for every player on every phone. The server (packs.lua) keeps the same points table.
using System;
using System.Collections.Generic;
using System.Linq;

namespace ThinkFuel.Core
{
    public static class Packs
    {
        public const int PerPack = 9;
        public static int Count = 10;   // packs per game; raised as players finish them
        public static readonly string[] Games = { "zip", "spark", "flip", "pixel", "crunch", "nine", "bridges", "circuits", "search", "five", "cross", "scramble", "groups" };
        public static readonly int[] Points = { 10, 25, 50 };   // easy, medium, hard
        public const int StarBonus = 10, PackBonus = 100;

        // Seconds to beat for a star: [easy, medium, hard]. Keep in step with packs.lua on the server.
        static readonly Dictionary<string, int[]> Par = new Dictionary<string, int[]> {
            { "zip", new[] { 45, 75, 120 } }, { "spark", new[] { 60, 90, 150 } }, { "flip", new[] { 60, 90, 150 } },
            { "pixel", new[] { 60, 150, 300 } }, { "crunch", new[] { 60, 150, 300 } }, { "nine", new[] { 300, 480, 720 } },
            { "bridges", new[] { 180, 360, 600 } }, { "circuits", new[] { 45, 90, 150 } }, { "search", new[] { 90, 150, 240 } },
            { "five", new[] { 5, 4, 3 } } /* Five Letters: guesses, not seconds */, { "cross", new[] { 150, 270, 420 } },
            { "scramble", new[] { 60, 120, 180 } }, { "groups", new[] { 90, 150, 240 } } };

        public static int LevelOf(int index) { return Math.Max(0, Math.Min(2, index / 3)); }
        public static int ParFor(string game, int index) { int[] p; return Par.TryGetValue(game, out p) ? p[LevelOf(index)] : 120; }
        public static bool Star(string game, int index, int seconds) { return seconds <= ParFor(game, index); }
        public static int PointsFor(string game, int index, int seconds) { return Points[LevelOf(index)] + (Star(game, index, seconds) ? StarBonus : 0); }

        /// <summary>A stable number for a game's name (string.GetHashCode changes between runs).</summary>
        static long NameSeed(string game) { long h = 17; foreach (var ch in game) h = (h * 31 + ch) % 1000003; return h; }

        /// <summary>Puzzle `index` (0..8) of pack `pack` (0-based) for a game.</summary>
        public static IPuzzle Create(string game, int pack, int index)
        {
            var r = new Rng(NameSeed(game) * 100003 + pack * 101 + index * 7 + 11);
            int lv = LevelOf(index);
            switch (game)
            {
                case "zip": return new ZipLine(r, lv);
                case "spark": return new SparkDrop(r, lv);
                case "flip": return new FlipGrid(r, lv);
                case "pixel": return new PixelPop(r, lv);
                case "crunch": return new NumberCrunch(r, lv);
                case "nine": return new NineLock(r, lv);
                case "bridges": return new Bridges(r, lv);
                case "circuits": return new Circuits(r, lv);
                case "search": return new WordSearch(r, lv);
                case "five": return new FiveLetters(r, lv);
                case "cross": return new Crossword(r, lv);
                case "scramble": return new Scramble(r, lv);
                case "groups": return new FourGroups(r, lv);
                default: throw new ArgumentException("no pack game " + game);
            }
        }

        public static string Key(string game, int pack, int index) { return game + ":" + pack + ":" + index; }
    }

    /// <summary>One solved pack puzzle, as kept in PlayerProgress.PackSolved ("game:pack:index:seconds").</summary>
    public struct PackSolve
    {
        public string Game; public int Pack, Index, Seconds;
        public bool Star { get { return Packs.Star(Game, Index, Seconds); } }
        public static bool TryParse(string s, out PackSolve p)
        {
            p = new PackSolve(); var a = (s ?? "").Split(':');
            if (a.Length != 4) return false;
            p.Game = a[0];
            return int.TryParse(a[1], out p.Pack) && int.TryParse(a[2], out p.Index) && int.TryParse(a[3], out p.Seconds);
        }
        public override string ToString() { return Game + ":" + Pack + ":" + Index + ":" + Seconds; }
    }
}
