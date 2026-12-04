// Think Fuel: Four Groups (added with Scramble when Word Hive was dropped, Mike Dec 2 2026).
// Sixteen words hide four groups of four. Pick four words and SUBMIT: a right group locks in with its colour and
// name; "One away!" when three of the four belong together. Wrong guesses add 15 seconds to the time.
// Categories live in Resources/Words/groups.txt (difficulty|family|NAME: words), loaded into WordData.Groups.
// A puzzle never mixes two categories of the same family, and never uses a word that is also listed under
// another of its categories, so every puzzle has one answer.
using System;
using System.Collections.Generic;
using System.Linq;

namespace ThinkFuel.Core
{
    public class GroupDef
    {
        public int Difficulty; public string Family, Name; public string[] Words;
    }

    public class FourGroups : IPuzzle
    {
        public const int PenaltySeconds = 15;
        public readonly int level;
        public string Name { get { return "Four Groups"; } }
        public string Rules { get { return "Sixteen words hide four groups of four. Tap four words that belong together, then SUBMIT. \"One away\" means three of them do. Each wrong guess adds " + PenaltySeconds + " seconds."; } }
        public int Size { get { return 4; } }
        public GroupDef[] Groups = new GroupDef[4];
        public string[][] Answer = new string[4][];        // the four words used from each group
        public List<string> Board = new List<string>();     // words still on the board, in display order
        public List<int> Found = new List<int>();           // groups found, in the order found
        public HashSet<string> Picked = new HashSet<string>();
        public int Mistakes;
        public List<string> Tried = new List<string>();     // wrong guesses already made (not counted twice)

        /// <summary>Difficulty mix per level: easy, medium (the daily), hard.</summary>
        static readonly int[][] Mix = { new[] { 1, 1, 2, 2 }, new[] { 1, 2, 3, 4 }, new[] { 2, 3, 3, 4 } };

        public FourGroups(Rng r, int level = 1)
        {
            this.level = Lv.C(level);
            for (int attempt = 0; attempt < 200; attempt++)
                if (TryBuild(r, Mix[this.level])) return;
            // Very unlikely: relax the difficulty mix.
            for (int attempt = 0; attempt < 400; attempt++)
                if (TryBuild(r, null)) return;
            throw new InvalidOperationException("couldn't build a Four Groups puzzle");
        }

        bool TryBuild(Rng r, int[] mix)
        {
            var all = WordData.Groups;
            var chosen = new List<GroupDef>();
            var targets = mix ?? new[] { 0, 0, 0, 0 };
            foreach (int d in targets)
            {
                var options = all.Where(g => (d == 0 || g.Difficulty == d) && !chosen.Contains(g) && chosen.All(c => c.Family != g.Family)).ToList();
                if (options.Count == 0) return false;
                chosen.Add(r.Pick(options));
            }
            // Pick four words from each, avoiding any word listed under another chosen group.
            var answer = new string[4][];
            for (int i = 0; i < 4; i++)
            {
                var others = new HashSet<string>(chosen.Where((g, j) => j != i).SelectMany(g => g.Words));
                var ok = chosen[i].Words.Where(w => !others.Contains(w)).ToList();
                if (ok.Count < 4) return false;
                answer[i] = r.Shuffle(ok).Take(4).ToArray();
            }
            var words = answer.SelectMany(a => a).ToList();
            if (words.Distinct().Count() != 16) return false;
            Groups = chosen.OrderBy(g => g.Difficulty).ToArray();
            Answer = Groups.Select(g => answer[chosen.IndexOf(g)]).ToArray();
            Board = r.Shuffle(words).ToList();
            return true;
        }

        public int GroupOf(string w) { for (int i = 0; i < 4; i++) if (Answer[i].Contains(w)) return i; return -1; }

        /// <summary>Tap a word: picks or un-picks it (at most four).</summary>
        public void Tap(string w)
        {
            if (!Board.Contains(w)) return;
            if (Picked.Contains(w)) Picked.Remove(w);
            else if (Picked.Count < 4) Picked.Add(w);
        }
        public void Tap(int i) { if (i >= 0 && i < Board.Count) Tap(Board[i]); }

        /// <summary>Submits the four picked words. Returns null when they're a group, else a message
        /// ("One away!", "Not a group", "Already tried", "Pick four words").</summary>
        public string Submit()
        {
            if (Picked.Count != 4) return "Pick four words";
            var key = string.Join(",", Picked.OrderBy(w => w, StringComparer.Ordinal));
            var counts = Picked.GroupBy(GroupOf).Select(g => g.Count()).OrderByDescending(c => c).ToList();
            if (counts[0] == 4)
            {
                int g = GroupOf(Picked.First());
                Found.Add(g); foreach (var w in Answer[g]) Board.Remove(w);
                Picked.Clear();
                return null;
            }
            if (Tried.Contains(key)) return "Already tried";
            Tried.Add(key); Mistakes++;
            return counts[0] == 3 ? "One away!" : "Not a group";
        }

        public void Shuffle(Rng r) { Board = r.Shuffle(Board).ToList(); }
        public void ClearPicks() { Picked.Clear(); }

        public bool IsSolved() { return Found.Count == 4; }

        /// <summary>Hint: reveals the easiest group not found yet. Returns its number.</summary>
        public int[] Hint()
        {
            for (int g = 0; g < 4; g++)
                if (!Found.Contains(g))
                {
                    Found.Add(g); foreach (var w in Answer[g]) { Board.Remove(w); Picked.Remove(w); }
                    return new[] { g };
                }
            return new int[0];
        }

        public void Reset() { Picked.Clear(); }   // found groups stay found
        public int StateOf(int i) { return Found.Contains(i) ? 1 : 0; }
        public List<int> Wrong() { return new List<int>(); }
    }
}
