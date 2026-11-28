// Think Fuel: puzzle and game logic, ported from the web prototype.
// Pure C# with no Unity dependencies, so it can be tested on its own.
// The UI reads each puzzle's public state, calls Tap(i) on touch, and checks IsSolved().
using System;
using System.Collections.Generic;
using System.Linq;

namespace ThinkFuel.Core
{
    /// <summary>Seeded random numbers. Same algorithm as the prototype (mulberry32),
    /// so a given seed produces the same daily puzzles on every device.</summary>
    public class Rng
    {
        uint a;
        public Rng(long seed) { a = unchecked((uint)seed); }
        public double Next()
        {
            unchecked
            {
                a += 0x6D2B79F5;
                uint t = (a ^ (a >> 15)) * (1 | a);
                t = (t + ((t ^ (t >> 7)) * (61 | t))) ^ t;
                return (t ^ (t >> 14)) / 4294967296.0;
            }
        }
        public int Range(int n) { return (int)(Next() * n); }
        public T Pick<T>(IList<T> list) { return list[Range(list.Count)]; }
        public List<T> Shuffle<T>(List<T> list)
        {
            for (int i = list.Count - 1; i > 0; i--) { int j = Range(i + 1); T tmp = list[i]; list[i] = list[j]; list[j] = tmp; }
            return list;
        }
    }

    public interface IPuzzle
    {
        string Name { get; }
        string Rules { get; }
        int Size { get; }          // grid width (grids are square)
        void Tap(int i);           // player touched cell i
        bool IsSolved();
        void Hint();               // rewarded-ad hint
        void Reset();
    }

    static class Grid
    {
        public static List<int> Neighbours(int i, int n)
        {
            var a = new List<int>(); int r = i / n, c = i % n;
            if (r > 0) a.Add(i - n); if (r < n - 1) a.Add(i + n); if (c > 0) a.Add(i - 1); if (c < n - 1) a.Add(i + 1);
            return a;
        }
        public static List<int> Range(int n) { return Enumerable.Range(0, n).ToList(); }
    }

    /// <summary>Zip Line: draw one path through every cell, passing numbers 1..6 in order.</summary>
    public class ZipLine : IPuzzle
    {
        public string Name { get { return "Zip Line"; } }
        public string Rules { get { return "Draw one line through every square, passing the numbers in order. Tap 1, then neighbouring squares. Tap a square on your line to back up."; } }
        public int Size { get { return 5; } }
        public int[] Solution;
        public Dictionary<int, int> Numbers = new Dictionary<int, int>(); // cell -> number
        public List<int> Path = new List<int>();

        public ZipLine(Rng r)
        {
            const int n = 5, N = 25;
            while (Solution == null)
            {
                var starts = Grid.Range(N).Where(i => (i / n + i % n) % 2 == 0).ToList(); // a full path must start on the majority colour
                int s = r.Pick(starts); var p = new List<int> { s }; var vis = new HashSet<int> { s }; int steps = 0;
                Func<int, int> free = j => Grid.Neighbours(j, n).Count(x => !vis.Contains(x));
                Func<bool> dfs = null;
                dfs = () =>
                {
                    if (p.Count == N) return true; if (++steps > 20000) return false;
                    var cand = r.Shuffle(Grid.Neighbours(p[p.Count - 1], n).Where(j => !vis.Contains(j)).ToList()).OrderBy(free).ToList();
                    foreach (var j in cand) { p.Add(j); vis.Add(j); if (dfs()) return true; p.RemoveAt(p.Count - 1); vis.Remove(j); }
                    return false;
                };
                if (dfs()) Solution = p.ToArray();
            }
            var mid = r.Shuffle(Enumerable.Range(1, 23).ToList()).Take(4).OrderBy(x => x).ToList();
            var idx = new List<int> { 0 }; idx.AddRange(mid); idx.Add(24);
            for (int k = 0; k < idx.Count; k++) Numbers[Solution[idx[k]]] = k + 1;
        }
        public void Tap(int i)
        {
            int k = Path.IndexOf(i);
            if (k >= 0) { if (k == 0 && Path.Count == 1) Path.Clear(); else Path.RemoveRange(k + 1, Path.Count - k - 1); return; }
            if (Path.Count == 0) { int v; if (Numbers.TryGetValue(i, out v) && v == 1) Path.Add(i); return; }
            int l = Path[Path.Count - 1];
            if (Math.Abs(l / 5 - i / 5) + Math.Abs(l % 5 - i % 5) == 1) Path.Add(i);
        }
        public bool IsSolved()
        {
            if (Path.Count != 25) return false; int e = 1;
            foreach (var i in Path) { int v; if (Numbers.TryGetValue(i, out v)) { if (v != e) return false; e++; } }
            return e == 7;
        }
        public void Hint()
        {
            int m = 0; while (m < Path.Count && Path[m] == Solution[m]) m++;
            Path = Solution.Take(Math.Min(25, m + 4)).ToList();
        }
        public void Reset() { Path.Clear(); }
    }

