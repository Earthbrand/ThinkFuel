// Think Fuel: Nine Lock (Sudoku-style), Bridges and Circuits. Pure C#, like Puzzles.cs.
using System;
using System.Collections.Generic;
using System.Linq;

namespace ThinkFuel.Core
{
    /// <summary>Nine Lock: fill the 9 x 9 grid so every row, column and 3 x 3 box has 1 to 9 once.
    /// Every puzzle has exactly one answer. Level 0/1/2 leaves about 40, 32 or 26 numbers given.</summary>
    public class NineLock : IPuzzle
    {
        public string Name { get { return "Nine Lock"; } }
        public string Rules { get { return "Fill every row, column and 3 x 3 box with 1 to 9, each once. Tap a square, then a number. Grey numbers are given. Turn on NOTES to pencil in small guesses; placing a number clears it from the notes in its row, column and box."; } }
        public int Size { get { return 9; } }
        public int[] Solution = new int[81];
        public int[] Cells = new int[81];      // 0 empty
        public bool[] Given = new bool[81];
        public int Selected = -1;
        /// <summary>Pencil marks: bit v set = v noted in that square (Mike, Dec 2 2026).</summary>
        public int[] Notes = new int[81];
        public bool NoteMode;

        public NineLock(Rng r, int level = 1)
        {
            var g = new int[81];
            Fill(g, 0, r);
            Array.Copy(g, Solution, 81);
            int target = new[] { 40, 32, 26 }[Lv.C(level)];
            var puzzle = (int[])g.Clone(); int givens = 81;
            foreach (var i in r.Shuffle(Grid.Range(81)))
            {
                if (givens <= target) break;
                int keep = puzzle[i]; puzzle[i] = 0;
                if (CountSolutions((int[])puzzle.Clone(), 2) != 1) puzzle[i] = keep; else givens--;
            }
            for (int i = 0; i < 81; i++) { Given[i] = puzzle[i] != 0; Cells[i] = puzzle[i]; }
        }

        static bool Ok(int[] g, int i, int v)
        {
            int row = i / 9, col = i % 9, br = row / 3 * 3, bc = col / 3 * 3;
            for (int k = 0; k < 9; k++)
                if (g[row * 9 + k] == v || g[k * 9 + col] == v || g[(br + k / 3) * 9 + bc + k % 3] == v) return false;
            return true;
        }

        static bool Fill(int[] g, int i, Rng r)
        {
            if (i == 81) return true;
            foreach (var v in r.Shuffle(Enumerable.Range(1, 9).ToList()))
                if (Ok(g, i, v)) { g[i] = v; if (Fill(g, i + 1, r)) return true; g[i] = 0; }
            return false;
        }

        /// <summary>Counts answers up to `limit` (fills the emptiest-choice square first).</summary>
        public static int CountSolutions(int[] g, int limit)
        {
            int best = -1, bestCount = 10;
            for (int i = 0; i < 81; i++)
            {
                if (g[i] != 0) continue;
                int c = 0; for (int v = 1; v <= 9; v++) if (Ok(g, i, v)) c++;
                if (c == 0) return 0;
                if (c < bestCount) { bestCount = c; best = i; if (c == 1) break; }
            }
            if (best < 0) return 1;
            int found = 0;
            for (int v = 1; v <= 9 && found < limit; v++)
                if (Ok(g, best, v)) { g[best] = v; found += CountSolutions(g, limit - found); g[best] = 0; }
            return found;
        }

        public void Tap(int i) { Selected = i; }
        /// <summary>Puts a number (0 clears) in the selected square. Returns true if it changed.</summary>
        public bool Put(int v)
        {
            if (Selected < 0 || Given[Selected]) return false;
            if (v == 0 && Cells[Selected] == 0 && Notes[Selected] != 0) { Notes[Selected] = 0; return true; }   // erase notes
            if (Cells[Selected] == v) return false;
            Cells[Selected] = v;
            if (v != 0) { Notes[Selected] = 0; ClearNote(Selected, v); }
            return true;
        }

        /// <summary>Notes mode: adds or removes v as a pencil mark in the selected empty square.</summary>
        public bool ToggleNote(int v)
        {
            if (Selected < 0 || Given[Selected] || Cells[Selected] != 0 || v < 1 || v > 9) return false;
            Notes[Selected] ^= 1 << v; return true;
        }

        public bool HasNote(int i, int v) { return (Notes[i] & (1 << v)) != 0; }

