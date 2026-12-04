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
        int[] Hint();              // rewarded-ad hint; returns the squares it changed
        void Reset();
        int StateOf(int i);        // what square i shows now (used to keep a hint highlighted only while it's untouched)
        List<int> Wrong();         // squares the player filled that don't match the answer ("Check")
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

    /// <summary>Difficulty levels used by puzzle packs: 0 easy, 1 medium, 2 hard.</summary>
    public static class Lv
    {
        public static readonly string[] Names = { "Easy", "Medium", "Hard" };
        public static int C(int level) { return Math.Max(0, Math.Min(2, level)); }
    }

    /// <summary>Zip Line: draw one path through every cell, passing the numbers in order.
    /// Level 0/1/2 = 5 x 5, 6 x 6, 7 x 7 (the daily uses 7 x 7).</summary>
    public class ZipLine : IPuzzle
    {
        public readonly int N, Clues;
        public string Name { get { return "Zip Line"; } }
        public string Rules { get { return "Draw one line through every square, passing the numbers in order. Start on 1 and drag your finger (or tap square by square). Drag back to undo."; } }
        public int Size { get { return N; } }
        public int[] Solution;
        public Dictionary<int, int> Numbers = new Dictionary<int, int>(); // cell -> number
        public List<int> Path = new List<int>();

        public ZipLine(Rng r, int level = 2)
        {
            N = 5 + Lv.C(level); Clues = N + 1;
            int n = N, cells = N * N;
            while (Solution == null)
            {
                var starts = Grid.Range(cells).Where(i => (i / n + i % n) % 2 == 0).ToList(); // a full path must start on the majority colour
                int s = r.Pick(starts); var p = new List<int> { s }; var vis = new HashSet<int> { s }; int steps = 0;
                Func<int, int> free = j => Grid.Neighbours(j, n).Count(x => !vis.Contains(x));
                Func<bool> dfs = null;
                dfs = () =>
                {
                    if (p.Count == cells) return true; if (++steps > 40000) return false;
                    var cand = r.Shuffle(Grid.Neighbours(p[p.Count - 1], n).Where(j => !vis.Contains(j)).ToList()).OrderBy(free).ToList();
                    foreach (var j in cand) { p.Add(j); vis.Add(j); if (dfs()) return true; p.RemoveAt(p.Count - 1); vis.Remove(j); }
                    return false;
                };
                if (dfs()) Solution = p.ToArray();
            }
            var mid = r.Shuffle(Enumerable.Range(1, cells - 2).ToList()).Take(Clues - 2).OrderBy(x => x).ToList();
            var idx = new List<int> { 0 }; idx.AddRange(mid); idx.Add(cells - 1);
            for (int k = 0; k < idx.Count; k++) Numbers[Solution[idx[k]]] = k + 1;
        }

        bool Adjacent(int a, int b) { return Math.Abs(a / N - b / N) + Math.Abs(a % N - b % N) == 1; }
        int Head { get { return Path.Count > 0 ? Path[Path.Count - 1] : -1; } }

        /// <summary>A tap: start on 1, extend to a neighbour, or tap a square on the line to back up to it.</summary>
        public void Tap(int i)
        {
            int k = Path.IndexOf(i);
            if (k >= 0) { if (k == 0 && Path.Count == 1) Path.Clear(); else Path.RemoveRange(k + 1, Path.Count - k - 1); return; }
            if (Path.Count == 0) { int v; if (Numbers.TryGetValue(i, out v) && v == 1) Path.Add(i); return; }
            if (Adjacent(Head, i)) Path.Add(i);
        }

        /// <summary>Finger down at the start of a drag: like a tap, but never clears the line.</summary>
        public bool Press(int i)
        {
            int k = Path.IndexOf(i);
            if (k >= 0) { if (k < Path.Count - 1) { Path.RemoveRange(k + 1, Path.Count - k - 1); return true; } return false; }
            int before = Path.Count; Tap(i); return Path.Count != before;
        }

        /// <summary>The finger moved onto square i: extend the line, back up along it, or step towards i
        /// when a fast swipe skipped squares. Returns true if the line changed.</summary>
        public bool DragTo(int i)
        {
            if (Path.Count == 0) return Press(i);
            if (i == Head) return false;
            int k = Path.IndexOf(i);
            if (k >= 0) { Path.RemoveRange(k + 1, Path.Count - k - 1); return true; }
            bool changed = false;
            for (int guard = 0; guard < 2 * N && Head != i; guard++)
            {
                int h = Head, dr = i / N - h / N, dc = i % N - h % N;
                int rowStep = dr != 0 ? h + Math.Sign(dr) * N : -1, colStep = dc != 0 ? h + Math.Sign(dc) : -1;
                int first = Math.Abs(dr) >= Math.Abs(dc) ? rowStep : colStep, second = first == rowStep ? colStep : rowStep;
                int next = first >= 0 && !Path.Contains(first) ? first : second >= 0 && !Path.Contains(second) ? second : -1;
                if (next < 0) break;
                Path.Add(next); changed = true;
            }
            return changed;
        }

        public bool IsSolved()
        {
            if (Path.Count != N * N) return false; int e = 1;
            foreach (var i in Path) { int v; if (Numbers.TryGetValue(i, out v)) { if (v != e) return false; e++; } }
            return e == Clues + 1;
        }
        public int[] Hint()
        {
            int m = 0; while (m < Path.Count && Path[m] == Solution[m]) m++;
            int upTo = Math.Min(N * N, m + 6);
            Path = Solution.Take(upTo).ToList();
            return Solution.Skip(m).Take(upTo - m).ToArray();
        }
        public void Reset() { Path.Clear(); }
        public int StateOf(int i) { return Path.IndexOf(i); }
        /// <summary>The line from the first square where it leaves the answer's route.</summary>
        public List<int> Wrong()
        {
            int m = 0; while (m < Path.Count && Path[m] == Solution[m]) m++;
            return Path.Skip(m).ToList();
        }
    }

    /// <summary>Spark Drop: one spark per row, column and colour zone; sparks never touch.</summary>
    public class SparkDrop : IPuzzle
    {
        public string Name { get { return "Spark Drop"; } }
        public string Rules { get { return "Place one spark in every row, column and colour zone. Sparks can't touch, not even at the corners. Tap once for X, twice for a spark."; } }
        public int Size { get { return n; } }
        readonly int n, nn;
        public int[] Region;                // zone index per cell
        public int[] Cells;                 // 0 empty, 1 X, 2 spark
        public int[] Solution;              // cell index of each row's spark

        /// <summary>Level 0/1/2 = 5 x 5, 6 x 6, 7 x 7 (the daily uses 6 x 6).</summary>
        public SparkDrop(Rng r, int level = 1)
        {
            n = 5 + Lv.C(level); nn = n * n; Region = new int[nn]; Cells = new int[nn];
            List<int> p;
            do { p = r.Shuffle(Grid.Range(n)); } while (Enumerable.Range(1, n - 1).Any(i => Math.Abs(p[i] - p[i - 1]) <= 1));
            for (int i = 0; i < nn; i++) Region[i] = -1;
            for (int row = 0; row < n; row++) Region[row * n + p[row]] = row;
            while (Region.Contains(-1))
            {
                var o = new List<int[]>();
                for (int i = 0; i < nn; i++) if (Region[i] >= 0) foreach (var j in Grid.Neighbours(i, n)) if (Region[j] < 0) o.Add(new[] { i, j });
                var pick = r.Pick(o); Region[pick[1]] = Region[pick[0]];
            }
            Solution = Enumerable.Range(0, n).Select(row => row * n + p[row]).ToArray();
        }
        public void Tap(int i) { Cells[i] = (Cells[i] + 1) % 3; }
        public bool IsSolved()
        {
            var sp = Enumerable.Range(0, nn).Where(i => Cells[i] == 2).ToList();
            if (sp.Count != n) return false;
            if (sp.Select(i => i / n).Distinct().Count() < n || sp.Select(i => i % n).Distinct().Count() < n || sp.Select(i => Region[i]).Distinct().Count() < n) return false;
            foreach (var a in sp) foreach (var b in sp) if (a != b && Math.Abs(a / n - b / n) <= 1 && Math.Abs(a % n - b % n) <= 1) return false;
            return true;
        }
        public int[] Hint()
        {
            for (int i = 0; i < nn; i++) if (Cells[i] == 2 && !Solution.Contains(i)) { Cells[i] = 0; return new[] { i }; }
            foreach (var i in Solution) if (Cells[i] != 2) { Cells[i] = 2; return new[] { i }; }
            return new int[0];
        }
        public void Reset() { Array.Clear(Cells, 0, nn); }
        public int StateOf(int i) { return Cells[i]; }
        public List<int> Wrong() { return Enumerable.Range(0, nn).Where(i => (Cells[i] == 2 && !Solution.Contains(i)) || (Cells[i] == 1 && Solution.Contains(i))).ToList(); }
    }

    /// <summary>Flip Grid: 3 of each colour per row and column, never 3 in a line.</summary>
    public class FlipGrid : IPuzzle
    {
        public string Name { get { return "Flip Grid"; } }
        public string Rules { get { return "Tap a square to cycle orange, blue, empty. Every row and column has 3 orange and 3 blue. Never 3 of one colour side by side, across or down (diagonals don't count). Balls with a rivet are fixed."; } }
        public int Size { get { return 6; } }
        public int[] Cells = new int[36];   // -1 empty, 0 orange, 1 blue
        public bool[] Fixed = new bool[36];
        public int[] Solution = new int[36];

        /// <summary>Level 0/1/2: 6, 4 or 0 extra balls on top of the fewest that logic needs (the daily uses 1).</summary>
        public FlipGrid(Rng r, int level = 1)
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
            // Start from the full answer and take balls away one by one, keeping each removal only if the
            // puzzle can still be finished by plain logic (no guessing): see SolvesByLogic.
            var giv = new HashSet<int>(Grid.Range(36));
            foreach (var i in r.Shuffle(Grid.Range(36)))
            {
                giv.Remove(i);
                if (!SolvesByLogic(giv)) giv.Add(i);
            }
            // A few extra balls back in on easier levels, so it stays a 1 to 3 minute puzzle.
            foreach (var i in r.Shuffle(Grid.Range(36).Where(x => !giv.Contains(x)).ToList()).Take(new[] { 6, 4, 0 }[Lv.C(level)])) giv.Add(i);
            for (int i = 0; i < 36; i++) { Fixed[i] = giv.Contains(i); Cells[i] = Fixed[i] ? g[i] : -1; }
        }

        /// <summary>True if, from these given balls, the whole grid can be filled using only the two rules a
        /// player can see: two of a colour side by side (or with a gap between) force the other colour next to
        /// them, and a line that already has 3 of a colour gets the other colour everywhere else.</summary>
        bool SolvesByLogic(HashSet<int> givens)
        {
            var g = new int[36];
            for (int i = 0; i < 36; i++) g[i] = givens.Contains(i) ? Solution[i] : -1;
            bool changed = true;
            while (changed)
            {
                changed = false;
                for (int line = 0; line < 12; line++)
                {
                    var idx = new int[6];
                    for (int k = 0; k < 6; k++) idx[k] = line < 6 ? line * 6 + k : k * 6 + (line - 6);
                    for (int k = 0; k + 2 < 6; k++)
                    {
                        int a = idx[k], b = idx[k + 1], c = idx[k + 2];
                        if (g[a] >= 0 && g[a] == g[b] && g[c] < 0) { g[c] = 1 - g[a]; changed = true; }
                        if (g[b] >= 0 && g[b] == g[c] && g[a] < 0) { g[a] = 1 - g[b]; changed = true; }
                        if (g[a] >= 0 && g[a] == g[c] && g[b] < 0) { g[b] = 1 - g[a]; changed = true; }
                    }
                    for (int v = 0; v < 2; v++)
                        if (idx.Count(i => g[i] == v) == 3)
                            foreach (var i in idx) if (g[i] < 0) { g[i] = 1 - v; changed = true; }
                }
            }
            for (int i = 0; i < 36; i++) if (g[i] != Solution[i]) return false;
            return true;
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
        public int[] Hint() { for (int i = 0; i < 36; i++) if (!Fixed[i] && Cells[i] != Solution[i]) { Cells[i] = Solution[i]; Fixed[i] = true; return new[] { i }; } return new int[0]; }
        public void Reset() { for (int i = 0; i < 36; i++) if (!Fixed[i]) Cells[i] = -1; }
        public int StateOf(int i) { return Cells[i]; }
        public List<int> Wrong() { return Enumerable.Range(0, 36).Where(i => !Fixed[i] && Cells[i] >= 0 && Cells[i] != Solution[i]).ToList(); }
    }

    /// <summary>Pixel Pop: a 5x5 picture puzzle (nonogram).</summary>
    public class PixelPop : IPuzzle
    {
        public string Name { get { return "Pixel Pop"; } }
        public string Rules { get { return "Shade squares so each row and column matches its clues: each number is a run of shaded squares, in order, with a gap between runs. Tap or drag to shade; tap again to mark X."; } }
        public int Size { get { return n; } }
        readonly int n;
        public int[] Solution;               // 1 shaded
        public int[] Cells;                  // 0 empty, 1 shaded, 2 X
        public List<int>[] RowClues, ColClues;

        public static List<int> Runs(IEnumerable<int> line)
        {
            var o = new List<int>(); int c = 0;
            foreach (var v in line) { if (v == 1) c++; else if (c > 0) { o.Add(c); c = 0; } }
            if (c > 0) o.Add(c); if (o.Count == 0) o.Add(0); return o;
        }
        /// <summary>Level 0/1/2 = 5 x 5, 7 x 7, 10 x 10 (the daily uses 5 x 5).</summary>
        public PixelPop(Rng r, int level = 0)
        {
            n = new[] { 5, 7, 10 }[Lv.C(level)]; int nn = n * n;
            Cells = new int[nn]; RowClues = new List<int>[n]; ColClues = new List<int>[n];
            do { Solution = Enumerable.Range(0, nn).Select(_ => r.Next() < .58 ? 1 : 0).ToArray(); } while (Solution.Sum() < nn * .44);
            for (int k = 0; k < n; k++)
            {
                int kk = k;
                RowClues[k] = Runs(Enumerable.Range(0, n).Select(c => Solution[kk * n + c]));
                ColClues[k] = Runs(Enumerable.Range(0, n).Select(w => Solution[w * n + kk]));
            }
        }
        /// <summary>A set picture (holiday dailies): rows of '#' (shaded) and '.' (empty), all the same length.</summary>
        public PixelPop(string[] picture)
        {
            n = picture.Length; int nn = n * n;
            Cells = new int[nn]; RowClues = new List<int>[n]; ColClues = new List<int>[n];
            Solution = new int[nn];
            for (int rr = 0; rr < n; rr++) for (int c = 0; c < n; c++) Solution[rr * n + c] = picture[rr][c] == '#' ? 1 : 0;
            for (int k = 0; k < n; k++)
            {
                int kk = k;
                RowClues[k] = Runs(Enumerable.Range(0, n).Select(c => Solution[kk * n + c]));
                ColClues[k] = Runs(Enumerable.Range(0, n).Select(w => Solution[w * n + kk]));
            }
        }
        public void Tap(int i) { Cells[i] = (Cells[i] + 1) % 3; }

        /// <summary>Sets one square (used while dragging). Returns true if it changed.</summary>
        public bool Paint(int i, int state) { if (Cells[i] == state) return false; Cells[i] = state; return true; }

        /// <summary>True when a row (or column) already matches its clue, so its numbers can be dimmed.</summary>
        public bool RowDone(int k) { return Runs(Enumerable.Range(0, n).Select(c => Cells[k * n + c] == 1 ? 1 : 0)).SequenceEqual(RowClues[k]); }
        public bool ColDone(int k) { return Runs(Enumerable.Range(0, n).Select(w => Cells[w * n + k] == 1 ? 1 : 0)).SequenceEqual(ColClues[k]); }

        public bool IsSolved()
        {
            Func<int, int> f = i => Cells[i] == 1 ? 1 : 0;
            for (int k = 0; k < n; k++)
            {
                int kk = k;
                if (!Runs(Enumerable.Range(0, n).Select(c => f(kk * n + c))).SequenceEqual(RowClues[k])) return false;
                if (!Runs(Enumerable.Range(0, n).Select(w => f(w * n + kk))).SequenceEqual(ColClues[k])) return false;
            }
            return true;
        }
        public int[] Hint() { for (int i = 0; i < n * n; i++) if ((Cells[i] == 1) != (Solution[i] == 1)) { Cells[i] = Solution[i] == 1 ? 1 : 2; return new[] { i }; } return new int[0]; }
        public void Reset() { Array.Clear(Cells, 0, n * n); }
        public int StateOf(int i) { return Cells[i]; }
        public List<int> Wrong() { return Enumerable.Range(0, n * n).Where(i => (Cells[i] == 1 && Solution[i] == 0) || (Cells[i] == 2 && Solution[i] == 1)).ToList(); }
    }

    /// <summary>Number Crunch: 4x4 maths grid with cages (KenKen style).</summary>
    public class NumberCrunch : IPuzzle
    {
        public class Cage { public int[] CellsIn; public string Op; public int Target; }
        public string Name { get { return "Number Crunch"; } }
        public string Rules { get { return "Fill 1 to " + n + " once in every row and column. Each outlined cage must make its target number with the sign shown. Tap a square to cycle the number."; } }
        public int Size { get { return n; } }
        readonly int n, nn;
        public int[] Solution;
        public int[] CageOf;
        public List<Cage> Cages = new List<Cage>();
        public int[] Cells;                  // 0 empty, 1..n

        /// <summary>Level 0/1/2 = 4 x 4, 5 x 5, 6 x 6 (the daily uses 4 x 4).</summary>
        public NumberCrunch(Rng r, int level = 0)
        {
            n = 4 + Lv.C(level); nn = n * n; Solution = new int[nn]; CageOf = new int[nn]; Cells = new int[nn];
            var b = r.Shuffle(Enumerable.Range(1, n).ToList()); var sh = r.Shuffle(Grid.Range(n)); var cp = r.Shuffle(Grid.Range(n));
            for (int i = 0; i < nn; i++) { Solution[i] = b[(cp[i % n] + sh[i / n]) % n]; CageOf[i] = -1; }
            for (int i = 0; i < nn; i++)
            {
                if (CageOf[i] >= 0) continue; int id = Cages.Count; var cand = new List<int>();
                if (i % n < n - 1 && CageOf[i + 1] < 0) cand.Add(i + 1); if (i + n < nn) cand.Add(i + n);
                if (cand.Count > 0 && r.Next() < .8)
                {
                    int j = r.Pick(cand), x = Solution[i], y = Solution[j]; string op = r.Pick(new[] { "+", "×", "−" });
                    CageOf[i] = CageOf[j] = id;
                    Cages.Add(new Cage { CellsIn = new[] { i, j }, Op = op, Target = op == "+" ? x + y : op == "−" ? Math.Abs(x - y) : x * y });
                }
                else { CageOf[i] = id; Cages.Add(new Cage { CellsIn = new[] { i }, Op = "", Target = Solution[i] }); }
            }
        }
        public void Tap(int i) { Cells[i] = (Cells[i] + 1) % (n + 1); }
        public bool IsSolved()
        {
            if (Cells.Contains(0)) return false;
            for (int k = 0; k < n; k++)
            {
                int kk = k;
                if (Enumerable.Range(0, n).Select(c => Cells[kk * n + c]).Distinct().Count() < n) return false;
                if (Enumerable.Range(0, n).Select(w => Cells[w * n + kk]).Distinct().Count() < n) return false;
            }
            return Cages.All(c =>
            {
                int a = Cells[c.CellsIn[0]];
                if (c.Op == "") return a == c.Target;
                int b2 = Cells[c.CellsIn[1]];
                return c.Op == "+" ? a + b2 == c.Target : c.Op == "−" ? Math.Abs(a - b2) == c.Target : a * b2 == c.Target;
            });
        }
        public int[] Hint() { for (int i = 0; i < nn; i++) if (Cells[i] != Solution[i]) { Cells[i] = Solution[i]; return new[] { i }; } return new int[0]; }
        public int StateOf(int i) { return Cells[i]; }
        public List<int> Wrong() { return Enumerable.Range(0, nn).Where(i => Cells[i] > 0 && Cells[i] != Solution[i]).ToList(); }
        public void Reset() { Array.Clear(Cells, 0, nn); }
    }

    /// <summary>The 6 daily puzzles (5 until Dec 2 2026; Mike: 6 fits the screen better). Same seed for everyone on a given date. Each day picks 6 different
    /// types from every logic and word puzzle (never card games).</summary>
    public static class Daily
    {
        public static readonly string[] Logic = { "zip", "spark", "flip", "pixel", "crunch", "nine", "bridges", "circuits" };
        public static readonly string[] WordGames = { "search", "five", "cross", "scramble", "groups" };
        public static readonly string[] All = Logic.Concat(WordGames).ToArray();
        /// <summary>Word Hive was dropped on Dec 3 2026 for Scramble and Four Groups (Mike); earlier days keep their set.</summary>
        public static readonly DateTime NewWordGamesFrom = new DateTime(2026, 12, 3);
        static readonly string[] OldWordGames = { "search", "five", "hive", "cross" };
        [Obsolete("Daily types now change each day: use TypesFor(date)")] public static readonly string[] Order = Logic;
        public static readonly DateTime CrosswordFrom = new DateTime(2026, 12, 2);
        /// <summary>How many daily puzzles there are each day.</summary>
        public const int Count = 6;
        public static int DateSeed(DateTime d) { return d.Year * 10000 + d.Month * 100 + d.Day; }
        public static IPuzzle Create(string key, long seed)
        {
            var r = new Rng(seed);
            switch (key)
            {
                case "zip": return new ZipLine(r, 2);
                case "spark": return new SparkDrop(r, 1);
                case "flip": return new FlipGrid(r, 1);
                case "pixel": return new PixelPop(r, 0);
                case "search": return new WordSearch(r, 1);
                case "five": return new FiveLetters(r, 1);
                case "hive": return new WordHive(r, 1);
                case "cross": return new Crossword(r, 1);
                case "scramble": return new Scramble(r, 1);
                case "groups": return new FourGroups(r, 1);
                case "nine": return new NineLock(r, 0);
                case "bridges": return new Bridges(r, 2);
                case "circuits": return new Circuits(r, 1);
                default: return new NumberCrunch(r, 0);
            }
        }
        /// <summary>The daily puzzle types for a date (Count of them) (word games only when their lists are loaded).</summary>
        public static string[] TypesFor(DateTime d)
        {
            // Holiday days: all three word games and a holiday picture, plus two logic puzzles.
            if (Holidays.For(d) != null && WordData.Loaded)
            {
                var hr = new Rng((long)DateSeed(d) * 7919);
                var logic = hr.Shuffle(Logic.Where(x => x != "pixel").ToList()).Take(Count - 4).ToList();
                var set = new List<string> { "search", "five", d < NewWordGamesFrom ? "hive" : "scramble", "pixel" }; set.AddRange(logic);
                return hr.Shuffle(set).ToArray();
            }
            var pool = (WordData.Loaded ? (d < NewWordGamesFrom ? Logic.Concat(OldWordGames).ToArray() : All) : Logic).ToList();
            if (d < CrosswordFrom) pool.Remove("cross");   // days before Crossword came out keep their old set
            return new Rng((long)DateSeed(d) * 7919).Shuffle(pool).Take(Count).ToArray();   // the first 5 are the same as when there were 5
        }
        /// <summary>Daily puzzle k (0..Count-1) for a date.</summary>
        public static IPuzzle ForDate(DateTime d, int k)
        {
            string key = TypesFor(d)[k]; long seed = (long)DateSeed(d) * 10 + k;
            var h = Holidays.For(d);
            if (h != null) { var p = h.Create(key, seed); if (p != null) return p; }
            return Create(key, seed);
        }
        /// <summary>Points for a solve: faster is better, minimum 50.</summary>
        public static int Score(int seconds) { return Math.Max(50, 200 - seconds); }
    }
}
