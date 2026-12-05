// Think Fuel: real ads through Unity LevelPlay (Mike, Dec 4 2026; studio setup shared with Static Frontier).
//  • Banner: bottom of the screen, under the tab bar (the BETA strip / slot underneath shows when no banner is loaded).
//  • After-game ad: an interstitial after a finished game (App.Interstitial decides when).
//  • Reward video: when the player taps an "AD:" offer. The reward is paid only once the server agrees (ads.lua):
//    LevelPlay tells the server through the studio relay, and the app spends that credit with ads_claim.
//    Until the server has the LevelPlay private key it's in test mode and agrees straight away.
// The dashboard keeps the app in test mode until Mike turns it off for release. In the editor no SDK runs: the app's own
// "Ad preview" screens stand in.
using System;
using Unity.Services.LevelPlay;
using UnityEngine;

namespace ThinkFuel.Online
{
    public static class Ads
    {
        // From the LevelPlay dashboard (Apps ▸ Think Fuel, Dec 4 2026). Not secret.
        public const string AppKey = "2a3901b3d";
        public const string BannerId = "e4t7q073lur1damk";
        public const string InterstitialId = "r16hn1v4wevt8148";
        public const string RewardedId = "dipfevgajky4inby";

        static bool init, ready, bannerWanted = true;
        static LevelPlayBannerAd banner;
        static LevelPlayInterstitialAd inter;
        static LevelPlayRewardedAd reward;
        static Action interDone;
        static Action<bool> rewardDone;
        static bool rewardEarned;

        public static bool Started { get { return init; } }
        public static bool InterstitialReady { get { return ready && inter != null && inter.IsAdReady(); } }
        public static bool RewardReady { get { return ready && reward != null && reward.IsAdReady(); } }
        public static string State { get { return Application.isEditor ? "editor (previews)" : !init ? "not started" : !ready ? "starting" : "ready: banner " + (banner != null) + ", after-game " + InterstitialReady + ", reward " + RewardReady; } }

        /// <summary>Beta builds: allow LevelPlay's Integration Test Suite (test ads from each network, no device id needed). Set before Start.</summary>
        public static bool TestSuite;

        /// <summary>Opens LevelPlay's Integration Test Suite (only once LevelPlay has started with TestSuite on).</summary>
        public static bool OpenTestSuite() { if (!ready || !TestSuite) return false; LevelPlay.LaunchTestSuite(); return true; }

        /// <summary>Starts LevelPlay once (after the intro). userId: the player's server id, sent with each reward callback.</summary>
        public static void Start(string userId, bool showBanner)
        {
            bannerWanted = showBanner;
            if (init || Application.isEditor || string.IsNullOrEmpty(AppKey)) return;
            init = true;
            LevelPlay.OnInitSuccess += _ =>
            {
                ready = true;
                banner = new LevelPlayBannerAd(BannerId, new LevelPlayBannerAd.Config.Builder()
                    .SetSize(LevelPlayAdSize.BANNER).SetPosition(LevelPlayBannerPosition.BottomCenter)
                    .SetRespectSafeArea(true).SetDisplayOnLoad(bannerWanted).Build());
                banner.OnAdLoadFailed += e => Debug.Log("[ads] banner: " + e);
                banner.LoadAd();

                inter = new LevelPlayInterstitialAd(InterstitialId);
                inter.OnAdLoadFailed += e => { Debug.Log("[ads] after-game: " + e); Later(() => inter.LoadAd()); };
                inter.OnAdClosed += _a => { FinishInter(); inter.LoadAd(); };
                inter.OnAdDisplayFailed += (_a, e) => { Debug.LogWarning("[ads] after-game failed: " + e); FinishInter(); inter.LoadAd(); };
                inter.LoadAd();

                reward = new LevelPlayRewardedAd(RewardedId);
                reward.OnAdLoadFailed += e => { Debug.Log("[ads] reward: " + e); Later(() => reward.LoadAd()); };
                reward.OnAdRewarded += (_a, _r) => rewardEarned = true;
                reward.OnAdClosed += _a => { FinishReward(rewardEarned); reward.LoadAd(); };
                reward.OnAdDisplayFailed += (_a, e) => { Debug.LogWarning("[ads] reward failed: " + e); FinishReward(false); reward.LoadAd(); };
                reward.LoadAd();
            };
            if (TestSuite) LevelPlay.SetMetaData("is_test_suite", "enable");   // beta: lets Settings open LevelPlay's test suite
            LevelPlay.OnInitFailed += e => { Debug.LogWarning("[ads] LevelPlay start failed: " + e); init = false; };
            LevelPlay.Init(AppKey, string.IsNullOrEmpty(userId) ? null : userId);
        }

        /// <summary>The player's server id became known (or changed, e.g. after Sign in with Apple).</summary>
        public static void SetUser(string userId) { if (ready && !string.IsNullOrEmpty(userId)) LevelPlay.SetDynamicUserId(userId); }

        static async void Later(Action a) { await System.Threading.Tasks.Task.Delay(30000); try { a(); } catch (Exception) { } }

        /// <summary>Banner on or off (off for VIP).</summary>
        public static void ShowBanner(bool show)
        {
            bannerWanted = show;
            if (banner == null) return;
            if (show) banner.ShowAd(); else banner.HideAd();
        }

        /// <summary>Shows an after-game ad if one is loaded; done runs when it closes (or straight away if none).</summary>
        public static void ShowInterstitial(Action done)
        {
            if (!InterstitialReady) { if (done != null) done(); return; }
            interDone = done;
            inter.ShowAd();
        }

        static void FinishInter() { var d = interDone; interDone = null; if (d != null) d(); }

        /// <summary>Shows a reward video; done(true) once LevelPlay says it was watched to the end.</summary>
        public static void ShowReward(Action<bool> done)
        {
            if (!RewardReady) { if (done != null) done(false); return; }
            rewardDone = done; rewardEarned = false;
            reward.ShowAd();
        }

        static void FinishReward(bool earned) { var d = rewardDone; rewardDone = null; rewardEarned = false; if (d != null) d(earned); }
    }
}
