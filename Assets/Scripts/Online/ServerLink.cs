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
        public bool Over { get { return winner != 0; } }
        public bool Draw { get { return winner == 3; } }
    }
    [Serializable] public class GameList { public OnlineGame[] games; }
    [Serializable] public class Invite { public string code; public long expires; }
    [Serializable] public class InviteResult { public string friend_id; public string friend_name; public OnlineGame game; }
    [Serializable] public class LeagueRow { public string user_id; public string name; public int score; public bool you; }
    [Serializable] public class League { public LeagueRow[] rows; }
    [Serializable] public class DailyResult { public int points; public bool already; }

    public static class ServerLink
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
                var deviceId = PlayerPrefs.GetString("tf.device", "");
                if (string.IsNullOrEmpty(deviceId))
                {
                    deviceId = SystemInfo.deviceUniqueIdentifier;
                    if (string.IsNullOrEmpty(deviceId) || deviceId == SystemInfo.unsupportedIdentifier) deviceId = Guid.NewGuid().ToString();
                    PlayerPrefs.SetString("tf.device", deviceId); PlayerPrefs.Save();
                }
                session = await client.AuthenticateDeviceAsync(deviceId, null, true);
                if (!string.IsNullOrEmpty(displayName)) await client.UpdateAccountAsync(session, null, displayName);
                LastError = null;
                return true;
            }
            catch (Exception e) { LastError = Friendly(e); session = null; return false; }
        }

        public static async Task SetName(string displayName)
        {
            if (!Online || string.IsNullOrEmpty(displayName)) return;
            try { await Fresh(); await client.UpdateAccountAsync(session, null, displayName); }
            catch (Exception e) { LastError = Friendly(e); }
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
                var res = await client.RpcAsync(session, id, json ?? "{}");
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
        public static Task<DailyResult> SubmitDaily(DateTime day, int index, int seconds)
        {
            int date = day.Year * 10000 + day.Month * 100 + day.Day;
            return Rpc<DailyResult>("daily_submit", "{\"date\":\"" + date + "\",\"index\":" + index + ",\"seconds\":" + seconds + "}");
        }
    }
}
