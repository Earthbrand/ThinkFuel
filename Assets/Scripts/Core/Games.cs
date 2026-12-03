// Think Fuel: Golf solitaire, Four Down and the Think Fuel progress system.
using System;
using System.Collections.Generic;
using System.Linq;

namespace ThinkFuel.Core
{
    public struct Card
    {
        public int Rank;  // 1 = Ace ... 13 = King
        public int Suit;  // 0 spades, 1 hearts, 2 diamonds, 3 clubs
        public bool Red { get { return Suit == 1 || Suit == 2; } }
        public override string ToString() { return new[] { "", "A", "2", "3", "4", "5", "6", "7", "8", "9", "10", "J", "Q", "K" }[Rank] + "♠♥♦♣"[Suit]; }
    }

    /// <summary>Golf solitaire: clear 7 columns by playing cards one higher or lower than the pile.</summary>
    public class Golf
    {
        public List<Card>[] Columns = new List<Card>[7];
        public List<Card> Stock, Waste;
        readonly Stack<string> history = new Stack<string>();

        public Golf(long seed)
        {
            var r = new Rng(seed);
            var deck = r.Shuffle(Enumerable.Range(0, 52).Select(x => new Card { Rank = x % 13 + 1, Suit = x / 13 }).ToList());
            for (int c = 0; c < 7; c++) Columns[c] = deck.Skip(c * 5).Take(5).ToList();
            Stock = deck.Skip(35).Take(16).ToList();
            Waste = new List<Card> { deck[51] };
        }
        public Card Top { get { return Waste[Waste.Count - 1]; } }
        public int CardsLeft { get { return Columns.Sum(c => c.Count); } }
        public bool IsWon { get { return CardsLeft == 0; } }
        public bool CanPlay(int col) { var c = Columns[col]; return c.Count > 0 && Next(c[c.Count - 1].Rank, Top.Rank); }
        /// <summary>One apart, with the ace both high and low: A-2 and K-A both count.</summary>
        public static bool Next(int a, int b) { int d = Math.Abs(a - b); return d == 1 || d == 12; }
        public bool IsStuck { get { return Stock.Count == 0 && !Enumerable.Range(0, 7).Any(CanPlay); } }

        public bool Play(int col)
        {
            if (!CanPlay(col)) return false; Snapshot();
            var c = Columns[col]; Waste.Add(c[c.Count - 1]); c.RemoveAt(c.Count - 1); return true;
        }
        public bool Draw()
        {
            if (Stock.Count == 0) return false; Snapshot();
            Waste.Add(Stock[Stock.Count - 1]); Stock.RemoveAt(Stock.Count - 1); return true;
        }
        /// <summary>Undo (behind a rewarded ad in the app).</summary>
        public bool Undo(int moves = 1)
        {
            if (history.Count == 0) return false;
            string s = null; for (int k = 0; k < moves && history.Count > 0; k++) s = history.Pop();
            Restore(s); return true;
        }
        static string Enc(IEnumerable<Card> cs) { return string.Join(",", cs.Select(c => c.Rank + ":" + c.Suit)); }
        static List<Card> Dec(string s)
        {
            if (s.Length == 0) return new List<Card>();
            return s.Split(',').Select(t => { var p = t.Split(':'); return new Card { Rank = int.Parse(p[0]), Suit = int.Parse(p[1]) }; }).ToList();
        }
        void Snapshot() { history.Push(string.Join("|", Columns.Select(Enc)) + "#" + Enc(Stock) + "#" + Enc(Waste)); }
        void Restore(string s)
        {
            var parts = s.Split('#'); var cols = parts[0].Split('|');
            for (int c = 0; c < 7; c++) Columns[c] = Dec(cols[c]);
            Stock = Dec(parts[1]); Waste = Dec(parts[2]);
        }
    }

    /// <summary>Four Down: four in a row on a 7x6 board. Player 1 = you, 2 = opponent.</summary>
    public class FourDown
    {
        public const int W = 7, H = 6;
        public int[] Board = new int[W * H];   // row-major, row 0 at the top
        public int Turn = 1;
        public int Winner;                     // 0 none, 1 or 2, 3 draw

