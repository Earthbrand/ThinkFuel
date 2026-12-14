// Think Fuel: server calls and data for PvP games added Dec 2 2026: puzzle races (race.lua), Broadside (broadside.lua)
// and the board games on turnbased.lua (Checkers, Chess, Backgammon, Dots and Boxes).
using System;
using System.Threading.Tasks;

namespace ThinkFuel.Online
{
    /// <summary>Fields every turnbased.lua game view has.</summary>
    [Serializable] public class PvpBase
    {
        public string id; public string game; public int you; public string opponent_id; public string opponent_name; public bool open;
        public bool your_turn; public int turn; public int winner; public bool you_won; public string result; public int moves;
        public long created; public long updated;
        public bool Over { get { return winner != 0; } }
        public bool Draw { get { return winner == 3; } }
    }
    [Serializable] public class BoardSummary : PvpBase { public int pieces, their_pieces, off, their_off, score, their_score; public bool check; }
    [Serializable] public class BoardList { public BoardSummary[] games; }
    [Serializable] public class CheckersGame : PvpBase { public int[] board; public string[] legal; public int[] last; }
    [Serializable] public class ChessGame : PvpBase { public string[] board; public string[] legal; public int last_from = -1, last_to = -1; public bool check; }
    [Serializable] public class BackgammonGame : PvpBase
    {
        public int[] points; public int bar, their_bar, off, their_off; public int[] dice; public string[] legal;
        public string last_moves; public int[] last_dice; public bool skipped;
    }
    [Serializable] public class DotsGame : PvpBase { public int[] lines; public int[] boxes; public int last = -1; public int score, their_score; }

    [Serializable] public class ShipPos { public int cell; public bool down; public int len; }
    [Serializable] public class BsShot { public int by; public int cell = -1; public int result; public string ship; }
    [Serializable] public class BroadsideGame : PvpBase
    {
        public string phase; public bool placed, they_placed; public int[] your_shots, their_shots;
        public ShipPos[] your_fleet, their_fleet; public string[] sunk; public BsShot last;
    }
    [Serializable] public class BroadsideList { public BroadsideGame[] games; }

    [Serializable] public class RaceGame
    {
        public string id; public string game; public long seed; public int you; public string opponent_id; public string opponent_name; public bool open;
        public int your_score = -1, their_score = -1; public bool they_done; public bool your_turn; public bool started; public long elapsed;
        public int winner; public bool you_won; public string result; public long created; public long updated;
        public bool Over { get { return winner != 0; } }
        public bool Draw { get { return winner == 3; } }
    }
    [Serializable] public class RaceList { public RaceGame[] races; }

    [Serializable] public class AdsClaimReply { public bool ok, wait; public string mode; }
    [Serializable] public class AdsStatusReply { public string mode; }

    // ---- lifetime PvP record (record.lua, Dec 14 2026) ----
    [Serializable] public class PvpKindRecord { public string kind; public int played, won, lost, drawn; }
    [Serializable] public class PvpSummary { public int played, won, lost, drawn; public long since; public PvpKindRecord[] kinds; }
    /// <summary>One finished game in the player's history. result: "won" | "lost" | "drawn"; game: the race's puzzle.</summary>
    [Serializable] public class PvpPlayed { public string kind, game, id, result, opponent, how; public long finished; }
    [Serializable] public class PvpRecordReply { public PvpSummary summary; public PvpPlayed[] games; public string cursor; }

    public static partial class ServerLink
    {
        // ---- ads (ads.lua): spend the credit a reward video earned; "test" mode agrees straight away ----
        public static Task<AdsClaimReply> AdsClaim(string kind) { return Rpc<AdsClaimReply>("ads_claim", "{\"kind\":" + Q(kind ?? "") + "}"); }
        public static Task<AdsStatusReply> AdsStatus() { return Rpc<AdsStatusReply>("ads_status", "{}"); }

