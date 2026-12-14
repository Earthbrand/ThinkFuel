// Sign in with Apple and cloud save.
// A new player starts as a guest tied to this phone. Signing in with Apple ties that account to their Apple ID,
// and from then on their progress is copied to the server (Nakama storage, "save/progress", readable only by them),
// so a new phone or a reinstall gets it back. Uses the Sign in with Apple plugin in Assets/Plugins/AppleAuth (MIT).
// The account can be deleted from the same screen, as Apple requires.
using System;
using System.IO;
using System.Text;
using AppleAuth;
using AppleAuth.Enums;
using AppleAuth.Extensions;
using AppleAuth.Interfaces;
using AppleAuth.Native;
using ThinkFuel.Core;
using ThinkFuel.Online;
using UnityEngine;
using UnityEngine.UI;

namespace ThinkFuel.UI
{
    public partial class App
    {
        IAppleAuthManager apple;
        GameObject dialog;
        bool cloudDirty; float lastCloudSave = -100;
        const float CloudEvery = 20f; // seconds between cloud saves while playing

        // ---------- cloud save ----------
        void MarkCloudDirty() { cloudDirty = true; }

        /// <summary>Called every frame (from Update): runs Apple's callbacks and saves to the cloud now and then.</summary>
        void AccountTick()
        {
            if (apple != null) apple.Update();
            if (cloudDirty && ServerLink.AppleLinked && Time.unscaledTime - lastCloudSave > CloudEvery) FlushCloud();
        }

        void OnApplicationPause(bool paused) { if (paused && cloudDirty && ServerLink.AppleLinked) FlushCloud(); }

        async void FlushCloud()
        {
            cloudDirty = false; lastCloudSave = Time.unscaledTime;
            if (!await ServerLink.SaveCloud(JsonUtility.ToJson(P))) cloudDirty = true;
        }

        // ---------- account screen ----------
        void OpenAccountDialog()
        {
            CloseMenu();
            if (ServerLink.AppleLinked)
                Dialog("YOUR ACCOUNT", "Signed in with Apple. Your progress saves to the cloud, so you can pick up on any iPhone.",
                    new[] { "DELETE ACCOUNT", "CLOSE" }, new Action[] { ConfirmDelete, CloseDialog }, new[] { Theme.Pow, Theme.Panel });
            else
                Dialog("SAVE YOUR PROGRESS", "Sign in with Apple to keep your progress safe and carry it to a new iPhone. We don't ask for your name or email.",
                    new[] { "  SIGN IN WITH APPLE", "DELETE ACCOUNT", "NOT NOW" }, new Action[] { SignInWithApple, ConfirmDelete, CloseDialog },
                    new[] { Color.black, Theme.Pow, Theme.Panel });   // guests can delete their account too (App Store rule)
        }

        void SignInWithApple()
        {
            CloseDialog();
            if (!AppleAuthManager.IsCurrentPlatformSupported) { Toast("Sign in with Apple works on iPhone"); return; }
            if (apple == null) apple = new AppleAuthManager(new PayloadDeserializer());
            apple.LoginWithAppleId(new AppleAuthLoginArgs(LoginOptions.None), credential =>
            {
                var c = credential as IAppleIDCredential;
                if (c == null || c.IdentityToken == null) { Toast("Apple didn't send a sign-in. Try again."); return; }
                AfterApple(Encoding.UTF8.GetString(c.IdentityToken, 0, c.IdentityToken.Length));
            }, error =>
            {
                if (error != null && error.GetAuthorizationErrorCode() == AuthorizationErrorCode.Canceled) return; // they backed out
                Toast("Sign in with Apple didn't work. Try again.");
            });
        }

        async void AfterApple(string token)
        {
            if (!ServerLink.Online && !await ServerLink.Connect(PlayerName())) { Toast(ServerLink.LastError ?? "You're offline"); return; }
            var result = await ServerLink.LinkApple(token);
            if (result == ServerLink.AppleResult.Linked)
            {
                await ServerLink.SaveCloud(JsonUtility.ToJson(P));
                Toast("Signed in. Your progress now saves to the cloud.");
                return;
            }
            if (result == ServerLink.AppleResult.Failed) { Toast(ServerLink.LastError ?? "Couldn't sign in. Try again."); return; }

            // This Apple ID already has an account (another phone, or before a reinstall).
            Dialog("WELCOME BACK", "This Apple ID already has Think Fuel progress. Switch to it? What you've played on this phone without signing in will be replaced.",
                new[] { "SWITCH TO MY ACCOUNT", "CANCEL" }, new Action[] { () => SwitchAccount(token), CloseDialog }, new[] { Theme.Pow, Theme.Panel });
        }