    /// <summary>Spark Drop: one spark per row, column and colour zone; sparks never touch.</summary>
    public class SparkDrop : IPuzzle
    {
        public string Name { get { return "Spark Drop"; } }
        public string Rules { get { return "Place one spark in every row, column and colour zone. Sparks can't touch, not even at the corners. Tap once for X, twice for a spark."; } }
        public int Size { get { return 6; } }
        public int[] Region = new int[36];  // zone index per cell
        public int[] Cells = new int[36];   // 0 empty, 1 X, 2 spark
        public int[] Solution;              // cell index of each row's spark

        public SparkDrop(Rng r)
        {
            List<int> p;
            do { p = r.Shuffle(Grid.Range(6)); } while (Enumerable.Range(1, 5).Any(i => Math.Abs(p[i] - p[i - 1]) <= 1));
            for (int i = 0; i < 36; i++) Region[i] = -1;
            for (int row = 0; row < 6; row++) Region[row * 6 + p[row]] = row;
            while (Region.Contains(-1))
            {
                var o = new List<int[]>();
                for (int i = 0; i < 36; i++) if (Region[i] >= 0) foreach (var j in Grid.Neighbours(i, 6)) if (Region[j] < 0) o.Add(new[] { i, j });
                var pick = r.Pick(o); Region[pick[1]] = Region[pick[0]];
            }
            Solution = Enumerable.Range(0, 6).Select(row => row * 6 + p[row]).ToArray();
        }
        public void Tap(int i) { Cells[i] = (Cells[i] + 1) % 3; }
        public bool IsSolved()
        {
            var sp = Enumerable.Range(0, 36).Where(i => Cells[i] == 2).ToList();
            if (sp.Count != 6) return false;
            if (sp.Select(i => i / 6).Distinct().Count() < 6 || sp.Select(i => i % 6).Distinct().Count() < 6 || sp.Select(i => Region[i]).Distinct().Count() < 6) return false;
            foreach (var a in sp) foreach (var b in sp) if (a != b && Math.Abs(a / 6 - b / 6) <= 1 && Math.Abs(a % 6 - b % 6) <= 1) return false;
            return true;
        }
        public void Hint()
        {
            for (int i = 0; i < 36; i++) if (Cells[i] == 2 && !Solution.Contains(i)) { Cells[i] = 0; return; }
            foreach (var i in Solution) if (Cells[i] != 2) { Cells[i] = 2; return; }
        }
        public void Reset() { Array.Clear(Cells, 0, 36); }
    }

    /// <summary>Flip Grid: 3 of each colour per row and column, never 3 in a line.</summary>
    public class FlipGrid : IPuzzle
    {
        public string Name { get { return "Flip Grid"; } }
        public string Rules { get { return "Fill every square. Each row and column needs 3 orange and 3 blue, and never 3 of one colour in a line. Grey squares are fixed."; } }
        public int Size { get { return 6; } }
        public int[] Cells = new int[36];   // -1 empty, 0 orange, 1 blue
        public bool[] Fixed = new bool[36];
        public int[] Solution = new int[36];