        public int Drop(int col, int player) { return DropOn(Board, col, player); }
        static int DropOn(int[] b, int col, int p)
        {
            for (int r = H - 1; r >= 0; r--) if (b[r * W + col] == 0) { b[r * W + col] = p; return r * W + col; }
            return -1;
        }
        public static bool Wins(int[] b, int p)
        {
            int[][] dirs = { new[] { 0, 1 }, new[] { 1, 0 }, new[] { 1, 1 }, new[] { 1, -1 } };
            for (int r = 0; r < H; r++) for (int c = 0; c < W; c++) foreach (var d in dirs)
                    {
                        int k = 0;
                        while (k < 4) { int rr = r + d[0] * k, cc = c + d[1] * k; if (rr < 0 || rr >= H || cc < 0 || cc >= W || b[rr * W + cc] != p) break; k++; }
                        if (k == 4) return true;
                    }
            return false;
        }
        /// <summary>Plays a move for the current player and updates Turn and Winner. Returns the cell index, or -1.</summary>
        public int Move(int col)
        {
            if (Winner != 0 || Board[col] != 0) return -1;
            int cell = Drop(col, Turn);
            if (Wins(Board, Turn)) Winner = Turn; else if (!Board.Contains(0)) Winner = 3; else Turn = 3 - Turn;
            return cell;
        }
        /// <summary>Computer opponent for practice games and onboarding.</summary>
        public int AiColumn(Rng r)
        {
            var order = new[] { 3, 2, 4, 1, 5, 0, 6 }.Where(c => Board[c] == 0).ToList();
            foreach (var p in new[] { 2, 1 })
                foreach (var c in order) { var t = (int[])Board.Clone(); DropOn(t, c, p); if (Wins(t, p)) return c; }
            var safe = order.Where(c =>
            {
                var t = (int[])Board.Clone(); DropOn(t, c, 2);
                return !order.Any(o => { var u = (int[])t.Clone(); return DropOn(u, o, 1) >= 0 && Wins(u, 1); });
            }).ToList();
            var pool = safe.Count > 0 ? safe : order;
            return r.Next() < .7 ? pool[0] : r.Pick(pool);
        }
    }

    /// <summary>Think Fuel tank, hero level and daily progress. Serialize with JsonUtility and PlayerPrefs.</summary>
    [Serializable]
    public class PlayerProgress
    {
        public int Fuel;            // 0..99
        public int Level = 1;
        public int DailyDate;       // yyyymmdd of the saved daily progress
        public bool[] DailyDone = new bool[Daily.Count];
        public int[] DailySeconds = new int[Daily.Count];
        public bool[] DailyLost = new bool[Daily.Count];
        /// <summary>Which puzzle type each result was for. Results used to be kept by position only, so when an app
        /// update changed a day's line-up an old result showed on a different puzzle (Mike, Dec 2 2026).</summary>
        public string[] DailyTypes = new string[Daily.Count];  // finished without solving (Five Letters out of tries): done, no points
        public int FreePuzzlesLeft = 3;
        public int Credits = 3;
        public List<string> PackSolved = new List<string>(); // "game:pack:index:seconds", best time kept (see Packs)     // spent on "Check" (mark wrong squares); +1 for each puzzle solved
        public bool HeroChosen;
        public bool ChatRulesAccepted;
        public long VipUntil;              // UTC ticks; VIP: no ads and 10 pack puzzles a day
        public int FreeHints;              // earned by levelling up; used before the hint ad
        public string PackDay = ""; public int PackPlays, PackExtra;   // pack puzzles started today, and extra plays from ads
        public int Felt, Back;             // chosen card-table colour and card back (unlocked by level)
        public bool IsVip { get { return VipUntil > DateTime.UtcNow.Ticks; } }
        public const int FreePackPlays = 3, VipPackPlays = 10;
        public int PackPlaysAllowed { get { return (IsVip ? VipPackPlays : FreePackPlays) + PackExtra; } }
        public void RollPackDay(DateTime today)
        {
            string d = today.ToString("yyyyMMdd");
            if (PackDay != d) { PackDay = d; PackPlays = 0; PackExtra = 0; }
        }
        public void AddVipDays(int days)
        {
            long start = Math.Max(VipUntil, DateTime.UtcNow.Ticks);
            VipUntil = start + TimeSpan.FromDays(days).Ticks;
        }
        public List<string> CardDaily = new List<string>();  // card-game daily deals won: "game:yyyymmdd:seconds" (last 60 kept)

        /// <summary>Seconds taken on this game's daily deal for the date, or -1 if not won yet.</summary>
        public int CardDailyTime(string game, string date)
        {
            string head = game + ":" + date + ":";
            foreach (var s in CardDaily) if (s.StartsWith(head)) { int t; if (int.TryParse(s.Substring(head.Length), out t)) return t; }
            return -1;
        }
        public void RecordCardDaily(string game, string date, int seconds)
        {
            if (CardDailyTime(game, date) >= 0) return;
            CardDaily.Add(game + ":" + date + ":" + seconds);
            if (CardDaily.Count > 60) CardDaily.RemoveRange(0, CardDaily.Count - 60);
        }   // agreed to the chat rules (asked once, before the first message)
        public string PlayerName = "";
        public string HeroGender = "m";
        public int HeroLook = 2;
        // Prototype friend game (until the server is live): record and whose turn it is.
        public int SarahWins = 3, SarahLosses = 2;
        public bool SarahYourTurn = true;

