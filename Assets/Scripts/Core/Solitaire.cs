// Think Fuel: Klondike and FreeCell. Pure rules, no Unity, so they can be tested on their own.
// Both are played by tapping: tapping a card sends it (and the cards on top of it) to the best legal place.
using System;
using System.Collections.Generic;
using System.Linq;

namespace ThinkFuel.Core
{
    /// <summary>Where a card is: the waste pile, a tableau column, a foundation or a FreeCell free cell.</summary>
    public enum Pile { Waste, Column, Foundation, FreeCell }

    public static class Deck
    {
        public static List<Card> Shuffled(long seed)
        {
            var r = new Rng(seed);
            return r.Shuffle(Enumerable.Range(0, 52).Select(x => new Card { Rank = x % 13 + 1, Suit = x / 13 }).ToList());
        }
        public static string Enc(IEnumerable<Card> cs) { return string.Join(",", cs.Select(c => c.Rank + ":" + c.Suit)); }
        public static List<Card> Dec(string s)
        {
            if (string.IsNullOrEmpty(s)) return new List<Card>();
            return s.Split(',').Select(t => { var p = t.Split(':'); return new Card { Rank = int.Parse(p[0]), Suit = int.Parse(p[1]) }; }).ToList();
        }
        /// <summary>Can `top` go on `under` in a column: one lower and the other colour.</summary>
        public static bool Stacks(Card top, Card under) { return top.Rank == under.Rank - 1 && top.Red != under.Red; }
    }

    /// <summary>Klondike, draw one, unlimited passes through the deck. Build columns down in alternating
    /// colours (only a king goes in an empty column) and foundations up by suit from the ace.</summary>
    public class Klondike
    {
        public List<Card>[] Columns = new List<Card>[7];
        public int[] Hidden = new int[7];             // face-down cards at the bottom of each column
        public int[] Foundations = new int[4];        // top rank on each suit's foundation (0 = empty)
        public List<Card> Stock = new List<Card>(), Waste = new List<Card>();
        public int Moves;
        readonly Stack<string> history = new Stack<string>();

        public Klondike(long seed)
        {
            var deck = Deck.Shuffled(seed); int k = 0;
            for (int c = 0; c < 7; c++)
            {
                Columns[c] = new List<Card>();
                for (int i = 0; i <= c; i++) Columns[c].Add(deck[k++]);
                Hidden[c] = c;
            }
            Stock = deck.Skip(k).ToList();
        }

        public bool IsWon { get { return Foundations.All(f => f == 13); } }
        public bool AllFaceUp { get { return Hidden.All(h => h == 0); } }

        bool ToFoundationOk(Card c) { return Foundations[c.Suit] == c.Rank - 1; }

        public bool CanStack(Card top, int col)
        {
            var dest = Columns[col];
            if (dest.Count == 0) return top.Rank == 13;
            return Deck.Stacks(top, dest[dest.Count - 1]);
        }

        /// <summary>Tap the stock: turn one card, or turn the waste back over when the stock is empty.</summary>
        public bool Draw()
        {
            if (Stock.Count == 0 && Waste.Count == 0) return false;
            Snapshot();
            if (Stock.Count == 0) { Stock = Enumerable.Reverse(Waste).ToList(); Waste.Clear(); }
            else { Waste.Add(Stock[Stock.Count - 1]); Stock.RemoveAt(Stock.Count - 1); }
            Moves++;
            return true;
        }