        public FlipGrid(Rng r)
        {
            var g = Enumerable.Repeat(-1, 36).ToArray();
            Func<int, int, bool> ok = (i, v) =>
            {
                int row = i / 6, c = i % 6;
                if (c >= 2 && g[i - 1] == v && g[i - 2] == v) return false;
                if (row >= 2 && g[i - 6] == v && g[i - 12] == v) return false;
                int a = 0, b = 0; for (int k = 0; k < 6; k++) { if (g[row * 6 + k] == v) a++; if (g[k * 6 + c] == v) b++; }
                return a < 3 && b < 3;
            };
            Func<int, bool> bt = null;
            bt = i =>
            {
                if (i == 36) return true;
                foreach (var v in r.Shuffle(new List<int> { 0, 1 })) if (ok(i, v)) { g[i] = v; if (bt(i + 1)) return true; g[i] = -1; }
                return false;
            };
            bt(0);
            Solution = g;
            var giv = new HashSet<int>(r.Shuffle(Grid.Range(36)).Take(14));
            for (int i = 0; i < 36; i++) { Fixed[i] = giv.Contains(i); Cells[i] = Fixed[i] ? g[i] : -1; }
        }
        public void Tap(int i) { if (!Fixed[i]) Cells[i] = Cells[i] == 1 ? -1 : Cells[i] + 1; }
        public bool IsSolved()
        {
            var g = Cells; if (g.Contains(-1)) return false;
            for (int a = 0; a < 6; a++)
            {
                int x = 0, y = 0;
                for (int b = 0; b < 6; b++)
                {
                    if (g[a * 6 + b] == 0) x++; if (g[b * 6 + a] == 0) y++;
                    if (b >= 2 && ((g[a * 6 + b] == g[a * 6 + b - 1] && g[a * 6 + b] == g[a * 6 + b - 2]) || (g[b * 6 + a] == g[(b - 1) * 6 + a] && g[b * 6 + a] == g[(b - 2) * 6 + a]))) return false;
                }
                if (x != 3 || y != 3) return false;
            }
            return true;
        }
        public void Hint() { for (int i = 0; i < 36; i++) if (!Fixed[i] && Cells[i] != Solution[i]) { Cells[i] = Solution[i]; Fixed[i] = true; return; } }
        public void Reset() { for (int i = 0; i < 36; i++) if (!Fixed[i]) Cells[i] = -1; }
    }

    /// <summary>Pixel Pop: a 5x5 picture puzzle (nonogram).</summary>
    public class PixelPop : IPuzzle
    {
        public string Name { get { return "Pixel Pop"; } }
        public string Rules { get { return "Shade squares so each row and column matches its clues: the numbers are runs of shaded squares, in order. Tap to shade, again to mark X."; } }
        public int Size { get { return 5; } }
        public int[] Solution;               // 1 shaded
        public int[] Cells = new int[25];    // 0 empty, 1 shaded, 2 X
        public List<int>[] RowClues = new List<int>[5], ColClues = new List<int>[5];

        public static List<int> Runs(IEnumerable<int> line)
        {
            var o = new List<int>(); int c = 0;
            foreach (var v in line) { if (v == 1) c++; else if (c > 0) { o.Add(c); c = 0; } }
            if (c > 0) o.Add(c); if (o.Count == 0) o.Add(0); return o;
        }
        public PixelPop(Rng r)
        {
            do { Solution = Enumerable.Range(0, 25).Select(_ => r.Next() < .58 ? 1 : 0).ToArray(); } while (Solution.Sum() < 11);
            for (int k = 0; k < 5; k++)
            {
                int kk = k;
                RowClues[k] = Runs(Enumerable.Range(0, 5).Select(c => Solution[kk * 5 + c]));
                ColClues[k] = Runs(Enumerable.Range(0, 5).Select(w => Solution[w * 5 + kk]));
            }
        }
        public void Tap(int i) { Cells[i] = (Cells[i] + 1) % 3; }
        public bool IsSolved()
        {
            Func<int, int> f = i => Cells[i] == 1 ? 1 : 0;
            for (int k = 0; k < 5; k++)
            {
                int kk = k;
                if (!Runs(Enumerable.Range(0, 5).Select(c => f(kk * 5 + c))).SequenceEqual(RowClues[k])) return false;
                if (!Runs(Enumerable.Range(0, 5).Select(w => f(w * 5 + kk))).SequenceEqual(ColClues[k])) return false;
            }
            return true;
        }
        public void Hint() { for (int i = 0; i < 25; i++) if ((Cells[i] == 1) != (Solution[i] == 1)) { Cells[i] = Solution[i] == 1 ? 1 : 2; return; } }
        public void Reset() { Array.Clear(Cells, 0, 25); }
    }