        /// <summary>A number placed in square i removes that number from the notes in its row, column and box.</summary>
        public void ClearNote(int i, int v)
        {
            int row = i / 9, col = i % 9, br = row / 3 * 3, bc = col / 3 * 3, bit = ~(1 << v);
            for (int k = 0; k < 9; k++)
            {
                Notes[row * 9 + k] &= bit; Notes[k * 9 + col] &= bit; Notes[(br + k / 3) * 9 + bc + k % 3] &= bit;
            }
        }
        /// <summary>True if square i's number clashes with another in its row, column or box.</summary>
        public bool Clash(int i)
        {
            int v = Cells[i]; if (v == 0) return false;
            int row = i / 9, col = i % 9, br = row / 3 * 3, bc = col / 3 * 3;
            for (int k = 0; k < 9; k++)
            {
                int a = row * 9 + k, b = k * 9 + col, c = (br + k / 3) * 9 + bc + k % 3;
                if ((a != i && Cells[a] == v) || (b != i && Cells[b] == v) || (c != i && Cells[c] == v)) return true;
            }
            return false;
        }
        public bool IsSolved() { for (int i = 0; i < 81; i++) if (Cells[i] != Solution[i]) return false; return true; }
        public int[] Hint()
        {
            int i = Selected >= 0 && !Given[Selected] && Cells[Selected] != Solution[Selected] ? Selected
                  : Enumerable.Range(0, 81).FirstOrDefault(x => Cells[x] != Solution[x] && Cells[x] != 0, -1);
            if (i < 0) i = Enumerable.Range(0, 81).FirstOrDefault(x => Cells[x] == 0, -1);
            if (i < 0) return new int[0];
            Cells[i] = Solution[i]; Notes[i] = 0; ClearNote(i, Solution[i]); return new[] { i };
        }
        public void Reset() { for (int i = 0; i < 81; i++) { if (!Given[i]) Cells[i] = 0; Notes[i] = 0; } Selected = -1; }
        public int StateOf(int i) { return Cells[i]; }
        public List<int> Wrong() { return Enumerable.Range(0, 81).Where(i => !Given[i] && Cells[i] != 0 && Cells[i] != Solution[i]).ToList(); }
    }

    static class SeqExt
    {
        public static int FirstOrDefault(this IEnumerable<int> s, Func<int, bool> f, int fallback)
        {
            foreach (var x in s) if (f(x)) return x;
            return fallback;
        }
    }

    /// <summary>Bridges: join the islands with bridges. Each island's number is how many bridges touch it.
    /// Bridges run straight across or down, at most two between the same islands, never cross, and every
    /// island must end up connected. Level 0/1/2 = 7 x 7, 9 x 9, 11 x 11 grids.</summary>
    public class Bridges : IPuzzle
    {
        public string Name { get { return "Bridges"; } }
        public string Rules { get { return "Each island's number is how many bridges touch it. Drag from one island to another to build a bridge; drag again for a double. Tap a bridge to remove it (or drag a third time). Bridges never cross, and every island must link up."; } }
        public int Size { get { return n; } }
        readonly int n;
        public Dictionary<int, int> Islands = new Dictionary<int, int>();          // cell -> number
        public Dictionary<long, int> Built = new Dictionary<long, int>();          // pair key -> 1 or 2
        public Dictionary<long, int> Solution = new Dictionary<long, int>();

        public static long Key(int a, int b) { return a < b ? (long)a * 10000 + b : (long)b * 10000 + a; }
        public static int A(long k) { return (int)(k / 10000); }
        public static int B(long k) { return (int)(k % 10000); }