        /// <summary>Adds fuel; returns true if the hero levelled up.</summary>
        public bool AddFuel(int amount)
        {
            Fuel += amount; bool up = false;
            while (Fuel >= 100) { Fuel -= 100; Level++; up = true; }
            return up;
        }
        public void RollDay(DateTime today)
        {
            int d = Daily.DateSeed(today);
            if (d != DailyDate) { DailyDate = d; DailyDone = new bool[Daily.Count]; DailySeconds = new int[Daily.Count]; DailyLost = new bool[Daily.Count]; DailyTypes = new string[Daily.Count]; FreePuzzlesLeft = 3; }
            if (DailyTypes == null) DailyTypes = new string[Daily.Count];
            if (DailyTypes.Length != Daily.Count) Array.Resize(ref DailyTypes, Daily.Count);
            // Saves from when there were 5 dailies: grow the lists, keeping today's results.
            if (DailyDone == null) DailyDone = new bool[Daily.Count];
            if (DailySeconds == null) DailySeconds = new int[Daily.Count];
            if (DailyLost == null) DailyLost = new bool[Daily.Count];
            if (DailyDone.Length != Daily.Count) Array.Resize(ref DailyDone, Daily.Count);
            if (DailySeconds.Length != Daily.Count) Array.Resize(ref DailySeconds, Daily.Count);
            if (DailyLost.Length != Daily.Count) Array.Resize(ref DailyLost, Daily.Count);
        }
        /// <summary>Best solve of a pack puzzle, or null.</summary>
        public PackSolve? PackBest(string game, int pack, int index)
        {
            string head = Packs.Key(game, pack, index) + ":";
            foreach (var s in PackSolved) { PackSolve p; if (s.StartsWith(head) && PackSolve.TryParse(s, out p)) return p; }
            return null;
        }
        /// <summary>Records a solve; keeps the faster time. Returns true if this puzzle wasn't solved before.</summary>
        public bool RecordPack(string game, int pack, int index, int seconds)
        {
            var old = PackBest(game, pack, index);
            if (old.HasValue && old.Value.Seconds <= seconds) return false;
            if (old.HasValue) PackSolved.Remove(old.Value.ToString());
            PackSolved.Add(new PackSolve { Game = game, Pack = pack, Index = index, Seconds = seconds }.ToString());
            return !old.HasValue;
        }
        public int PackCount(string game, int pack) { int n = 0; for (int i = 0; i < Packs.PerPack; i++) if (PackBest(game, pack, i).HasValue) n++; return n; }
        public int PackStars(string game, int pack) { int n = 0; for (int i = 0; i < Packs.PerPack; i++) { var b = PackBest(game, pack, i); if (b.HasValue && b.Value.Star) n++; } return n; }

        /// <summary>Records a finished daily (solved, or lost) against its slot and puzzle type.</summary>
        public void RecordDaily(int k, string type, int result, bool lost)
        {
            DailyDone[k] = true; DailyLost[k] = lost; DailySeconds[k] = lost ? 0 : result; DailyTypes[k] = type;
        }

        /// <summary>Drops results that belong to a different puzzle than today's line-up shows in that slot.
        /// Old saves have no types: only a lost result can be told apart (only Five Letters could ever be lost).</summary>
        public void MatchDailyTypes(string[] types)
        {
            for (int k = 0; k < Daily.Count && k < types.Length; k++)
            {
                if (!DailyDone[k]) continue;
                bool wrong = DailyTypes[k] != null ? DailyTypes[k] != types[k] : DailyLost[k] && types[k] != "five";
                if (wrong) { DailyDone[k] = false; DailyLost[k] = false; DailySeconds[k] = 0; DailyTypes[k] = null; }
            }
        }

        public int DailyScore()
        {
            int s = 0; var types = Daily.TypesFor(DateTime.Today);
            for (int k = 0; k < Daily.Count; k++) if (DailyDone[k] && !DailyLost[k]) s += types[k] == "five" ? FiveLetters.TurnPoints(DailySeconds[k]) : Daily.Score(DailySeconds[k]);
            return s;
        }
    }
}
