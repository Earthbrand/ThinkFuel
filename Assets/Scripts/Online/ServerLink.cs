// Think Fuel: the connection to the game server (Nakama on the server PC, reached through the Cloudflare tunnel).
// Every call returns null or false instead of throwing, so the game keeps working offline.
// Server functions are documented in C:\Server\games\thinkfuel\README.txt.
using System;
using System.Threading.Tasks;
using Nakama;
using UnityEngine;

namespace ThinkFuel.Online
{
    [Serializable] public class OnlineGame
    {
        public string id; public int you; public string opponent_id; public string opponent_name;
        public int[] board; public int turn; public bool your_turn; public int winner; public bool you_won;
        public int last; public int moves; public long created; public long updated; public string result;
        public bool open;   // waiting for a random opponent to join
        public bool Over { get { return winner != 0; } }
        public bool Draw { get { return winner == 3; } }
    }
    [Serializable] public class GameList { public OnlineGame[] games; }
    [Serializable] public class Invite { public string code; public long expires; }
    [Serializable] public class InviteResult { public string friend_id; public string friend_name; public OnlineGame game; }
    [Serializable] public class LeagueRow { public string user_id; public string name; public int score; public bool you; public int level; }
    [Serializable] public class League { public LeagueRow[] rows; }
    [Serializable] public class DailyResult { public int points; public bool already; }
    [Serializable] public class PackResult { public int points; public bool star; public bool pack_complete; public bool already; }
    [Serializable] public class PackProgress { public string[] solved; }
    [Serializable] public class BoardRow { public int rank; public string name; public long score; public bool you; public int level; }
    [Serializable] public class BoardYou { public int rank; public long score; }
    [Serializable] public class PackBoard { public BoardRow[] rows; public BoardYou you; public string period; }
    [Serializable] public class Person { public string id; public string name; public int unread; public int level; }
    [Serializable] public class FriendInvite { public string code; public long expires; }
    [Serializable] public class FriendsInfo
    {
        public string code; public Person[] friends; public Person[] incoming; public Person[] outgoing;
        public FriendInvite[] invites; public Person[] blocked;
    }
    [Serializable] public class FindResult { public string kind; public Person friend; public Person[] players; }
    [Serializable] public class AddResult { public bool ok; public int state; }
    [Serializable] public class OkResult { public bool ok; }
    [Serializable] public class ChatMessage { public string id; public bool mine; public string text; public string image_id; public bool image_removed; public long ts; }
    [Serializable] public class ChatPage { public ChatMessage[] messages; public bool can_send; }
    [Serializable] public class ChatImage { public string data; }
    [Serializable] public class InboxMessage { public string id; public int code; public string title; public string text; public long time; public bool read; }
    [Serializable] public class Broadcast { public string id; public string title; public string text; public long created; }
    [Serializable] public class HeartsSeat { public string name; public bool bot; public int score; public int taken; public int cards; public bool passed; public bool you; public bool open; }
    [Serializable] public class HeartsPlay { public int seat; public int card; }
    [Serializable] public class HeartsTrick { public HeartsPlay[] cards; public int winner; }
    [Serializable] public class HeartsGame
    {
        public string id; public int you; public HeartsSeat[] seats; public int[] hand; public int[] legal; public string phase;
        public int pass_dir; public int hand_no; public int target; public int turn; public HeartsPlay[] trick; public HeartsTrick last_trick;
        public int[] received; public bool hearts_broken; public bool your_turn; public int[] winners; public long updated;
        public bool host; public long open_until; public int open_seats;   // phase "waiting": an open game filling with random players
    }
    [Serializable] public class OpenGame { public string id; public string game; public string host_name; public int host_level; public int seats_open; public long created; }
    [Serializable] public class OpenGames { public OpenGame[] games; }
    [Serializable] public class JoinResult { public string game; public string id; }
    [Serializable] public class HeartsSummary { public string id; public string[] others; public int score; public bool your_turn; public string phase; public bool over; public bool won; public int hand_no; public long updated; }
    [Serializable] public class HeartsList { public HeartsSummary[] games; }
    [Serializable] public class Reward { public string id; public int credits; public int fuel; public int vip_days; public string title; public string text; }
    [Serializable] public class Rewards { public Reward[] rewards; }
    [Serializable] public class Inbox { public InboxMessage[] messages; public Broadcast[] broadcasts; }
    [Serializable] public class AppVersionInfo { public int latest; public int minimum; public string url; public string message; public string invite_url; }
    [Serializable] public class NameResult { public string status; public string name; public string requested; public bool approved; }