        // ---- lifetime record: summary plus one page of finished games, newest first (cursor "" = no more) ----
        public static Task<PvpRecordReply> PvpRecord(string cursor, int limit)
        {
            return Rpc<PvpRecordReply>("pvp_record", "{\"limit\":" + limit + (string.IsNullOrEmpty(cursor) ? "" : ",\"cursor\":" + Q(cursor)) + "}");
        }

        // ---- turnbased.lua board games: game = "checkers" | "chess" | "backgammon" | "dots" ----
        public static Task<T> BoardCreate<T>(string game, string opponentId) where T : class
        {
            return Rpc<T>(game + "_create", opponentId == null ? "{\"open\":true}" : "{\"opponent_id\":" + Q(opponentId) + "}");
        }
        public static Task<T> BoardGet<T>(string game, string id) where T : class { return Rpc<T>(game + "_get", "{\"id\":" + Q(id) + "}"); }
        /// <summary>fields: extra JSON members for the move, e.g. "\"line\":12".</summary>
        public static Task<T> BoardMove<T>(string game, string id, string fields) where T : class { return Rpc<T>(game + "_move", "{\"id\":" + Q(id) + "," + fields + "}"); }
        public static Task<T> BoardResign<T>(string game, string id) where T : class { return Rpc<T>(game + "_resign", "{\"id\":" + Q(id) + "}"); }
        public static Task<BoardList> BoardGames(string game) { return Rpc<BoardList>(game + "_list", "{}"); }

        // ---- Broadside ----
        public static Task<BroadsideGame> BroadsideCreate(string opponentId)
        {
            return Rpc<BroadsideGame>("broadside_create", opponentId == null ? "{\"open\":true}" : "{\"opponent_id\":" + Q(opponentId) + "}");
        }
        public static Task<BroadsideList> BroadsideGames() { return Rpc<BroadsideList>("broadside_list", "{}"); }
        public static Task<BroadsideGame> BroadsideGet(string id) { return Rpc<BroadsideGame>("broadside_get", "{\"id\":" + Q(id) + "}"); }
        public static Task<BroadsideGame> BroadsidePlace(string id, int[] cells, bool[] down)
        {
            var parts = new System.Collections.Generic.List<string>();
            for (int i = 0; i < cells.Length; i++) parts.Add("{\"cell\":" + cells[i] + ",\"down\":" + (down[i] ? "true" : "false") + "}");
            return Rpc<BroadsideGame>("broadside_place", "{\"id\":" + Q(id) + ",\"ships\":[" + string.Join(",", parts) + "]}");
        }
        public static Task<BroadsideGame> BroadsideFire(string id, int cell) { return Rpc<BroadsideGame>("broadside_fire", "{\"id\":" + Q(id) + ",\"cell\":" + cell + "}"); }
        public static Task<BroadsideGame> BroadsideResign(string id) { return Rpc<BroadsideGame>("broadside_resign", "{\"id\":" + Q(id) + "}"); }

        // ---- puzzle races ----
        public static Task<RaceGame> RaceCreate(string game, string opponentId)
        {
            return Rpc<RaceGame>("race_create", "{\"game\":" + Q(game) + (opponentId == null ? ",\"open\":true}" : ",\"opponent_id\":" + Q(opponentId) + "}"));
        }
        public static Task<RaceList> Races() { return Rpc<RaceList>("race_list", "{}"); }
        public static Task<RaceGame> RaceGet(string id) { return Rpc<RaceGame>("race_get", "{\"id\":" + Q(id) + "}"); }
        public static Task<RaceGame> RaceStart(string id) { return Rpc<RaceGame>("race_start", "{\"id\":" + Q(id) + "}"); }
        public static Task<RaceGame> RaceSubmit(string id, int seconds, int hints)
        {
            return Rpc<RaceGame>("race_submit", "{\"id\":" + Q(id) + ",\"seconds\":" + seconds + ",\"hints\":" + hints + "}");
        }
    }
}