        /// <summary>Tap a card: foundation first (top cards only), then a column. index = position in the column.</summary>
        public bool Tap(Pile pile, int which, int index = -1)
        {
            if (pile == Pile.Waste)
            {
                if (Waste.Count == 0) return false;
                var c = Waste[Waste.Count - 1];
                if (ToFoundationOk(c)) { Snapshot(); Waste.RemoveAt(Waste.Count - 1); Foundations[c.Suit] = c.Rank; Moves++; return true; }
                int dest = BestColumn(c, -1);
                if (dest < 0) return false;
                Snapshot(); Waste.RemoveAt(Waste.Count - 1); Columns[dest].Add(c); Moves++; return true;
            }
            if (pile == Pile.Column)
            {
                var col = Columns[which];
                if (index < Hidden[which] || index >= col.Count) return false;
                var c = col[index];
                bool top = index == col.Count - 1;
                if (top && ToFoundationOk(c)) { Snapshot(); col.RemoveAt(index); Foundations[c.Suit] = c.Rank; Flip(which); Moves++; return true; }
                int dest = BestColumn(c, which);
                if (dest < 0) return false;
                // Don't shuffle a king from one empty column base to another.
                if (c.Rank == 13 && index == 0 && Columns[dest].Count == 0) return false;
                Snapshot();
                var run = col.GetRange(index, col.Count - index); col.RemoveRange(index, col.Count - index);
                Columns[dest].AddRange(run); Flip(which); Moves++; return true;
            }
            if (pile == Pile.Foundation)
            {
                int suit = which; if (Foundations[suit] == 0) return false;
                var c = new Card { Rank = Foundations[suit], Suit = suit };
                int dest = BestColumn(c, -1);
                if (dest < 0) return false;
                Snapshot(); Foundations[suit]--; Columns[dest].Add(c); Moves++; return true;
            }
            return false;
        }

        /// <summary>Drag and drop: moves the card (and any cards on top of it in a column) to the named place.
        /// from: Waste (which ignored), Column (which, index), Foundation (which = suit). to: Column (dest) or Foundation.</summary>
        public bool Move(Pile from, int which, int index, Pile to, int dest)
        {
            Card c; int n = 1;
            if (from == Pile.Waste) { if (Waste.Count == 0) return false; c = Waste[Waste.Count - 1]; }
            else if (from == Pile.Column)
            {
                var col = Columns[which];
                if (index < Hidden[which] || index >= col.Count) return false;
                c = col[index]; n = col.Count - index;
            }
            else if (from == Pile.Foundation) { if (Foundations[which] == 0) return false; c = new Card { Rank = Foundations[which], Suit = which }; }
            else return false;
            if (to == Pile.Foundation)
            {
                if (n != 1 || from == Pile.Foundation || !ToFoundationOk(c)) return false;
                Snapshot(); TakeFrom(from, which, index); Foundations[c.Suit] = c.Rank; Moves++; return true;
            }
            if (to == Pile.Column)
            {
                if (dest < 0 || dest >= 7 || (from == Pile.Column && dest == which) || !CanStack(c, dest)) return false;
                Snapshot();
                var run = from == Pile.Column ? Columns[which].GetRange(index, n) : new List<Card> { c };
                TakeFrom(from, which, index);
                Columns[dest].AddRange(run); Moves++; return true;
            }
            return false;
        }

        void TakeFrom(Pile from, int which, int index)
        {
            if (from == Pile.Waste) Waste.RemoveAt(Waste.Count - 1);
            else if (from == Pile.Foundation) Foundations[which]--;
            else { var col = Columns[which]; col.RemoveRange(index, col.Count - index); Flip(which); }
        }

        /// <summary>A column the card can go on: a non-empty one first, then an empty one (kings).</summary>
        int BestColumn(Card c, int from)
        {
            for (int k = 0; k < 7; k++) if (k != from && Columns[k].Count > 0 && CanStack(c, k)) return k;
            for (int k = 0; k < 7; k++) if (k != from && Columns[k].Count == 0 && CanStack(c, k)) return k;
            return -1;
        }

        void Flip(int col) { if (Hidden[col] > 0 && Hidden[col] >= Columns[col].Count) Hidden[col] = Math.Max(0, Columns[col].Count - 1); }

        /// <summary>Once every card is face up and the deck is used up, the rest can go up by itself.</summary>
        public bool CanAutoFinish { get { return AllFaceUp && Stock.Count == 0 && Waste.Count <= 1 && !IsWon; } }