    public static partial class ServerLink
    {
        // In the editor on the server PC, talk to Nakama directly; everywhere else, go through the tunnel.
#if UNITY_EDITOR
        const string Scheme = "http", Host = "127.0.0.1"; const int Port = 7360;
#else
        const string Scheme = "https", Host = "thinkfuel-api.orbitnorthsoftware.ca"; const int Port = 443;
#endif
        static IClient client;
        static ISession session;
        static Task<bool> connecting;

        public static bool Online { get { return session != null; } }
        /// <summary>True once this account is tied to the player's Apple ID, so its progress is saved to the cloud.</summary>
        public static bool AppleLinked { get; private set; }
        public static string MyId { get { return session != null ? session.UserId : null; } }
        /// <summary>Last error message from the server, in plain words, for a toast.</summary>
        public static string LastError { get; private set; }

        /// <summary>Signs in with this phone's own account (made automatically on first use).</summary>
        public static Task<bool> Connect(string displayName)
        {
            if (connecting == null || connecting.IsCompleted && !Online) connecting = ConnectNow(displayName);
            return connecting;
        }

        static async Task<bool> ConnectNow(string displayName)
        {
            try
            {
                var keyFile = Resources.Load<TextAsset>("server_key");
                if (keyFile == null || string.IsNullOrEmpty(keyFile.text.Trim())) { LastError = "No server key in this build"; return false; }
                if (client == null) client = new Client(Scheme, Host, Port, keyFile.text.Trim(), UnityWebRequestAdapter.Instance);
                session = await client.AuthenticateDeviceAsync(DeviceId(), null, true);
                var account = await client.GetAccountAsync(session);
                AppleLinked = account != null && account.User != null && !string.IsNullOrEmpty(account.User.AppleId);
                LastError = null;
                return true;
            }
            catch (Exception e) { LastError = Friendly(e); session = null; return false; }
        }

        /// <summary>This phone's own id for its guest login: made once, then kept.</summary>
        static string DeviceId()
        {
            var deviceId = PlayerPrefs.GetString("tf.device", "");
            if (string.IsNullOrEmpty(deviceId))
            {
                deviceId = SystemInfo.deviceUniqueIdentifier;
                if (string.IsNullOrEmpty(deviceId) || deviceId == SystemInfo.unsupportedIdentifier) deviceId = Guid.NewGuid().ToString();
                PlayerPrefs.SetString("tf.device", deviceId); PlayerPrefs.Save();
            }
            return deviceId;
        }

        // ---- Sign in with Apple and cloud save ----
        public enum AppleResult { Linked, ExistingAccount, Failed }

        /// <summary>Ties this phone's account to the player's Apple ID. ExistingAccount = that Apple ID
        /// already has a Think Fuel account (from another phone or a reinstall): call SwitchToApple to use it.</summary>
        public static async Task<AppleResult> LinkApple(string identityToken)
        {
            if (!Online) { LastError = "You're offline"; return AppleResult.Failed; }
            try { await Fresh(); await client.LinkAppleAsync(session, identityToken); AppleLinked = true; LastError = null; return AppleResult.Linked; }
            catch (ApiResponseException e) when (e.StatusCode == 409) { return AppleResult.ExistingAccount; }
            catch (Exception e) { LastError = Friendly(e); return AppleResult.Failed; }
        }

        /// <summary>Signs in to the account that already belongs to this Apple ID, and moves this phone onto it,
        /// so later launches land there too. The guest account this phone was using is deleted by the server.</summary>
        public static async Task<bool> SwitchToApple(string identityToken)
        {
            if (client == null) { LastError = "You're offline"; return false; }
            try
            {
                var s = await client.AuthenticateAppleAsync(identityToken, null, false);
                await client.RpcAsync(s, "account_claim_device", "{\"device_id\":" + Q(DeviceId()) + "}");
                session = s; AppleLinked = true; LastError = null;
                return true;
            }
            catch (Exception e) { LastError = Friendly(e); return false; }
        }