    /// <summary>Number Crunch: 4x4 maths grid with cages (KenKen style).</summary>
    public class NumberCrunch : IPuzzle
    {
        public class Cage { public int[] CellsIn; public string Op; public int Target; }
        public string Name { get { return "Number Crunch"; } }
        public string Rules { get { return "Fill 1 to 4 once in every row and column. Each outlined cage must make its target number with the sign shown. Tap a square to cycle the number."; } }
        public int Size { get { return 4; } }
        public int[] Solution = new int[16];
        public int[] CageOf = new int[16];
        public List<Cage> Cages = new List<Cage>();
        public int[] Cells = new int[16];    // 0 empty, 1..4

        public NumberCrunch(Rng r)
        {
            var b = r.Shuffle(new List<int> { 1, 2, 3, 4 }); var sh = r.Shuffle(Grid.Range(4)); var cp = r.Shuffle(Grid.Range(4));
            for (int i = 0; i < 16; i++) { Solution[i] = b[(cp[i % 4] + sh[i / 4]) % 4]; CageOf[i] = -1; }
            for (int i = 0; i < 16; i++)
            {
                if (CageOf[i] >= 0) continue; int id = Cages.Count; var cand = new List<int>();
                if (i % 4 < 3 && CageOf[i + 1] < 0) cand.Add(i + 1); if (i + 4 < 16) cand.Add(i + 4);
                if (cand.Count > 0 && r.Next() < .8)
                {
                    int j = r.Pick(cand), x = Solution[i], y = Solution[j]; string op = r.Pick(new[] { "+", "×", "−" });
                    CageOf[i] = CageOf[j] = id;
                    Cages.Add(new Cage { CellsIn = new[] { i, j }, Op = op, Target = op == "+" ? x + y : op == "−" ? Math.Abs(x - y) : x * y });
                }
                else { CageOf[i] = id; Cages.Add(new Cage { CellsIn = new[] { i }, Op = "", Target = Solution[i] }); }
            }
        }
        public void Tap(int i) { Cells[i] = (Cells[i] + 1) % 5; }
        public bool IsSolved()
        {
            if (Cells.Contains(0)) return false;
            for (int k = 0; k < 4; k++)
            {
                int kk = k;
                if (Enumerable.Range(0, 4).Select(c => Cells[kk * 4 + c]).Distinct().Count() < 4) return false;
                if (Enumerable.Range(0, 4).Select(w => Cells[w * 4 + kk]).Distinct().Count() < 4) return false;
            }
            return Cages.All(c =>
            {
                int a = Cells[c.CellsIn[0]];
                if (c.Op == "") return a == c.Target;
                int b2 = Cells[c.CellsIn[1]];
                return c.Op == "+" ? a + b2 == c.Target : c.Op == "−" ? Math.Abs(a - b2) == c.Target : a * b2 == c.Target;
            });
        }
        public void Hint() { for (int i = 0; i < 16; i++) if (Cells[i] != Solution[i]) { Cells[i] = Solution[i]; return; } }
        public void Reset() { Array.Clear(Cells, 0, 16); }
    }

    /// <summary>The 5 daily puzzles. Same seed for everyone on a given date.</summary>
    public static class Daily
    {
        public static readonly string[] Order = { "zip", "spark", "flip", "pixel", "crunch" };
        public static int DateSeed(DateTime d) { return d.Year * 10000 + d.Month * 100 + d.Day; }
        public static IPuzzle Create(string key, long seed)
        {
            var r = new Rng(seed);
            switch (key)
            {
                case "zip": return new ZipLine(r);
                case "spark": return new SparkDrop(r);
                case "flip": return new FlipGrid(r);
                case "pixel": return new PixelPop(r);
                default: return new NumberCrunch(r);
            }
        }
        /// <summary>Daily puzzle k (0..4) for a date. Matches the web prototype's seeding.</summary>
        public static IPuzzle ForDate(DateTime d, int k) { return Create(Order[k], (long)DateSeed(d) * 10 + k); }
        /// <summary>Points for a solve: faster is better, minimum 50.</summary>
        public static int Score(int seconds) { return Math.Max(50, 200 - seconds); }
    }
}