        /// <summary>Moves one card to a foundation if any can go; false when none can.</summary>
        public bool AutoStep()
        {
            if (Waste.Count > 0 && ToFoundationOk(Waste[Waste.Count - 1])) return Tap(Pile.Waste, 0);
            for (int c = 0; c < 7; c++)
            {
                var col = Columns[c];
                if (col.Count > 0 && ToFoundationOk(col[col.Count - 1])) return Tap(Pile.Column, c, col.Count - 1);
            }
            return false;
        }

        public bool Undo()
        {
            if (history.Count == 0) return false;
            var p = history.Pop().Split('#');
            var cols = p[0].Split('|'); var hid = p[1].Split(','); var fnd = p[2].Split(',');
            for (int c = 0; c < 7; c++) { Columns[c] = Deck.Dec(cols[c]); Hidden[c] = int.Parse(hid[c]); }
            for (int s = 0; s < 4; s++) Foundations[s] = int.Parse(fnd[s]);
            Stock = Deck.Dec(p[3]); Waste = Deck.Dec(p[4]);
            return true;
        }

        void Snapshot()
        {
            history.Push(string.Join("|", Columns.Select(Deck.Enc)) + "#" + string.Join(",", Hidden) + "#" + string.Join(",", Foundations)
                + "#" + Deck.Enc(Stock) + "#" + Deck.Enc(Waste));
            if (history.Count > 3000) { var keep = history.Take(2500).Reverse().ToList(); history.Clear(); foreach (var s in keep) history.Push(s); }
        }
    }

    /// <summary>FreeCell: all cards face up in 8 columns, 4 free cells for one card each, foundations up by suit.
    /// Columns build down in alternating colours; any card can go in an empty column.</summary>
    public class FreeCell
    {
        public List<Card>[] Columns = new List<Card>[8];
        public Card?[] Cells = new Card?[4];
        public int[] Foundations = new int[4];
        public int Moves;
        readonly Stack<string> history = new Stack<string>();

        public FreeCell(long seed)
        {
            var deck = Deck.Shuffled(seed);
            for (int c = 0; c < 8; c++) Columns[c] = new List<Card>();
            for (int i = 0; i < 52; i++) Columns[i % 8].Add(deck[i]);
        }

        public bool IsWon { get { return Foundations.All(f => f == 13); } }
        int FreeCells { get { return Cells.Count(c => c == null); } }
        int EmptyColumns(int except) { int n = 0; for (int k = 0; k < 8; k++) if (k != except && Columns[k].Count == 0) n++; return n; }

        /// <summary>How many cards can move together: (free cells + 1) doubled for each empty column not used as the target.</summary>
        public int MaxRun(int dest) { return (FreeCells + 1) << EmptyColumns(dest); }

        bool ToFoundationOk(Card c) { return Foundations[c.Suit] == c.Rank - 1; }

        /// <summary>True if the cards from index to the end of the column are a proper alternating-colour run.</summary>
        public bool IsRun(int col, int index)
        {
            var cs = Columns[col];
            for (int i = index; i < cs.Count - 1; i++) if (!Deck.Stacks(cs[i + 1], cs[i])) return false;
            return index < cs.Count;
        }

        public bool Tap(Pile pile, int which, int index = -1)
        {
            if (pile == Pile.FreeCell)
            {
                if (Cells[which] == null) return false;
                var c = Cells[which].Value;
                if (ToFoundationOk(c)) { Snapshot(); Cells[which] = null; Foundations[c.Suit] = c.Rank; Moves++; return true; }
                int dest = BestColumn(c, -1, 1);
                if (dest < 0) return false;
                Snapshot(); Cells[which] = null; Columns[dest].Add(c); Moves++; return true;
            }
            if (pile == Pile.Column)
            {
                var col = Columns[which];
                if (index < 0 || index >= col.Count || !IsRun(which, index)) return false;
                var c = col[index];
                int n = col.Count - index;
                bool top = n == 1;
                if (top && ToFoundationOk(c)) { Snapshot(); col.RemoveAt(index); Foundations[c.Suit] = c.Rank; Moves++; return true; }
                int dest = BestColumn(c, which, n);
                // A whole column moving into an empty one achieves nothing.
                if (dest >= 0 && !(index == 0 && Columns[dest].Count == 0))
                {
                    Snapshot();
                    var run = col.GetRange(index, n); col.RemoveRange(index, n);
                    Columns[dest].AddRange(run); Moves++; return true;
                }
                if (top)
                {
                    for (int k = 0; k < 4; k++)
                        if (Cells[k] == null) { Snapshot(); col.RemoveAt(index); Cells[k] = c; Moves++; return true; }
                }
                return false;
            }
            return false;
        }