        /// <summary>The progress saved to this account (JSON), or null if there is none.</summary>
        public static async Task<string> LoadCloudSave()
        {
            if (!Online) return null;
            try
            {
                await Fresh();
                var res = await client.ReadStorageObjectsAsync(session, new IApiReadStorageObjectId[] {
                    new StorageObjectId { Collection = "save", Key = "progress", UserId = session.UserId } });
                foreach (var o in res.Objects) return o.Value;
                return null;
            }
            catch (Exception e) { LastError = Friendly(e); return null; }
        }

        /// <summary>Saves progress (JSON) to this account. Only the player can read or change it.</summary>
        public static async Task<bool> SaveCloud(string json)
        {
            if (!Online || !AppleLinked) return false;
            try
            {
                await Fresh();
                await client.WriteStorageObjectsAsync(session, new IApiWriteStorageObject[] {
                    new WriteStorageObject { Collection = "save", Key = "progress", Value = json, PermissionRead = 1, PermissionWrite = 1 } });
                return true;
            }
            catch (Exception e) { LastError = Friendly(e); Debug.LogWarning("[server] cloud save: " + e.Message); return false; }
        }

        /// <summary>Deletes this account and everything the server keeps for it. The phone starts again as a new guest.</summary>
        public static async Task<bool> DeleteAccount()
        {
            if (!Online) { LastError = "You're offline"; return false; }
            try
            {
                await Fresh();
                await client.RpcAsync(session, "account_delete", "{}");
                session = null; AppleLinked = false; connecting = null;
                PlayerPrefs.DeleteKey("tf.device"); PlayerPrefs.Save();
                return true;
            }
            catch (Exception e) { LastError = Friendly(e); return false; }
        }

        // ---- puzzle packs ----
        public static Task<PackResult> SubmitPack(string game, int pack, int index, int seconds)
        {
            return Rpc<PackResult>("pack_submit", "{\"game\":" + Q(game) + ",\"pack\":" + pack + ",\"index\":" + index + ",\"seconds\":" + seconds + "}");
        }
        public static Task<PackProgress> LoadPackProgress() { return Rpc<PackProgress>("pack_progress", "{}"); }
        /// <summary>The public pack leaderboard: "week" or "all".</summary>
        public static Task<PackBoard> PackLeaderboard(string period) { return Rpc<PackBoard>("pack_board", "{\"period\":" + Q(period) + "}"); }

        /// <summary>Sends a bug report to the server (kept for the developer; the player can't read it back).</summary>
        public static async Task<bool> ReportBug(string message, string screen, string version, string device, string os)
        {
            if (!Online) return false;
            var r = await Rpc<DailyResult>("report_bug", "{\"message\":" + Q(message) + ",\"screen\":" + Q(screen) + ",\"version\":" + Q(version)
                + ",\"device\":" + Q(device) + ",\"os\":" + Q(os) + "}");
            return r != null;
        }

        // ---- Names (checked on the server: offensive names need approval, every name belongs to one player) ----
        public static Task<NameResult> NameStatus() { return Rpc<NameResult>("name_status", "{}"); }
        public static Task<NameResult> SetName(string name) { return Rpc<NameResult>("name_set", "{\"name\":" + Q(name) + "}"); }
        public static Task<NameResult> SubmitName(string name) { return Rpc<NameResult>("name_submit", "{\"name\":" + Q(name) + "}"); }
        public static Task<NameResult> ReclaimName(bool yes) { return Rpc<NameResult>("name_reclaim", "{\"yes\":" + (yes ? "true" : "false") + "}"); }

