// Think Fuel overlays: comic sound-effect bursts, ad placeholders and toasts.
// Ads come from Unity LevelPlay (Online/Ads.cs); the "Ad preview" screens stand in when no ad is loaded (always in the editor).
using System;
using ThinkFuel.Online;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace ThinkFuel.UI
{
    public partial class App
    {
        IEnumerator After(float seconds, Action then) { yield return new WaitForSeconds(seconds); then(); }

        RectTransform Shade(string name, float alpha)
        {
            var rt = K.Rect(overlay, name);
            var img = rt.gameObject.AddComponent<Image>(); img.color = new Color(0, 0, 0, alpha); // blocks taps underneath
            return rt;
        }

        /// <summary>Starburst with a sound-effect word ("POW!"), then calls next.</summary>
        void Burst(string word, Action next)
        {
            Sfx.Play(word == "FULL TANK!" ? "level" : "pow");
            var shade = Shade("Burst", .55f);
            var holder = K.Rect(shade, "Star"); holder.anchorMin = holder.anchorMax = new Vector2(.5f, .55f); holder.sizeDelta = new Vector2(340, 340);
            var outer = K.Raw(holder, "Outer", Theme.Star, Color.black); K.Place(outer.rectTransform, -.02f, -.02f, 1.02f, 1.02f);
            K.Raw(holder, "Yellow", Theme.Star, Theme.Yellow);
            var red = K.Raw(holder, "Red", Theme.Star, Theme.Pow); K.Place(red.rectTransform, .11f, .11f, .89f, .89f);
            var t = K.Inked(K.Label(holder, word, Theme.Display, 72, Theme.Yellow, TextAnchor.MiddleCenter, true), 6);
            K.Place(t.rectTransform, .08f, .2f, .92f, .8f); t.rectTransform.localEulerAngles = new Vector3(0, 0, 8);
            StartCoroutine(Pop(holder, shade.gameObject, next));
        }

        IEnumerator Pop(RectTransform holder, GameObject root, Action next)
        {
            float d = .35f;
            for (float t = 0; t < d; t += Time.deltaTime)
            {
                float k = t / d, s = 1 + 2.2f * Mathf.Pow(k - 1, 3) + 1.2f * Mathf.Pow(k - 1, 2); // springy ease-out
                holder.localScale = Vector3.one * Mathf.Max(.05f, s); holder.localEulerAngles = new Vector3(0, 0, -20 * (1 - k));
                yield return null;
            }
            holder.localScale = Vector3.one; holder.localEulerAngles = Vector3.zero;
            yield return new WaitForSeconds(.95f);
            Destroy(root);
            if (next != null) next();
        }

        float lastAfterGameAd = -999;
        string adsMode = "test";   // the server's reward mode (ads.lua): "test" pays without a confirmed video, "live" doesn't

        /// <summary>Starts LevelPlay after the intro, once we know whether we're online (the player's id goes with rewards).</summary>
        async void StartAds()
        {
            Ads.TestSuite = Beta;
            Ads.Start(ServerLink.MyId, !P.IsVip && !Beta);   // beta: no real banner (the beta strip stays)
            Ads.SetUser(ServerLink.MyId);
            if (ServerLink.Online) { var st = await ServerLink.AdsStatus(); if (st != null && !string.IsNullOrEmpty(st.mode)) adsMode = st.mode; }
        }

        /// <summary>After a finished game: a full-screen ad (not for VIP, and not twice within a minute). In the editor, or if
        /// no ad has loaded on the phone, the beta's "Ad preview" stands in (editor) or nothing shows (phone).</summary>
        void Interstitial(Action next)
        {
            if (P.IsVip || Time.realtimeSinceStartup - lastAfterGameAd < 60) { if (next != null) next(); return; }
            lastAfterGameAd = Time.realtimeSinceStartup;
            // Beta: testers see the preview, never a real ad (real ads are tried from Settings > AD TEST SUITE).
            if (Ads.InterstitialReady && !Beta) { Sfx.Mute(true); Ads.ShowInterstitial(() => { Sfx.Mute(false); if (next != null) next(); }); return; }
            if (!Application.isEditor && !Beta) { if (next != null) next(); return; }
            var shade = Shade("Interstitial", .85f);
            var box = AdBox(shade, "Ad preview", "In the released game a short ad plays here between games.");
            var btnRt = K.Rect(box, "Close"); K.Place(btnRt, .2f, .06f, .8f, .24f);
            StartCoroutine(Countdown(btnRt, 3, "CLOSE", () => { Destroy(shade.gameObject); if (next != null) next(); }));
        }

        /// <summary>A reward video. The reward is given once the server agrees the video was watched (ads.lua).
        /// VIP gets rewards without a video, except picture unlocks (alwaysVideo).</summary>
        void Rewarded(string reward, Action grant, bool alwaysVideo = false)
        {
            { var g = grant; grant = () => { g(); Sfx.IfQuiet("ui_reward"); }; }   // the studio's reward sound (an unlock plays its own)
            if (P.IsVip && !alwaysVideo) { grant(); return; }
            if (Ads.RewardReady && !Beta)
            {
                Sfx.Mute(true);
                Ads.ShowReward(watched =>
                {
                    Sfx.Mute(false);
                    if (!watched) { Toast("Video closed early: no reward"); return; }
                    ClaimReward(reward, grant);
                });
                return;
            }
            // No video loaded: the preview stands in while the server is in test mode (and always in the editor).
            if (!Application.isEditor && adsMode == "live") { Toast(Ads.Started ? "No video ready yet. Try again in a moment." : "Videos need an internet connection"); return; }
            var shade = Shade("Rewarded", .85f);
            var box = AdBox(shade, "Ad preview", "In the released game a short video plays here. For now, just wait. You get: " + reward);
            var bar = K.Rect(box, "Progress"); K.Place(bar, .1f, .3f, .9f, .36f);
            K.Img(bar, "Edge", Theme.Ink); var hole = K.Img(bar, "Hole", Color.black); K.Place(hole.rectTransform, 0, 0, 1, 1, 2);
            var fill = K.Img(hole.transform, "Fill", Theme.Yellow); fill.rectTransform.anchorMax = new Vector2(0, 1);
            var btnRt = K.Rect(box, "Collect"); K.Place(btnRt, .15f, .06f, .85f, .24f);
            StartCoroutine(Watch(fill.rectTransform, btnRt, () => { Destroy(shade.gameObject); ClaimReward(reward, grant); }));
        }

        /// <summary>Asks the server to pay for the video just watched; LevelPlay's word can take a few seconds to arrive.</summary>
        async void ClaimReward(string reward, Action grant)
        {
            if (!ServerLink.Online)
            {
                if (adsMode == "test") grant(); else Toast("Rewards from videos need the game to be online");
                return;
            }
            float until = Time.realtimeSinceStartup + 25;
            bool told = false;
            while (true)
            {
                var r = await ServerLink.AdsClaim(reward);
                if (r != null && r.ok) { if (!string.IsNullOrEmpty(r.mode)) adsMode = r.mode; grant(); return; }
                if (r == null && adsMode == "test") { grant(); return; }   // server unreachable while testing: don't lose the reward
                if (Time.realtimeSinceStartup >= until) { Toast("The video's reward didn't arrive. Try again in a minute."); return; }
                if (!told) { Toast("Collecting your reward..."); told = true; }
                await System.Threading.Tasks.Task.Delay(2000);
            }
        }

        RectTransform AdBox(RectTransform shade, string title, string note)
        {
            var box = K.Rect(shade, "Box"); box.anchorMin = box.anchorMax = new Vector2(.5f, .5f); box.sizeDelta = new Vector2(320, 300);
            var inner = K.Panel(box, Theme.Panel, 8, 3, .7f);
            box.Find("Shadow").GetComponent<Image>().color = Theme.Pow;
            var ad = K.Inked(K.Label(inner, "AD", Theme.Display, 72, Theme.Yellow, TextAnchor.MiddleCenter), 5, Theme.Pow);
            K.Place(ad.rectTransform, 0, .62f, 1, .98f);
            var t = K.Label(inner, title.ToUpperInvariant(), Theme.Display, 22, Theme.Ink, TextAnchor.MiddleCenter, true); K.Place(t.rectTransform, .05f, .5f, .95f, .62f);
            var n = K.Label(inner, note, Theme.Body, 16, Theme.Soft, TextAnchor.UpperCenter, true); K.Place(n.rectTransform, .08f, .37f, .92f, .5f);
            return inner;
        }

        IEnumerator Countdown(RectTransform slot, int seconds, string label, Action onTap)
        {
            for (int s = seconds; s > 0; s--)
            {
                K.Clear(slot);
                var p = K.Panel(K.Rect(slot, "Wait"), Theme.Hex("444444"), 3, 3, .5f);
                K.Label(p, label + " IN " + s, Theme.Display, 20, Theme.Ink, TextAnchor.MiddleCenter);
                yield return new WaitForSeconds(1);
            }
            K.Clear(slot);
            K.TextButton(slot, label + " ×", Theme.News, Theme.Hex("141414"), onTap, 22);
        }

        IEnumerator Watch(RectTransform fill, RectTransform slot, Action onCollect)
        {
            var p = K.Panel(K.Rect(slot, "Wait"), Theme.Hex("444444"), 3, 3, .5f);
            K.Label(p, "WATCHING...", Theme.Display, 20, Theme.Ink, TextAnchor.MiddleCenter);
            for (float t = 0; t < 4; t += Time.deltaTime) { fill.anchorMax = new Vector2(t / 4, 1); yield return null; }
            fill.anchorMax = Vector2.one;
            K.Clear(slot);
            K.TextButton(slot, "Collect reward", Theme.Yellow, Theme.Hex("141414"), onCollect, 22);
        }

        GameObject toast;
        void Toast(string message)
        {
            if (toast != null) { if (Application.isPlaying) Destroy(toast); else DestroyImmediate(toast); }
            var rt = K.Rect(overlay, "Toast");
            rt.anchorMin = new Vector2(.06f, 0); rt.anchorMax = new Vector2(.94f, 0); rt.pivot = new Vector2(.5f, 0);
            rt.sizeDelta = new Vector2(0, 54); rt.anchoredPosition = new Vector2(0, BannerH + NavH + 24 + Screen.safeArea.yMin / Screen.height * 844f);
            var inner = K.Panel(rt, Color.black, 4, 2, .3f);
            rt.Find("Shadow").GetComponent<Image>().color = Theme.Pow;
            rt.Find("Border").GetComponent<Image>().color = Theme.Yellow;
            var t = K.Label(inner, message.ToUpperInvariant(), Theme.Display, 17, Theme.Yellow, TextAnchor.MiddleCenter, true); K.Place(t.rectTransform, 0, 0, 1, 1, 6);
            toast = rt.gameObject;
            var mine = toast;
            StartCoroutine(After(2.4f, () => { if (toast == mine) { Destroy(toast); toast = null; } }));
        }
    }
}