        /// <summary>Drag and drop: from FreeCell (which) or Column (which, index; must be an ordered run) to a Column (dest),
        /// a FreeCell (dest) or the Foundation.</summary>
        public bool Move(Pile from, int which, int index, Pile to, int dest)
        {
            Card c; int n = 1;
            if (from == Pile.FreeCell) { if (Cells[which] == null) return false; c = Cells[which].Value; }
            else if (from == Pile.Column)
            {
                var col = Columns[which];
                if (index < 0 || index >= col.Count || !IsRun(which, index)) return false;
                c = col[index]; n = col.Count - index;
            }
            else return false;
            if (to == Pile.Foundation)
            {
                if (n != 1 || !ToFoundationOk(c)) return false;
                Snapshot(); Take(from, which, index); Foundations[c.Suit] = c.Rank; Moves++; return true;
            }
            if (to == Pile.FreeCell)
            {
                if (n != 1 || dest < 0 || dest >= 4 || Cells[dest] != null) return false;
                Snapshot(); Take(from, which, index); Cells[dest] = c; Moves++; return true;
            }
            if (to == Pile.Column)
            {
                if (dest < 0 || dest >= 8 || (from == Pile.Column && dest == which)) return false;
                var d = Columns[dest];
                if (d.Count > 0 && !Deck.Stacks(c, d[d.Count - 1])) return false;
                if (n > MaxRun(dest)) return false;
                Snapshot();
                var run = from == Pile.Column ? Columns[which].GetRange(index, n) : new List<Card> { c };
                Take(from, which, index);
                d.AddRange(run); Moves++; return true;
            }
            return false;
        }

        void Take(Pile from, int which, int index)
        {
            if (from == Pile.FreeCell) Cells[which] = null;
            else Columns[which].RemoveRange(index, Columns[which].Count - index);
        }

        int BestColumn(Card c, int from, int runLength)
        {
            for (int k = 0; k < 8; k++)
                if (k != from && Columns[k].Count > 0 && Deck.Stacks(c, Columns[k][Columns[k].Count - 1]) && runLength <= MaxRun(k)) return k;
            for (int k = 0; k < 8; k++)
                if (k != from && Columns[k].Count == 0 && runLength <= MaxRun(k)) return k;
            return -1;
        }

        /// <summary>Every column is in order (each card lower than the one under it), so the rest can go up by itself.</summary>
        public bool CanAutoFinish
        {
            get
            {
                if (IsWon) return false;
                for (int c = 0; c < 8; c++)
                    for (int i = 0; i < Columns[c].Count - 1; i++) if (Columns[c][i + 1].Rank >= Columns[c][i].Rank) return false;
                return true;
            }
        }

        public bool AutoStep()
        {
            for (int k = 0; k < 4; k++) if (Cells[k] != null && ToFoundationOk(Cells[k].Value)) return Tap(Pile.FreeCell, k);
            for (int c = 0; c < 8; c++)
            {
                var col = Columns[c];
                if (col.Count > 0 && ToFoundationOk(col[col.Count - 1])) return Tap(Pile.Column, c, col.Count - 1);
            }
            return false;
        }