        // ---- Friends ----
        public static Task<FriendsInfo> Friends() { return Rpc<FriendsInfo>("friends_list", "{}"); }
        public static Task<FindResult> FindFriend(string query) { return Rpc<FindResult>("friend_find", "{\"query\":" + Q(query) + "}"); }
        public static Task<AddResult> AddFriend(string id) { return Rpc<AddResult>("friend_add", "{\"id\":" + Q(id) + "}"); }
        public static Task<OkResult> RemoveFriend(string id) { return Rpc<OkResult>("friend_remove", "{\"id\":" + Q(id) + "}"); }
        public static Task<OkResult> BlockPlayer(string id) { return Rpc<OkResult>("friend_block", "{\"id\":" + Q(id) + "}"); }
        public static Task<Invite> CreateFriendInvite() { return Rpc<Invite>("invite_create", "{\"game\":false}"); }
        public static Task<OkResult> CancelInvite(string code) { return Rpc<OkResult>("invite_cancel", "{\"code\":" + Q(code) + "}"); }

        // ---- Hearts with friends ----
        public static Task<HeartsGame> HeartsCreate(string[] friendIds, int target)
        {
            var parts = new System.Collections.Generic.List<string>();
            foreach (var id in friendIds) parts.Add(Q(id));
            return Rpc<HeartsGame>("hearts_create", "{\"friends\":[" + string.Join(",", parts) + "],\"target\":" + target + "}");
        }
        public static Task<HeartsList> HeartsGames() { return Rpc<HeartsList>("hearts_list", "{}"); }
        public static Task<HeartsGame> HeartsGet(string id) { return Rpc<HeartsGame>("hearts_get", "{\"id\":" + Q(id) + "}"); }
        public static Task<HeartsGame> HeartsPass(string id, int[] cards) { return Rpc<HeartsGame>("hearts_pass", "{\"id\":" + Q(id) + ",\"cards\":[" + string.Join(",", cards) + "]}"); }
        public static Task<HeartsGame> HeartsPlayCard(string id, int card) { return Rpc<HeartsGame>("hearts_play", "{\"id\":" + Q(id) + ",\"card\":" + card + "}"); }
        public static Task<HeartsGame> HeartsCreateOpen(int target) { return Rpc<HeartsGame>("hearts_create", "{\"open\":true,\"target\":" + target + "}"); }
        public static Task<HeartsGame> HeartsStart(string id) { return Rpc<HeartsGame>("hearts_start", "{\"id\":" + Q(id) + "}"); }

        // ---- PvP: open games for random opponents ----
        public static Task<OpenGames> OpenGameList(string game = null) { return Rpc<OpenGames>("pvp_open_list", game == null ? "{}" : "{\"game\":" + Q(game) + "}"); }
        public static Task<JoinResult> JoinOpenGame(string id) { return Rpc<JoinResult>("pvp_join", "{\"id\":" + Q(id) + "}"); }
        public static Task<OkResult> CancelOpenGame(string id) { return Rpc<OkResult>("pvp_cancel", "{\"id\":" + Q(id) + "}"); }
        public static Task<OnlineGame> CreateOpenFourDown() { return Rpc<OnlineGame>("fourdown_create", "{\"open\":true}"); }
        public static Task<OkResult> HeartsLeave(string id) { return Rpc<OkResult>("hearts_leave", "{\"id\":" + Q(id) + "}"); }

        // ---- Inbox: messages and broadcasts from Think Fuel ----
        public static Task<Inbox> InboxList() { return Rpc<Inbox>("inbox_list", "{}"); }
        public static Task<AppVersionInfo> AppVersion() { return Rpc<AppVersionInfo>("app_version", "{}"); }
        public static Task<OkResult> SetLevel(int level) { return Rpc<OkResult>("level_set", "{\"level\":" + level + "}"); }
        public static Task<Rewards> ClaimRewards() { return Rpc<Rewards>("reward_claim", "{}"); }
        public static Task<OkResult> InboxRead(string[] ids)
        {
            var parts = new System.Collections.Generic.List<string>();
            foreach (var id in ids) parts.Add(Q(id));
            return Rpc<OkResult>("inbox_read", "{\"ids\":[" + string.Join(",", parts) + "]}");
        }

