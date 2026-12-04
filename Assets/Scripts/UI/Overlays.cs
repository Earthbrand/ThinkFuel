// Think Fuel overlays: comic sound-effect bursts, ad placeholders and toasts.
// The ad screens are placeholders: swap Interstitial() and Rewarded() for your ad SDK's calls later.
using System;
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

        /// <summary>Full-screen ad placeholder, shown after each finished game. Close appears after 3 seconds.</summary>
        void Interstitial(Action next)
        {
            if (P.IsVip) { if (next != null) next(); return; }   // VIP: no ads
            var shade = Shade("Interstitial", .85f);
            var box = AdBox(shade, Beta ? "Ad preview" : "Full-screen ad slot", Beta ? "In the finished game a short ad plays here between games. Beta testers just see this preview." : "Shows after each finished game. Real ads load here through mediation.");
            var btnRt = K.Rect(box, "Close"); K.Place(btnRt, .2f, .06f, .8f, .24f);
            StartCoroutine(Countdown(btnRt, 3, "CLOSE", () => { Destroy(shade.gameObject); if (next != null) next(); }));
        }

        /// <summary>Rewarded video placeholder: "watch" for 4 seconds, then collect the reward.</summary>
        void Rewarded(string reward, Action grant)
        {
            if (P.IsVip) { grant(); return; }   // VIP: the reward without the ad
            var shade = Shade("Rewarded", .85f);
            var box = AdBox(shade, Beta ? "Ad preview" : "Rewarded video slot", (Beta ? "In the finished game you watch a short video for this. For now, just wait. You get: " : "Watching to unlock: ") + reward);
            var bar = K.Rect(box, "Progress"); K.Place(bar, .1f, .3f, .9f, .36f);
            K.Img(bar, "Edge", Theme.Ink); var hole = K.Img(bar, "Hole", Color.black); K.Place(hole.rectTransform, 0, 0, 1, 1, 2);
            var fill = K.Img(hole.transform, "Fill", Theme.Yellow); fill.rectTransform.anchorMax = new Vector2(0, 1);
            var btnRt = K.Rect(box, "Collect"); K.Place(btnRt, .15f, .06f, .85f, .24f);
            StartCoroutine(Watch(fill.rectTransform, btnRt, () => { Destroy(shade.gameObject); grant(); }));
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