        public bool Undo()
        {
            if (history.Count == 0) return false;
            var p = history.Pop().Split('#');
            var cols = p[0].Split('|');
            for (int c = 0; c < 8; c++) Columns[c] = Deck.Dec(cols[c]);
            var cells = p[1].Split('/');
            for (int k = 0; k < 4; k++) { var l = Deck.Dec(cells[k]); Cells[k] = l.Count > 0 ? (Card?)l[0] : null; }
            var fnd = p[2].Split(',');
            for (int s = 0; s < 4; s++) Foundations[s] = int.Parse(fnd[s]);
            return true;
        }

        void Snapshot()
        {
            history.Push(string.Join("|", Columns.Select(Deck.Enc)) + "#" +
                string.Join("/", Cells.Select(c => c == null ? "" : Deck.Enc(new[] { c.Value }))) + "#" + string.Join(",", Foundations));
            if (history.Count > 3000) { var keep = history.Take(2500).Reverse().ToList(); history.Clear(); foreach (var s in keep) history.Push(s); }
        }
    }

    /// <summary>TriPeaks: 28 cards in three overlapping peaks. Tap an uncovered card one higher or lower than the
    /// pile card (ace high or low, so K-A-2 all link). Tap the deck when stuck. Clear all three peaks to win.</summary>
    public class TriPeaks
    {
        public Card[] Board = new Card[28];
        public bool[] Gone = new bool[28];
        public List<Card> Stock, Waste;
        public int Streak, BestStreak;
        readonly Stack<string> history = new Stack<string>();

        // Rows: 0..2 the peak tops, 3..8, 9..17, 18..27 the bottom row (all face up at the start).
        public static int RowOf(int i) { return i < 3 ? 0 : i < 9 ? 1 : i < 18 ? 2 : 3; }

        /// <summary>The two cards lying on top of card i (none for the bottom row).</summary>
        public static int[] CoveredBy(int i)
        {
            if (i < 3) return new[] { 3 + 2 * i, 4 + 2 * i };
            if (i < 9) { int j = i - 3, p = j / 2, o = j % 2; return new[] { 9 + 3 * p + o, 10 + 3 * p + o }; }
            if (i < 18) { int m = i - 9; return new[] { 18 + m, 19 + m }; }
            return new int[0];
        }

        public TriPeaks(long seed)
        {
            var deck = Deck.Shuffled(seed);
            for (int i = 0; i < 28; i++) Board[i] = deck[i];
            Stock = deck.Skip(28).Take(23).ToList();
            Waste = new List<Card> { deck[51] };
        }

        public Card Top { get { return Waste[Waste.Count - 1]; } }
        public bool Exposed(int i) { return !Gone[i] && CoveredBy(i).All(k => Gone[k]); }
        public bool CanPlay(int i) { return Exposed(i) && Golf.Next(Board[i].Rank, Top.Rank); }
        public int CardsLeft { get { return Gone.Count(g => !g); } }
        public bool IsWon { get { return CardsLeft == 0; } }
        public bool IsStuck { get { return Stock.Count == 0 && !Enumerable.Range(0, 28).Any(CanPlay); } }

        public bool Play(int i)
        {
            if (!CanPlay(i)) return false;
            Snapshot(); Gone[i] = true; Waste.Add(Board[i]); Streak++; BestStreak = Math.Max(BestStreak, Streak); return true;
        }
        public bool Draw()
        {
            if (Stock.Count == 0) return false;
            Snapshot(); Waste.Add(Stock[Stock.Count - 1]); Stock.RemoveAt(Stock.Count - 1); Streak = 0; return true;
        }
        public bool Undo()
        {
            if (history.Count == 0) return false;
            var p = history.Pop().Split('#');
            for (int i = 0; i < 28; i++) Gone[i] = p[0][i] == '1';
            Stock = Deck.Dec(p[1]); Waste = Deck.Dec(p[2]); Streak = int.Parse(p[3]);
            return true;
        }
        void Snapshot() { history.Push(new string(Gone.Select(g => g ? '1' : '0').ToArray()) + "#" + Deck.Enc(Stock) + "#" + Deck.Enc(Waste) + "#" + Streak); }
    }
}