        // ---- Messages ----
        public static Task<ChatPage> ChatList(string friendId) { return Rpc<ChatPage>("chat_list", "{\"with\":" + Q(friendId) + "}"); }
        public static Task<ChatMessage> ChatSend(string friendId, string text, string jpegBase64, string thumbBase64 = null)
        {
            string img = string.IsNullOrEmpty(jpegBase64) ? "" : ",\"image\":" + Q(jpegBase64) + (string.IsNullOrEmpty(thumbBase64) ? "" : ",\"thumb\":" + Q(thumbBase64));
            return Rpc<ChatMessage>("chat_send", "{\"to\":" + Q(friendId) + ",\"text\":" + Q(text) + img + "}");
        }
        public static Task<ChatImage> ChatImage(string imageId) { return Rpc<ChatImage>("chat_image", "{\"id\":" + Q(imageId) + "}"); }
        public static Task<OkResult> ChatHide(string messageId) { return Rpc<OkResult>("chat_hide", "{\"id\":" + Q(messageId) + "}"); }
        public static Task<OkResult> ChatReport(string messageId, string reason, bool block)
        {
            return Rpc<OkResult>("chat_report", "{\"id\":" + Q(messageId) + ",\"reason\":" + Q(reason) + ",\"block\":" + (block ? "true" : "false") + "}");
        }

        // Sessions last 2 hours; sign in again quietly when one is about to run out.
        static async Task Fresh()
        {
            if (session != null && session.HasExpired(DateTime.UtcNow.AddMinutes(2)))
            {
                try { session = await client.SessionRefreshAsync(session); }
                catch (Exception) { session = null; await ConnectNow(null); }
            }
        }

        static async Task<T> Rpc<T>(string id, string json) where T : class
        {
            if (!Online) { LastError = "You're offline"; return null; }
            try
            {
                await Fresh();
                if (Debug.isDebugBuild) Debug.Log("[server] -> " + id);
                var res = await client.RpcAsync(session, id, json ?? "{}");
                if (Debug.isDebugBuild) Debug.Log("[server] <- " + id + " " + (res.Payload ?? "").Length + " bytes");
                LastError = null;
                return JsonUtility.FromJson<T>(res.Payload);
            }
            catch (Exception e) { LastError = Friendly(e); Debug.LogWarning("[server] " + id + ": " + e.Message); return null; }
        }

        static string Friendly(Exception e)
        {
            var api = e as ApiResponseException;
            if (api != null && !string.IsNullOrEmpty(api.Message)) return api.Message;
            return "Can't reach the server right now";
        }

        static string Q(string s) { return "\"" + (s ?? "").Replace("\\", "\\\\").Replace("\"", "\\\"") + "\""; }

        // ---- Four Down against friends ----
        public static Task<GameList> ListGames() { return Rpc<GameList>("fourdown_list", "{}"); }
        public static Task<OnlineGame> GetGame(string id) { return Rpc<OnlineGame>("fourdown_get", "{\"game_id\":" + Q(id) + "}"); }
        public static Task<OnlineGame> Move(string id, int col) { return Rpc<OnlineGame>("fourdown_move", "{\"game_id\":" + Q(id) + ",\"col\":" + col + "}"); }
        public static Task<OnlineGame> Resign(string id) { return Rpc<OnlineGame>("fourdown_resign", "{\"game_id\":" + Q(id) + "}"); }
        public static Task<OnlineGame> Challenge(string opponentId) { return Rpc<OnlineGame>("fourdown_create", "{\"opponent_id\":" + Q(opponentId) + "}"); }

        // ---- invites, daily scores, league ----
        public static Task<Invite> CreateInvite() { return Rpc<Invite>("invite_create", "{}"); }
        public static Task<InviteResult> AcceptInvite(string code) { return Rpc<InviteResult>("invite_accept", "{\"code\":" + Q(code.Trim().ToUpperInvariant()) + "}"); }
        public static Task<League> WeeklyLeague() { return Rpc<League>("league_week", "{}"); }
        public static Task<DailyResult> SubmitDaily(DateTime day, int index, int seconds, int turns = 0)
        {
            int date = day.Year * 10000 + day.Month * 100 + day.Day;
            return Rpc<DailyResult>("daily_submit", "{\"date\":\"" + date + "\",\"index\":" + index + ",\"seconds\":" + seconds + (turns > 0 ? ",\"turns\":" + turns : "") + "}");
        }
    }
}
