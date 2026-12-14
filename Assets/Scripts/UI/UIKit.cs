// Think Fuel UI toolkit: builds the comic-style interface from code with Unity's built-in UI (uGUI).
// Layout uses anchors as fractions of the parent, so screens scale to any phone without hand-placed objects.
using UnityEngine;
using UnityEngine.UI;

namespace ThinkFuel.UI
{
    public static class Theme
    {
        public static readonly Color Paper = Hex("0b0b10");
        public static readonly Color Panel = Hex("1c191d");
        public static readonly Color Ink = Hex("efe3c8");      // cream lettering
        public static readonly Color Soft = Hex("aaa4b9");
        public static readonly Color News = Hex("f4efe2");     // light board colour
        public static readonly Color Daily = Hex("b3471c");
        public static readonly Color Cards = Hex("0f7a6a");
        public static readonly Color Puzzles = Hex("23409a");
        public static readonly Color Friends = Hex("8d1d4c");
        public static readonly Color Words = Hex("5b7a1f");
        public static readonly Color Pow = Hex("c8102e");
        public static readonly Color Yellow = Hex("ffcc00");
        public static readonly Color Mustard = Hex("d9a82e");
        public static readonly Color Gold = Hex("f3ad22");
        public static readonly Color Black = Color.black;

        public static Font Display, Body, Symbols;
        /// <summary>Letters and numbers on puzzle boards: Archivo Black, wide and even, easier to read than the condensed
        /// Anton (Mike, Dec 2 2026). Falls back to Display if missing.</summary>
        public static Font Grid;
        public static Texture2D Grunge, HeroM, HeroF, Circle, Bolt, Star, FadeRight, FadeDown, Vignette;

        public static Color Hex(string h)
        {
            Color c; ColorUtility.TryParseHtmlString("#" + h, out c); return c;
        }

        public static void Load()
        {
            Display = Resources.Load<Font>("Fonts/Anton-Regular");
            Body = Resources.Load<Font>("Fonts/BarlowCondensed-SemiBold");
            Grid = Resources.Load<Font>("Fonts/ArchivoBlack-Regular") ?? Display;
            Symbols = Font.CreateDynamicFontFromOSFont(new[] { "Apple Symbols", "Helvetica Neue", "Arial Unicode MS", "Arial" }, 32);
            Grunge = Resources.Load<Texture2D>("Art/grunge");
            HeroM = Resources.Load<Texture2D>("Art/hero-m");
            HeroF = Resources.Load<Texture2D>("Art/hero-f");
            Circle = Shapes.Circle(128);
            Bolt = Shapes.Polygon(96, new[] { new Vector2(.58f, .96f), new Vector2(.17f, .42f), new Vector2(.46f, .42f), new Vector2(.37f, .04f), new Vector2(.83f, .62f), new Vector2(.54f, .62f) });
            Star = Shapes.Star(256, 16, .62f);
            FadeRight = Shapes.Gradient(64, 4, true);
            FadeDown = Shapes.Gradient(4, 64, false);
            Vignette = Shapes.Vignette(64);
        }

        public static Texture2D Hero(string g) { return g == "f" ? HeroF : HeroM; }
        // Square face crop for the account picture: x, y, width, height in texture UV space.
        public static Rect Face(string g) { return g == "f" ? new Rect(.40f, .66f, .36f, .33f) : new Rect(.335f, .58f, .37f, .34f); }
    }