        /// <summary>Level 0/1/2 = 10 x 10, 12 x 12, 14 x 14 (Mike, Dec 3 2026: "bigger and harder", numbers up to 8; the daily
        /// uses 14 x 14). Islands are packed close, many get double bridges and extra links make loops, and harder levels
        /// always have some 7s and 8s.</summary>
        public Bridges(Rng r, int level = 1)
        {
            int lv = Lv.C(level);
            n = new[] { 10, 12, 14 }[lv];
            int target = new[] { 22, 32, 44 }[lv];
            int bigWanted = new[] { 1, 2, 3 }[lv];      // islands of 7 or 8 to aim for
            for (int attempt = 0; ; attempt++)
            {
                Islands.Clear(); Solution.Clear();
                var used = new HashSet<int>();       // cells taken by islands or bridges
                int first = r.Range(n * n); Islands[first] = 0; used.Add(first);
                for (int tries = 0; Islands.Count < target && tries < 6000; tries++)
                {
                    int from = r.Pick(Islands.Keys.ToList());
                    int dir = r.Range(4), dr = new[] { -1, 1, 0, 0 }[dir], dc = new[] { 0, 0, -1, 1 }[dir];
                    int len = 2 + r.Range(3);     // 2 to 4 squares: islands sit close together
                    int row = from / n, col = from % n, er = row + dr * len, ec = col + dc * len;
                    if (er < 0 || er >= n || ec < 0 || ec >= n) continue;
                    int to = er * n + ec; bool clear = !used.Contains(to);
                    for (int k = 1; k < len && clear; k++) clear = !used.Contains((row + dr * k) * n + col + dc * k);
                    // keep islands from touching side by side, which reads badly
                    if (clear && Grid.Neighbours(to, n).Any(x => Islands.ContainsKey(x))) clear = false;
                    if (!clear) continue;
                    for (int k = 1; k < len; k++) used.Add((row + dr * k) * n + col + dc * k);
                    used.Add(to); Islands[to] = 0;
                    Solution[Key(from, to)] = 1 + (r.Next() < .55 ? 1 : 0);
                }
                if (Islands.Count < target - 2) continue;
                // Extra bridges between islands that can already see each other, where nothing is in the way: these
                // make loops, so there's more than one way to reach an island and the numbers are bigger.
                foreach (var a in r.Shuffle(Islands.Keys.ToList()))
                    for (int d = 0; d < 4; d++)
                    {
                        int b = Neighbour(a, d); if (b < 0) continue;
                        long k = Key(a, b);
                        if (!Solution.ContainsKey(k) && r.Next() < .7 && !Crosses(a, b, Solution, used, true)) { Solution[k] = 1 + (r.Next() < .5 ? 1 : 0); MarkPath(a, b, used); }
                    }
                // Big numbers: islands with bridges on all four sides go double all round (8), three sides make 6.
                int big = 0;
                foreach (var a in r.Shuffle(Islands.Keys.ToList()))
                {
                    var keys = new List<long>();
                    for (int d = 0; d < 4; d++) { int b = Neighbour(a, d); if (b >= 0 && Solution.ContainsKey(Key(a, b))) keys.Add(Key(a, b)); }
                    if (keys.Count < 4 || big >= bigWanted) continue;
                    foreach (var k in keys) Solution[k] = 2;
                    big++;
                }
                foreach (var kv in Solution) { Islands[A(kv.Key)] += kv.Value; Islands[B(kv.Key)] += kv.Value; }
                int sevens = Islands.Values.Count(v => v >= 7);
                if (sevens < bigWanted && attempt < 40) continue;
                return;
            }
        }

        /// <summary>The first island from `a` in direction d (0 up, 1 down, 2 left, 3 right), or -1.</summary>
        public int Neighbour(int a, int d)
        {
            int dr = new[] { -1, 1, 0, 0 }[d], dc = new[] { 0, 0, -1, 1 }[d], row = a / n + dr, col = a % n + dc;
            while (row >= 0 && row < n && col >= 0 && col < n)
            {
                int i = row * n + col; if (Islands.ContainsKey(i)) return i;
                row += dr; col += dc;
            }
            return -1;
        }

        IEnumerable<int> Between(int a, int b)
        {
            int ar = a / n, ac = a % n, br = b / n, bc = b % n, dr = Math.Sign(br - ar), dc = Math.Sign(bc - ac);
            for (int row = ar + dr, col = ac + dc; row != br || col != bc; row += dr, col += dc) yield return row * n + col;
        }

        void MarkPath(int a, int b, HashSet<int> used) { foreach (var i in Between(a, b)) used.Add(i); }

        /// <summary>True if a bridge a-b would cross one of `bridges` (or, while generating, a used cell).</summary>
        bool Crosses(int a, int b, Dictionary<long, int> bridges, HashSet<int> used, bool generating)
        {
            var mine = new HashSet<int>(Between(a, b));
            if (generating) return mine.Any(used.Contains);
            foreach (var kv in bridges)
            {
                int x = A(kv.Key), y = B(kv.Key);
                if (Key(a, b) == kv.Key) continue;
                if (Between(x, y).Any(mine.Contains)) return true;
            }
            return false;
        }