        async void SwitchAccount(string token)
        {
            CloseDialog();
            if (!await ServerLink.SwitchToApple(token)) { Toast(ServerLink.LastError ?? "Couldn't switch accounts. Try again."); return; }
            var json = await ServerLink.LoadCloudSave();
            PlayerProgress cloud = null;
            if (!string.IsNullOrEmpty(json)) { try { cloud = JsonUtility.FromJson<PlayerProgress>(json); } catch (Exception) { cloud = null; } }
            if (cloud != null) { P = cloud; P.RollDay(DateTime.Today); Save(); }
            else FlushCloud();
            UpdateHud();
            if (P.HeroChosen) Show(Home, "home"); else Show(HeroPicker, "");
            Toast("Welcome back" + (string.IsNullOrEmpty(P.PlayerName) ? "!" : ", " + P.PlayerName + "!"));
        }

        void ConfirmDelete()
        {
            Dialog("DELETE ACCOUNT?", "This deletes your account, friends, friend games, league scores and saved progress, on this phone and on our server. It can't be undone.",
                new[] { "DELETE FOREVER", "KEEP MY ACCOUNT" }, new Action[] { DeleteAccount, CloseDialog }, new[] { Theme.Pow, Theme.Panel });
        }

        async void DeleteAccount()
        {
            CloseDialog();
            if (!await ServerLink.DeleteAccount()) { Toast(ServerLink.LastError ?? "Couldn't delete the account. Try again."); return; }
            // Start over on this phone too: progress, picture, then a fresh guest account.
            PlayerPrefs.DeleteKey(SaveKey); PlayerPrefs.Save();
            try { if (File.Exists(PhotoPath)) File.Delete(PhotoPath); } catch (Exception) { }
            if (photo != null) Destroy(photo);
            photo = null; photoLoaded = true;
            P = new PlayerProgress(); P.RollDay(DateTime.Today); Save();
            UpdateHud();
            Show(HeroPicker, "");
            Toast("Your account was deleted.");
            ConnectServer();
        }

        // ---------- shared dialog ----------
        /// <summary>A comic-panel dialog with a title, a message and one button per row.</summary>
        void Dialog(string title, string message, string[] labels, Action[] actions, Color[] fills)
        {
            CloseDialog();
            Sfx.Open();
            var shade = Shade("Dialog", .6f); dialog = shade.gameObject;
            K.Button(shade, CloseDialog);
            var box = K.Rect(shade, "Box");
            float h = 170 + 62 * labels.Length;
            box.anchorMin = box.anchorMax = new Vector2(.5f, .55f); box.sizeDelta = new Vector2(320, h);
            box.gameObject.AddComponent<Image>().color = new Color(0, 0, 0, 0);
            K.Button(box, () => { }); // taps inside the box don't close it
            var inner = K.Panel(box, Theme.Panel, 6, 3, .7f);
            box.Find("Shadow").GetComponent<Image>().color = Theme.Pow;

            var t = K.Inked(K.Label(inner, title, Theme.Display, 26, Theme.Yellow, TextAnchor.MiddleCenter, true), 2);
            K.Strip(t.rectTransform, true, 42, 12);
            var msg = K.Label(inner, message, Theme.Body, 17, Theme.Ink, TextAnchor.UpperCenter, true);
            K.Strip(msg.rectTransform, true, 100, 60);
            msg.rectTransform.offsetMin = new Vector2(16, msg.rectTransform.offsetMin.y); msg.rectTransform.offsetMax = new Vector2(-16, msg.rectTransform.offsetMax.y);

            var rows = K.Rect(inner, "Buttons"); rows.offsetMin = new Vector2(14, 14); rows.offsetMax = new Vector2(-14, -168);
            float step = 1f / labels.Length;
            for (int i = 0; i < labels.Length; i++)
            {
                var a = actions[i];
                var b = K.TextButton(rows, labels[i], fills[i], Theme.Ink, () => a(), 20);
                var rt = (RectTransform)b.transform;
                K.Place(rt, 0, 1 - (i + 1) * step, 1, 1 - i * step); rt.offsetMin = new Vector2(0, 5); rt.offsetMax = new Vector2(0, -5);
            }
        }

        void CloseDialog() { if (dialog != null) { if (Application.isPlaying) Destroy(dialog); else DestroyImmediate(dialog); } dialog = null; }   // edit mode: the self-checks
    }
}