    /// <summary>Procedural textures, so the app needs no extra image files for basic shapes.</summary>
    public static class Shapes
    {
        public static Texture2D Circle(int s)
        {
            var t = New(s, s); float r = s / 2f;
            for (int y = 0; y < s; y++) for (int x = 0; x < s; x++)
                {
                    float d = Mathf.Sqrt((x + .5f - r) * (x + .5f - r) + (y + .5f - r) * (y + .5f - r));
                    t.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01(r - d)));
                }
            t.Apply(); return t;
        }

        public static Texture2D Polygon(int s, Vector2[] pts)
        {
            var t = New(s, s);
            for (int y = 0; y < s; y++) for (int x = 0; x < s; x++)
                {
                    int hits = 0;
                    for (int sy = 0; sy < 2; sy++) for (int sx = 0; sx < 2; sx++)
                            if (Inside(new Vector2((x + .25f + .5f * sx) / s, (y + .25f + .5f * sy) / s), pts)) hits++;
                    t.SetPixel(x, y, new Color(1, 1, 1, hits / 4f));
                }
            t.Apply(); return t;
        }

        static Sprite rounded;
        /// <summary>A white rounded rectangle for sliced Images (cards). Corner size on screen: set pixelsPerUnitMultiplier.</summary>
        public static Sprite Rounded()
        {
            if (rounded != null) return rounded;
            const int s = 64, r = 20;
            var t = New(s, s);
            for (int y = 0; y < s; y++) for (int x = 0; x < s; x++)
                {
                    float cx = Mathf.Clamp(x + .5f, r, s - r), cy = Mathf.Clamp(y + .5f, r, s - r);
                    float d = Vector2.Distance(new Vector2(x + .5f, y + .5f), new Vector2(cx, cy));
                    t.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01(r - d + .5f)));
                }
            t.Apply();
            rounded = Sprite.Create(t, new Rect(0, 0, s, s), new Vector2(.5f, .5f), 100, 0, SpriteMeshType.FullRect, new Vector4(r, r, r, r));
            return rounded;
        }

        static Texture2D lattice;
        /// <summary>A repeating diamond lattice for card backs (white lines on clear; tint it).</summary>
        public static Texture2D Lattice()
        {
            if (lattice != null) return lattice;
            const int s = 32;
            var t = New(s, s); t.wrapMode = TextureWrapMode.Repeat;
            for (int y = 0; y < s; y++) for (int x = 0; x < s; x++)
                {
                    float a = Mathf.Min(Mathf.Abs(x - y), Mathf.Abs(x + y - s), Mathf.Abs(x + y - 2 * s), Mathf.Abs(x + y));
                    float dot = Vector2.Distance(new Vector2(x, y), new Vector2(s / 2f, 0)) < 3 || Vector2.Distance(new Vector2(x, y), new Vector2(s / 2f, s)) < 3 ? 1 : 0;
                    t.SetPixel(x, y, new Color(1, 1, 1, Mathf.Max(Mathf.Clamp01(1.6f - a), dot * .8f)));
                }
            t.Apply();
            return lattice;
        }

        public static Texture2D Star(int s, int spikes, float inner)
        {
            var pts = new Vector2[spikes * 2];
            for (int k = 0; k < pts.Length; k++)
            {
                float a = k * Mathf.PI / spikes, rr = (k % 2 == 0 ? .5f : .5f * inner) * (1 - .06f * ((k * 37) % 3));
                pts[k] = new Vector2(.5f + rr * Mathf.Cos(a), .5f + rr * Mathf.Sin(a));
            }
            return Polygon(s, pts);
        }

        /// <summary>Paper-coloured fade from transparent to opaque, used to blend the hero art into the page.</summary>
        public static Texture2D Gradient(int w, int h, bool horizontal)
        {
            var t = New(w, h); t.wrapMode = TextureWrapMode.Clamp;
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
                {
                    float f = horizontal ? x / (float)(w - 1) : 1 - y / (float)(h - 1);
                    var c = Theme.Paper; c.a = Mathf.SmoothStep(0, 1, f); t.SetPixel(x, y, c);
                }
            t.Apply(); return t;
        }

        /// <summary>White with alpha rising toward the edges; tinted black it darkens a panel's rim.</summary>
        public static Texture2D Vignette(int s)
        {
            var t = New(s, s);
            for (int y = 0; y < s; y++) for (int x = 0; x < s; x++)
                {
                    float ex = Mathf.Min(x, s - 1 - x) / (s * .5f), ey = Mathf.Min(y, s - 1 - y) / (s * .5f);
                    float e = Mathf.Min(ex, ey);
                    t.SetPixel(x, y, new Color(1, 1, 1, Mathf.Pow(1 - Mathf.Clamp01(e * 2.2f), 2.2f)));
                }
            t.Apply(); return t;
        }

        static Texture2D New(int w, int h)
        {
            var t = new Texture2D(w, h, TextureFormat.RGBA32, false);
            t.wrapMode = TextureWrapMode.Clamp; t.filterMode = FilterMode.Bilinear; return t;
        }

        static bool Inside(Vector2 p, Vector2[] poly)
        {
            bool c = false;
            for (int i = 0, j = poly.Length - 1; i < poly.Length; j = i++)
                if (((poly[i].y > p.y) != (poly[j].y > p.y)) && (p.x < (poly[j].x - poly[i].x) * (p.y - poly[i].y) / (poly[j].y - poly[i].y) + poly[i].x)) c = !c;
            return c;
        }
    }

    /// <summary>Small helpers for building UI from code.</summary>
    public static class K
    {
        public static RectTransform Rect(Transform parent, string name)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform; Stretch(rt); return rt;
        }

        /// <summary>Places a rect using fractions of its parent (0..1), plus optional pixel padding.</summary>
        public static RectTransform Place(RectTransform rt, float x0, float y0, float x1, float y1, float pad = 0)
        {
            rt.anchorMin = new Vector2(x0, y0); rt.anchorMax = new Vector2(x1, y1);
            rt.offsetMin = new Vector2(pad, pad); rt.offsetMax = new Vector2(-pad, -pad); return rt;
        }

        public static RectTransform Stretch(RectTransform rt) { return Place(rt, 0, 0, 1, 1); }

        /// <summary>Fixed-height strip along the top or bottom of the parent.</summary>
        public static RectTransform Strip(RectTransform rt, bool top, float height, float offset = 0)
        {
            rt.anchorMin = new Vector2(0, top ? 1 : 0); rt.anchorMax = new Vector2(1, top ? 1 : 0);
            rt.pivot = new Vector2(.5f, top ? 1 : 0);
            rt.sizeDelta = new Vector2(0, height); rt.anchoredPosition = new Vector2(0, top ? -offset : offset);
            return rt;
        }

        public static Image Img(Transform parent, string name, Color color)
        {
            var rt = Rect(parent, name); var i = rt.gameObject.AddComponent<Image>(); i.color = color; return i;
        }

        public static RawImage Raw(Transform parent, string name, Texture tex, Color? tint = null)
        {
            var rt = Rect(parent, name); var r = rt.gameObject.AddComponent<RawImage>();
            r.texture = tex; r.color = tint ?? Color.white; r.raycastTarget = false; return r;
        }

        public static Text Label(Transform parent, string text, Font font, int size, Color color, TextAnchor align = TextAnchor.MiddleLeft, bool fit = false)
        {
            var rt = Rect(parent, "Text"); var t = rt.gameObject.AddComponent<Text>();
            t.text = text; t.font = font; t.fontSize = size; t.color = color; t.alignment = align;
            t.raycastTarget = false; t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Truncate;
            t.lineSpacing = .95f;
            if (fit) { t.resizeTextForBestFit = true; t.resizeTextMinSize = Mathf.Max(9, size / 3); t.resizeTextMaxSize = size; }
            return t;
        }

        /// <summary>Hard comic drop shadow and outline on text.</summary>
        public static Text Inked(Text t, float shadow = 3, Color? shadowColor = null, bool outline = true)
        {
            if (outline) { var o = t.gameObject.AddComponent<Outline>(); o.effectColor = Color.black; o.effectDistance = new Vector2(1.2f, -1.2f); }
            var s = t.gameObject.AddComponent<Shadow>(); s.effectColor = shadowColor ?? Color.black; s.effectDistance = new Vector2(shadow, -shadow);
            return t;
        }

        public static Button Button(RectTransform rt, System.Action onClick)
        {
            var img = rt.GetComponent<Image>();
            if (img == null) { img = rt.gameObject.AddComponent<Image>(); img.color = new Color(0, 0, 0, 0); }
            var b = rt.gameObject.AddComponent<Button>(); b.targetGraphic = img;
            var cb = b.colors; cb.pressedColor = new Color(.8f, .8f, .8f, 1); cb.highlightedColor = Color.white; cb.selectedColor = Color.white; b.colors = cb;
            b.onClick.AddListener(() => { onClick(); ThinkFuel.UI.Sfx.Tap(); });   // the tap sound, unless the button played its own
            return b;
        }

        /// <summary>A worn comic panel: hard black shadow, black border, colour fill, grunge overlay.
        /// Returns the inner rect to put content in.</summary>
        public static RectTransform Panel(RectTransform rt, Color fill, float shadow = 6, float border = 3, float grunge = .85f)
        {
            var sh = Img(rt, "Shadow", Color.black); sh.raycastTarget = false;
            sh.rectTransform.offsetMin = new Vector2(shadow, -shadow); sh.rectTransform.offsetMax = new Vector2(shadow, -shadow);
            var edge = Img(rt, "Border", Color.black); edge.raycastTarget = false;
            var f = Img(rt, "Fill", fill); f.raycastTarget = false;
            f.rectTransform.offsetMin = new Vector2(border, border); f.rectTransform.offsetMax = new Vector2(-border, -border);
            if (grunge > 0)
            {
                var g = Raw(f.transform, "Grunge", Theme.Grunge, new Color(1, 1, 1, grunge));
                g.uvRect = new UnityEngine.Rect(Random.value * .3f, Random.value * .3f, .7f, .7f);
            }
            var v = Raw(f.transform, "Edges", Theme.Vignette, new Color(0, 0, 0, .75f)); // darkened, worn edges
            return f.rectTransform;
        }

        /// <summary>Text button in the comic style.</summary>
        public static Button TextButton(Transform parent, string label, Color fill, Color textColor, System.Action onClick, int size = 22)
        {
            var rt = Rect(parent, "Btn " + label);
            var inner = Panel(rt, fill, 3, 3, .6f);
            var t = Label(inner, label.ToUpperInvariant(), Theme.Display, size, Readable(fill, textColor), TextAnchor.MiddleCenter, true);
            Place(t.rectTransform, 0, 0, 1, 1, 4);
            var hit = rt.gameObject.AddComponent<Image>(); hit.color = new Color(0, 0, 0, 0);
            if (label == "\u2039") { var go = onClick; onClick = () => { ThinkFuel.UI.Sfx.Play("ui_back"); go(); }; }   // back buttons (the studio's ui_back)
            return Button(rt, onClick);
        }

        /// <summary>Text colour that reads on a fill: if the two are too close in brightness (cream on a light board
        /// colour, say), dark ink on light fills and cream on dark ones.</summary>
        public static Color Readable(Color fill, Color text)
        {
            float lf = Lum(fill), lt = Lum(text);
            float contrast = (Mathf.Max(lf, lt) + .05f) / (Mathf.Min(lf, lt) + .05f);
            if (contrast >= 3.5f) return text;
            return lf > .4f ? Theme.Hex("141414") : Theme.Ink;
        }
        static float Lum(Color c)
        {
            System.Func<float, float> ch = v => v <= .03928f ? v / 12.92f : Mathf.Pow((v + .055f) / 1.055f, 2.4f);
            return .2126f * ch(c.r) + .7152f * ch(c.g) + .0722f * ch(c.b);
        }

        /// <summary>Single-line text box in the comic style (black field, cream text).</summary>
        public static InputField Input(Transform parent, string placeholder, int size = 22)
        {
            var rt = Rect(parent, "Input");
            var edge = Img(rt, "Edge", Theme.Hex("5a5560")); edge.raycastTarget = false;
            var bg = Img(rt, "Field", Color.black); Place(bg.rectTransform, 0, 0, 1, 1, 2);
            var text = Label(bg.transform, "", Theme.Body, size, Theme.Ink, TextAnchor.MiddleLeft);
            text.rectTransform.offsetMin = new Vector2(12, 4); text.rectTransform.offsetMax = new Vector2(-12, -4);
            text.supportRichText = false; text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;   // a short box mustn't hide the text
            var ph = Label(bg.transform, placeholder, Theme.Body, size, Theme.Soft, TextAnchor.MiddleLeft);
            ph.rectTransform.offsetMin = new Vector2(12, 4); ph.rectTransform.offsetMax = new Vector2(-12, -4); ph.fontStyle = FontStyle.Italic;
            ph.verticalOverflow = VerticalWrapMode.Overflow;
            var f = bg.gameObject.AddComponent<InputField>();
            f.textComponent = text; f.placeholder = ph; f.targetGraphic = bg; f.lineType = InputField.LineType.SingleLine;
            return f;
        }

        public static void Clear(Transform t)
        {
            // Edit mode (the self-checks) can only destroy immediately.
            for (int i = t.childCount - 1; i >= 0; i--) { if (Application.isPlaying) Object.Destroy(t.GetChild(i).gameObject); else Object.DestroyImmediate(t.GetChild(i).gameObject); }
        }
    }
}