        /// <summary>The player dragged from island a towards b: adds a bridge, makes it double, or removes it.
        /// Returns null if done, else why not.</summary>
        public string Connect(int a, int b)
        {
            if (!Islands.ContainsKey(a) || !Islands.ContainsKey(b) || a == b) return "Drag from one island to another";
            if (a / n != b / n && a % n != b % n) return "Bridges only go straight across or down";
            int d = a / n == b / n ? (b > a ? 3 : 2) : (b > a ? 1 : 0);
            if (Neighbour(a, d) != b) return "There's an island in the way";
            long k = Key(a, b); int now; Built.TryGetValue(k, out now);
            if (now == 0 && Crosses(a, b, Built, null, false)) return "Bridges can't cross";
            if (now == 2) Built.Remove(k); else Built[k] = now + 1;
            return null;
        }

        public int Count(int island) { return Built.Where(kv => A(kv.Key) == island || B(kv.Key) == island).Sum(kv => kv.Value); }

        bool Connected()
        {
            var seen = new HashSet<int>(); var todo = new Stack<int>(); todo.Push(Islands.Keys.First());
            while (todo.Count > 0)
            {
                int i = todo.Pop(); if (!seen.Add(i)) continue;
                foreach (var kv in Built) { if (A(kv.Key) == i) todo.Push(B(kv.Key)); else if (B(kv.Key) == i) todo.Push(A(kv.Key)); }
            }
            return seen.Count == Islands.Count;
        }

        public void Tap(int i) { }
        public bool IsSolved() { return Islands.All(kv => Count(kv.Key) == kv.Value) && Connected(); }
        public int[] Hint()
        {
            foreach (var kv in Built.ToList()) // remove a wrong bridge first
                if (!Solution.ContainsKey(kv.Key)) { Built.Remove(kv.Key); return new[] { A(kv.Key), B(kv.Key) }; }
            foreach (var kv in Solution)
            {
                int now; Built.TryGetValue(kv.Key, out now);
                if (now != kv.Value) { Built[kv.Key] = kv.Value; return new[] { A(kv.Key), B(kv.Key) }; }
            }
            return new int[0];
        }
        public void Reset() { Built.Clear(); }
        public int StateOf(int i) { return Islands.ContainsKey(i) ? Count(i) : 0; }
        /// <summary>Islands with too many bridges, or touched by a bridge the answer doesn't have.</summary>
        public List<int> Wrong()
        {
            var w = new HashSet<int>(Islands.Keys.Where(i => Count(i) > Islands[i]));
            foreach (var kv in Built)
            {
                int s; Solution.TryGetValue(kv.Key, out s);
                if (kv.Value > s) { w.Add(A(kv.Key)); w.Add(B(kv.Key)); }
            }
            return w.ToList();
        }
    }

    /// <summary>Circuits: join each pair of matching terminals with a wire. Wires run square to square,
    /// never cross or share a square, and together fill the whole board. Level 0/1/2 = 5 x 5, 6 x 6, 7 x 7.</summary>
    public class Circuits : IPuzzle
    {
        public string Name { get { return "Circuits"; } }
        public string Rules { get { return "Connect each pair of matching terminals with a wire. Drag from a terminal. Wires can't cross or share a square, and every square must be used."; } }
        public int Size { get { return n; } }
        readonly int n;
        public int Pairs;
        public int[] Terminal;                 // pair index at each terminal square, else -1
        public int[] SolutionOwner;            // pair index for every square in our answer
        public List<int>[] SolutionWires;      // our answer's wire for each pair, terminal to terminal
        public List<int>[] Wires;              // each pair's wire, starting at one of its terminals
        public int Drawing = -1;               // the pair the finger is drawing

