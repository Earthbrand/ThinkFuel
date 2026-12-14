// Think Fuel: the studio's shared holiday calendar from the server (holidays_get, Dec 11 2026). Raw JSON, read by
// Core/HolidayThemes.cs; null when offline or the server doesn't have it.
using System;
using System.Threading.Tasks;
using UnityEngine;

namespace ThinkFuel.Online
{
    public static partial class ServerLink
    {
        public static async Task<string> HolidaysGet()
        {
            if (!Online) return null;
            try
            {
                await Fresh();
                var res = await client.RpcAsync(session, "holidays_get", "{}");
                return res.Payload;
            }
            catch (Exception e) { Debug.Log("[server] holidays_get: " + e.Message); return null; }
        }
    }
}
