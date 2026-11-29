// Account picture: tap the round picture in the account menu to open "Select account picture".
// The player can pick a photo from their library (NativeGallery plugin, Assets/Plugins/NativeGallery)
// or go back to their hero's face. The photo is cropped square, shrunk to 256 x 256 and kept on the
// phone only (Application.persistentDataPath/avatar.png); it is never sent to the server.
using System;
using System.IO;
using UnityEngine;
using UnityEngine.UI;

namespace ThinkFuel.UI
{
    public partial class App
    {
        const int PhotoSize = 256;
        static string PhotoPath { get { return Path.Combine(Application.persistentDataPath, "avatar.png"); } }
        Texture2D photo;
        bool photoLoaded;
        GameObject pictureDialog;

        /// <summary>The player's own photo, or null to use the hero's face.</summary>
        Texture2D Photo()
        {
            if (photoLoaded) return photo;
            photoLoaded = true;
            try
            {
                if (File.Exists(PhotoPath))
                {
                    var t = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                    if (t.LoadImage(File.ReadAllBytes(PhotoPath))) photo = t; else Destroy(t);
                }
            }
            catch (Exception e) { Debug.LogWarning("[Think Fuel] Couldn't load the account picture: " + e.Message); }
            return photo;
        }

        void OpenPictureDialog()
        {
            CloseMenu();
            if (pictureDialog != null) Destroy(pictureDialog);
            var shade = Shade("PictureDialog", .6f); pictureDialog = shade.gameObject;
            K.Button(shade, ClosePictureDialog);

            var box = K.Rect(shade, "Box");
            box.anchorMin = box.anchorMax = new Vector2(.5f, .55f); box.sizeDelta = new Vector2(310, Photo() != null ? 380 : 320);
            box.gameObject.AddComponent<Image>().color = new Color(0, 0, 0, 0);
            K.Button(box, () => { }); // taps inside the box don't close it
            var inner = K.Panel(box, Theme.Panel, 6, 3, .7f);
            box.Find("Shadow").GetComponent<Image>().color = Theme.Pow;

            var title = K.Inked(K.Label(inner, "SELECT ACCOUNT PICTURE", Theme.Display, 24, Theme.Yellow, TextAnchor.MiddleCenter, true), 2);
            K.Strip(title.rectTransform, true, 44, 10); title.rectTransform.offsetMin = new Vector2(12, title.rectTransform.offsetMin.y); title.rectTransform.offsetMax = new Vector2(-12, title.rectTransform.offsetMax.y);

            var preview = K.Rect(inner, "Preview");
            preview.anchorMin = preview.anchorMax = new Vector2(.5f, 1); preview.pivot = new Vector2(.5f, 1);
            preview.sizeDelta = new Vector2(110, 110); preview.anchoredPosition = new Vector2(0, -60);
            Avatar(preview, P.HeroGender, Theme.Yellow);

            var buttons = K.Rect(inner, "Buttons"); buttons.offsetMax = new Vector2(-14, -184); buttons.offsetMin = new Vector2(14, 14);
            var rows = Photo() != null ? new[] { "CHOOSE FROM PHOTOS", "USE MY HERO", "CANCEL" } : new[] { "CHOOSE FROM PHOTOS", "CANCEL" };
            float h = 1f / rows.Length;
            for (int i = 0; i < rows.Length; i++)
            {
                string label = rows[i];
                Action act = label == "CHOOSE FROM PHOTOS" ? (Action)PickPhoto : label == "USE MY HERO" ? (Action)UseHeroPicture : ClosePictureDialog;
                var b = K.TextButton(buttons, label, label == "CHOOSE FROM PHOTOS" ? Theme.Pow : Theme.Panel, Theme.Ink, act, 20);
                K.Place((RectTransform)b.transform, 0, 1 - (i + 1) * h, 1, 1 - i * h); ((RectTransform)b.transform).offsetMin = new Vector2(0, 5); ((RectTransform)b.transform).offsetMax = new Vector2(0, -5);
            }
        }

        void ClosePictureDialog() { if (pictureDialog != null) Destroy(pictureDialog); pictureDialog = null; }

        void PickPhoto()
        {
            ClosePictureDialog();
            NativeGallery.GetImageFromGallery(path =>
            {
                if (string.IsNullOrEmpty(path)) return; // cancelled
                var src = NativeGallery.LoadImageAtPath(path, 1024, false, false);
                if (src == null) { Toast("Couldn't open that photo. Try another one."); return; }
                try
                {
                    var square = CropSquare(src, PhotoSize);
                    File.WriteAllBytes(PhotoPath, square.EncodeToPNG());
                    if (photo != null) Destroy(photo);
                    photo = square; photoLoaded = true;
                    UpdateHud();
                    Toast("Account picture updated");
                }
                catch (Exception e) { Debug.LogWarning("[Think Fuel] Couldn't save the account picture: " + e.Message); Toast("Couldn't save that photo."); }
                finally { Destroy(src); }
            }, "Select account picture");
        }

        void UseHeroPicture()
        {
            ClosePictureDialog();
            try { if (File.Exists(PhotoPath)) File.Delete(PhotoPath); } catch (Exception) { }
            if (photo != null) Destroy(photo);
            photo = null; photoLoaded = true;
            UpdateHud();
            Toast("Account picture: your hero");
        }

        /// <summary>Centre square of the image, scaled to size x size.</summary>
        static Texture2D CropSquare(Texture2D src, int size)
        {
            int s = Mathf.Min(src.width, src.height);
            int x0 = (src.width - s) / 2, y0 = (src.height - s) / 2;
            var outTex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                    px[y * size + x] = src.GetPixelBilinear((x0 + (x + .5f) * s / size) / src.width, (y0 + (y + .5f) * s / size) / src.height);
            outTex.SetPixels32(px); outTex.Apply(false);
            return outTex;
        }
    }
}