        public Circuits(Rng r, int level = 1)
        {
            n = 5 + Lv.C(level); int nn = n * n;
            Pairs = new[] { 4, 6, 7 }[Lv.C(level)];
            // One long path through every square (as in Zip Line), cut into Pairs pieces of 3+ squares.
            int[] path = null;
            while (path == null)
            {
                var starts = Grid.Range(nn).Where(i => (n % 2 == 0) || (i / n + i % n) % 2 == 0).ToList();
                int s = r.Pick(starts); var p = new List<int> { s }; var vis = new HashSet<int> { s }; int steps = 0;
                Func<int, int> free = j => Grid.Neighbours(j, n).Count(x => !vis.Contains(x));
                Func<bool> dfs = null;
                dfs = () =>
                {
                    if (p.Count == nn) return true; if (++steps > 20000) return false;
                    var cand = r.Shuffle(Grid.Neighbours(p[p.Count - 1], n).Where(j => !vis.Contains(j)).ToList()).OrderBy(free).ToList();
                    foreach (var j in cand) { p.Add(j); vis.Add(j); if (dfs()) return true; p.RemoveAt(p.Count - 1); vis.Remove(j); }
                    return false;
                };
                if (dfs()) path = p.ToArray();
            }
            var cuts = new List<int>();
            while (true)
            {
                cuts = r.Shuffle(Enumerable.Range(3, nn - 5).ToList()).Take(Pairs - 1).OrderBy(x => x).ToList();
                var bounds = new List<int> { 0 }; bounds.AddRange(cuts); bounds.Add(nn);
                if (Enumerable.Range(0, Pairs).All(k => bounds[k + 1] - bounds[k] >= 3)) { cuts = bounds; break; }
            }
            Terminal = Enumerable.Repeat(-1, nn).ToArray(); SolutionOwner = new int[nn]; SolutionWires = new List<int>[Pairs];
            for (int k = 0; k < Pairs; k++)
            {
                SolutionWires[k] = new List<int>();
                for (int x = cuts[k]; x < cuts[k + 1]; x++) { SolutionOwner[path[x]] = k; SolutionWires[k].Add(path[x]); }
                Terminal[path[cuts[k]]] = k; Terminal[path[cuts[k + 1] - 1]] = k;
            }
            Wires = Enumerable.Range(0, Pairs).Select(_ => new List<int>()).ToArray();
        }

        /// <summary>The pair whose wire covers square i, or -1.</summary>
        public int Owner(int i) { for (int k = 0; k < Pairs; k++) if (Wires[k].Contains(i)) return k; return -1; }
        bool Adjacent(int a, int b) { return Math.Abs(a / n - b / n) + Math.Abs(a % n - b % n) == 1; }
        public bool Complete(int k)
        {
            var w = Wires[k]; return w.Count >= 2 && Terminal[w[0]] == k && Terminal[w[w.Count - 1]] == k && w[0] != w[w.Count - 1];
        }

        /// <summary>Finger down on square i. Returns true if anything changed.</summary>
        public bool Press(int i)
        {
            Drawing = -1;
            if (Terminal[i] >= 0) { int k = Terminal[i]; Wires[k].Clear(); Wires[k].Add(i); Drawing = k; return true; }
            int o = Owner(i); if (o < 0) return false;
            int at = Wires[o].IndexOf(i); Wires[o].RemoveRange(at + 1, Wires[o].Count - at - 1); Drawing = o; return true;
        }

        /// <summary>The finger moved onto square i while drawing. Returns true if anything changed.</summary>
        public bool DragTo(int i)
        {
            if (Drawing < 0) return false;
            var w = Wires[Drawing]; if (w.Count == 0) return false;
            int head = w[w.Count - 1]; if (i == head) return false;
            int back = w.IndexOf(i);
            if (back >= 0) { w.RemoveRange(back + 1, w.Count - back - 1); return true; }   // drag back over your own wire
            if (!Adjacent(head, i) || Complete(Drawing)) return false;
            if (Terminal[i] >= 0 && Terminal[i] != Drawing) return false;                // another pair's terminal
            int o = Owner(i);
            if (o >= 0) { int at = Wires[o].IndexOf(i); Wires[o].RemoveRange(at, Wires[o].Count - at); } // cut through another wire
            w.Add(i); return true;
        }

        public void Tap(int i) { Press(i); Drawing = -1; }
        public bool IsSolved()
        {
            if (!Enumerable.Range(0, Pairs).All(Complete)) return false;
            return Wires.Sum(w => w.Count) == n * n;
        }
        public int[] Hint()
        {
            for (int k = 0; k < Pairs; k++)
            {
                var want = SolutionWires[k];
                if (Complete(k) && Wires[k].Count == want.Count && want.All(Wires[k].Contains)) continue;
                // Lay the answer's wire for pair k, cutting any other wire in its way back to before the overlap.
                foreach (var o in Enumerable.Range(0, Pairs))
                    if (o != k) { int cut = Wires[o].FindIndex(want.Contains); if (cut >= 0) Wires[o].RemoveRange(cut, Wires[o].Count - cut); }
                Wires[k] = new List<int>(want);
                return want.ToArray();
            }
            return new int[0];
        }
        public void Reset() { foreach (var w in Wires) w.Clear(); Drawing = -1; }
        public int StateOf(int i) { return Owner(i); }
        public List<int> Wrong() { return Enumerable.Range(0, n * n).Where(i => Owner(i) >= 0 && Owner(i) != SolutionOwner[i]).ToList(); }
    }
}
