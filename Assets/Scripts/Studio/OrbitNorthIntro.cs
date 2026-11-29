// OrbitNorth studio intro for Unity (copy of C:\Server\studio\intro\unity\OrbitNorthIntro.cs; don't change your copy:
// ask for changes in the Static Frontier project so every app stays the same).
//
// Plays the 5-second OrbitNorth intro full screen at app start, picking the portrait or landscape cut by orientation,
// then calls you back. It ends on pure white: fade your first screen in from white (about 0.45 s) when played == true.
//
// Setup: put orbitnorth_intro_portrait.mp4 and orbitnorth_intro_landscape.mp4 in any Resources folder under
// a folder named OrbitNorth (for example Assets/OrbitNorth/Resources/OrbitNorth/). Turn off Unity's own splash screen
// (Player Settings > Splash Image > Show Splash Screen off, Unity Pro/Plus, or leave it if you can't).
//
// Use:
//     StartCoroutine(OrbitNorth.Studio.OrbitNorthIntro.Play(played => ShowTitle(fadeFromWhite: played)));
//
// Rules built in: silent; the first full viewing can't be skipped, later launches can tap to skip; never waits more than
// a few seconds on a stuck video decoder; letterbox bars in the studio navy.
using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;

namespace OrbitNorth.Studio
{
    public static class OrbitNorthIntro
    {
        public const string Version = "2026-11-28";
        public const string PortraitClip = "OrbitNorth/orbitnorth_intro_portrait";
        public const string LandscapeClip = "OrbitNorth/orbitnorth_intro_landscape";
        public const string SeenKey = "orbitnorth_intro_seen";
        public const float WhiteFadeSeconds = .45f;
        public static readonly Color Navy = new Color32(0, 7, 14, 255);

        static bool IsTall()
        {
            switch (Screen.orientation)
            {
                case ScreenOrientation.Portrait: case ScreenOrientation.PortraitUpsideDown: return true;
                case ScreenOrientation.LandscapeLeft: case ScreenOrientation.LandscapeRight: return false;
            }
            return Screen.height > Screen.width;
        }

        /// <summary>Plays the intro; done(true) if it played to the end (the screen is white), done(false) if skipped or missing.</summary>
        public static IEnumerator Play(Action<bool> done)
        {
            // iOS can report the launch screen's size for the first frames: let it settle
            for (int f = 0; f < 3; f++) yield return null;
            bool tall = IsTall();
            var clip = Resources.Load<VideoClip>(tall ? PortraitClip : LandscapeClip) ?? Resources.Load<VideoClip>(tall ? LandscapeClip : PortraitClip);
            if (clip == null) { Debug.LogWarning("[OrbitNorth] Intro video missing (Resources/OrbitNorth/orbitnorth_intro_*.mp4)"); done?.Invoke(false); yield break; }

            var host = new GameObject("OrbitNorth Intro");
            UnityEngine.Object.DontDestroyOnLoad(host);
            var canvas = host.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 32000;
            host.AddComponent<GraphicRaycaster>();
            var bg = new GameObject("Navy", typeof(RectTransform), typeof(Image));
            bg.transform.SetParent(host.transform, false);
            Fill((RectTransform)bg.transform);
            bg.GetComponent<Image>().color = Navy;

            var rt = new RenderTexture((int)clip.width, (int)clip.height, 0) { name = "OrbitNorthIntro" };
            var vid = new GameObject("Video", typeof(RectTransform), typeof(RawImage), typeof(AspectRatioFitter));
            vid.transform.SetParent(host.transform, false);
            Fill((RectTransform)vid.transform);
            var raw = vid.GetComponent<RawImage>();
            raw.texture = rt; raw.raycastTarget = false; raw.enabled = false;
            var fit = vid.GetComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            fit.aspectRatio = clip.width / (float)clip.height;

            bool skip = false;
            if (PlayerPrefs.GetInt(SeenKey, 0) == 1)
            {
                var b = bg.AddComponent<Button>();
                b.transition = Selectable.Transition.None;
                b.onClick.AddListener(() => skip = true);
            }

            var vp = host.AddComponent<VideoPlayer>();
            vp.playOnAwake = false;
            vp.source = VideoSource.VideoClip;
            vp.clip = clip;
            vp.isLooping = false;
            vp.renderMode = VideoRenderMode.RenderTexture;
            vp.targetTexture = rt;
            vp.audioOutputMode = VideoAudioOutputMode.None;
            vp.skipOnDrop = true;
            vp.waitForFirstFrame = true;
            bool failed = false, finished = false;
            vp.errorReceived += (_, msg) => { failed = true; Debug.LogWarning("[OrbitNorth] Intro video error: " + msg); };
            vp.loopPointReached += _ => finished = true;
            vp.started += _ => raw.enabled = true;

            vp.Prepare();
            float wait = 0f;
            while (!vp.isPrepared && !failed && !skip && wait < 4f) { wait += Time.unscaledDeltaTime; yield return null; }
            bool played = false;
            if (vp.isPrepared && !failed && !skip)
            {
                vp.Play();
                float t = 0f, limit = (float)clip.length + 2f;
                while (!finished && !failed && !skip && t < limit) { t += Time.unscaledDeltaTime; yield return null; }
                played = finished || t >= limit;
            }
            if (finished) { PlayerPrefs.SetInt(SeenKey, 1); PlayerPrefs.Save(); }

            vp.Stop();
            rt.Release();
            UnityEngine.Object.Destroy(rt);
            UnityEngine.Object.Destroy(host);
            done?.Invoke(played && !skip);
        }

        static void Fill(RectTransform r) { r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = r.offsetMax = Vector2.zero; }
    }
}
