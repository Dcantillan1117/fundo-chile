// Pantalla de presentación que aparece justo después del logo de Unity:
// "A Osito & Seon Production". Fondo casi negro, letra serif espaciada, un resplandor tenue
// y motas doradas que flotan. Aparece lento, se queda un momento y el texto se apaga; después el
// negro se aclara mientras la cámara baja desde el cielo hasta el tablero y al final entra el menú.
// Un clic o cualquier tecla la salta (la salida se acelera; un segundo clic la acelera más).
//
// Todo se anima solo con transparencia (nada se escala) para que el texto se vea nítido,
// y el resplandor y la línea usan texturas generadas en alta resolución con un poco de ruido
// para que los degradados no se vean a escalones.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using static FundoChile.UI.UIKit;

namespace FundoChile.UI
{
    public class Intro : MonoBehaviour
    {
        const float Delay = 0.35f, FadeIn = 1.6f, Hold = 2.3f;
        // salida, contada desde que termina (o se salta): el texto se apaga, queda negro un instante,
        // el negro se aclara mientras la cámara baja desde el cielo y al final entra el menú
        const float TextOut = 0.7f, BlackUntil = 0.9f, CamTime = 2.6f, Reveal = 1.5f, MenuAt = 2.5f, MenuIn = 0.7f;

        static readonly Color Paper = Hex("#ece6da");
        static readonly Color Muted = new Color(0.78f, 0.75f, 0.68f, 1f);
        static readonly Color Ember = Hex("#c9a14a");
        // el "&" va en cursiva: su parte de arriba queda un poco a la derecha de su centro
        const float AmpLean = 6f;

        CanvasGroup titleGroup, subGroup, skipGroup, menuGroup;
        Image bg, glow, line;
        readonly List<Mote> motes = new List<Mote>();
        float t, endAt = -1, speed = 1;
        bool camStarted;
        View.CameraRig cam;
        RectTransform menu;

        public static bool Playing { get; private set; }

        struct Mote
        {
            public RectTransform rect;
            public Image img;
            public Vector2 start;
            public float speed, sway, phase, alpha;
        }

        // cam: la cámara que baja al terminar. menu: la pantalla que entra al final (puede ser null).
        public static void Show(View.CameraRig cam, RectTransform menu)
        {
            var canvas = MakeCanvas("Presentacion", 100);
            canvas.pixelPerfect = true;
            var intro = canvas.gameObject.AddComponent<Intro>();
            intro.cam = cam;
            intro.menu = menu;
            intro.Build(canvas);
        }

        // Letra serif del sistema (Windows trae Palatino Linotype); si no está, la de siempre.
        static Font serif;
        static Font Serif
        {
            get
            {
                if (serif) return serif;
                try { serif = UnityEngine.Font.CreateDynamicFontFromOSFont(new[] { "Palatino Linotype", "Book Antiqua", "Georgia", "Times New Roman" }, 64); }
                catch { serif = null; }
                if (!serif) serif = UIKit.Font;
                return serif;
            }
        }

        void Build(Canvas canvas)
        {
            Playing = true;
            var root = (RectTransform)canvas.transform;
            if (cam) cam.HoldIntro();
            if (menu)
            {
                // TryGetComponent y no "??": en el editor GetComponent devuelve un null falso que "??" no detecta
                if (!menu.TryGetComponent(out menuGroup)) menuGroup = menu.gameObject.AddComponent<CanvasGroup>();
                menuGroup.alpha = 0;
            }

            bg = Panel(root, Hex("#050608"), "fondo", null);
            bg.sprite = null;
            bg.type = Image.Type.Simple;
            Stretch(bg.rectTransform);
            bg.raycastTarget = true; // bloquea los clics al menú mientras se ve

            // resplandor cálido muy tenue detrás del título
            glow = Panel(root, new Color(0.62f, 0.47f, 0.27f, 0f), "resplandor", Radial(512, 2.2f));
            glow.type = Image.Type.Simple;
            Place(glow.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 10), new Vector2(1700, 900));

            // motas de polvo dorado que suben lento
            var dot = Radial(64, 1.6f);
            var rnd = new System.Random(7);
            for (int i = 0; i < 38; i++)
            {
                var img = Panel(root, Ember, "mota", dot);
                img.type = Image.Type.Simple;
                float s = 2f + (float)rnd.NextDouble() * 5f;
                var m = new Mote
                {
                    rect = img.rectTransform,
                    img = img,
                    start = new Vector2((float)rnd.NextDouble() * 1920f - 960f, (float)rnd.NextDouble() * 1080f - 540f),
                    speed = 8f + (float)rnd.NextDouble() * 22f,
                    sway = 6f + (float)rnd.NextDouble() * 18f,
                    phase = (float)rnd.NextDouble() * 6.28f,
                    alpha = 0.06f + (float)rnd.NextDouble() * 0.22f,
                };
                Place(m.rect, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), m.start, new Vector2(s, s) * 3f);
                motes.Add(m);
            }

            // título
            var title = Rect("titulo", root);
            titleGroup = title.gameObject.AddComponent<CanvasGroup>();
            Place(title, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1600, 400));

            var a = Tracked(title, new Vector2(0, 112), 0.35f,
                new Seg("A", 30, Alpha(Muted, 0.75f), FontStyle.Italic));
            a.name = "a";

            var names = Tracked(title, new Vector2(0, 22), 0.16f,
                new Seg("OSITO", 104, Paper, FontStyle.Normal),
                new Seg(" ", 104, Paper, FontStyle.Normal),
                new Seg("&", 118, Ember, FontStyle.Italic),
                new Seg(" ", 104, Paper, FontStyle.Normal),
                new Seg("SEON", 104, Paper, FontStyle.Normal));

            // la "A" va justo encima del "&" (que no queda al centro: OSITO es más ancho que SEON)
            foreach (var letter in names.GetComponentsInChildren<Text>())
                if (letter.text == "&")
                    a.anchoredPosition = new Vector2(names.anchoredPosition.x + letter.rectTransform.anchoredPosition.x + AmpLean, a.anchoredPosition.y);

            // subtítulo y línea aparecen un poco después
            var sub = Rect("subtitulo", root);
            subGroup = sub.gameObject.AddComponent<CanvasGroup>();
            Place(sub, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1600, 400));

            line = Panel(sub, Alpha(Ember, 0.85f), "linea", FadedLine(512));
            line.type = Image.Type.Simple;
            Place(line.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -50), new Vector2(0, 2));

            Tracked(sub, new Vector2(0, -96), 0.62f,
                new Seg("PRODUCTION", 24, Alpha(Muted, 0.8f), FontStyle.Normal));

            var skipRect = Rect("saltar", root);
            skipGroup = skipRect.gameObject.AddComponent<CanvasGroup>();
            Place(skipRect, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-36, 28), new Vector2(600, 30));
            var skip = Label(skipRect, "clic o cualquier tecla para saltar", 15, new Color(1, 1, 1, 0.3f), TextAnchor.LowerRight);
            Stretch(skip.rectTransform);

            Apply();
        }

        readonly struct Seg
        {
            public readonly string text;
            public readonly int size;
            public readonly Color color;
            public readonly FontStyle style;
            public Seg(string text, int size, Color color, FontStyle style) { this.text = text; this.size = size; this.color = color; this.style = style; }
        }

        // Texto con espaciado entre letras: cada letra va por separado, centrada en "pos".
        // tracking es una fracción del tamaño de la letra.
        RectTransform Tracked(Transform parent, Vector2 pos, float tracking, params Seg[] segs)
        {
            var row = Rect("fila", parent);
            Place(row, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, new Vector2(10, 10));

            var letters = new List<(Text txt, float w, float gap)>();
            float total = 0;
            foreach (var s in segs)
                foreach (char ch in s.text)
                {
                    var txt = Label(row, ch.ToString(), s.size, s.color, TextAnchor.MiddleCenter, s.style, "letra");
                    txt.font = Serif;
                    txt.horizontalOverflow = HorizontalWrapMode.Overflow;
                    float w = ch == ' ' ? s.size * 0.28f : txt.preferredWidth;
                    float gap = s.size * tracking;
                    letters.Add((txt, w, gap));
                    total += w + gap;
                }
            if (letters.Count > 0) total -= letters[letters.Count - 1].gap;

            float x = -total / 2f;
            foreach (var (txt, w, gap) in letters)
            {
                Place(txt.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(Mathf.Round(x + w / 2f), 0), new Vector2(w + 40, txt.fontSize * 1.6f));
                x += w + gap;
            }
            return row;
        }

        // Degradado radial suave (blanco con alfa) con un poco de ruido para que no haga escalones.
        static Sprite Radial(int size, float falloff)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color32[size * size];
            var rnd = new System.Random(size);
            float c = (size - 1) / 2f;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float d = Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c)) / c;
                    float a = Mathf.Pow(Mathf.Clamp01(1 - d), falloff);
                    a = Mathf.SmoothStep(0, 1, a);
                    float noise = ((float)rnd.NextDouble() - 0.5f) / 255f * 2f;
                    px[y * size + x] = new Color(1, 1, 1, Mathf.Clamp01(a + noise));
                }
            tex.SetPixels32(px);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100);
        }

        // Línea horizontal que se desvanece hacia las puntas.
        static Sprite FadedLine(int width)
        {
            var tex = new Texture2D(width, 1, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            for (int x = 0; x < width; x++)
            {
                float u = Mathf.Abs(x / (width - 1f) * 2f - 1f);
                tex.SetPixel(x, 0, new Color(1, 1, 1, Mathf.SmoothStep(0, 1, 1 - u)));
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, width, 1), new Vector2(0.5f, 0.5f), 100);
        }

        static float Ease(float x) { x = Mathf.Clamp01(x); return x * x * (3 - 2 * x); }

        void Update()
        {
            t += Mathf.Min(Time.unscaledDeltaTime, 1f / 30f); // los primeros cuadros tras cargar son lentos: no deben comerse la intro
            bool pressed = UnityEngine.Input.anyKeyDown || UnityEngine.Input.GetMouseButtonDown(0);
            if (endAt < 0 && t > 0.3f && pressed) { endAt = t; speed = 1.8f; } // saltada: la misma salida, más rápida
            else if (endAt >= 0 && pressed) speed = 4f;                          // otro clic: casi al tiro
            if (endAt < 0 && t >= Delay + FadeIn + Hold) endAt = t;
            Apply();
            if (endAt >= 0 && Out() >= MenuAt + MenuIn) Finish();
        }

        // segundos de salida transcurridos (acelerados si se saltó)
        float outT;
        float Out() => outT;

        void Finish()
        {
            if (menuGroup) menuGroup.alpha = 1;
            if (menu) menu.anchoredPosition = Vector2.zero;
            if (cam && !camStarted) cam.PlayIntro(0.1f);
            Playing = false;
            Destroy(gameObject);
        }

        void Apply()
        {
            if (endAt >= 0) outT += Mathf.Min(Time.unscaledDeltaTime, 1f / 30f) * speed;
            float u = endAt >= 0 ? outT : 0;
            float content = 1 - Ease(u / TextOut);

            float tin = t - Delay;
            titleGroup.alpha = Ease(tin / FadeIn) * content;
            subGroup.alpha = Ease((tin - 0.7f) / 1.2f) * content;
            skipGroup.alpha = Ease((t - 1.4f) / 0.8f) * content;

            // el negro se aclara mientras la cámara baja
            if (endAt >= 0 && u >= BlackUntil && !camStarted)
            {
                camStarted = true;
                if (cam) cam.PlayIntro(CamTime / speed);
            }
            var bc = bg.color;
            bc.a = 1 - Ease((u - BlackUntil) / Reveal);
            bg.color = bc;
            bg.raycastTarget = bc.a > 0.5f;

            // el menú entra al final, deslizándose un poco desde la izquierda
            if (menuGroup)
            {
                float m = Ease((u - MenuAt) / MenuIn);
                menuGroup.alpha = m;
                menu.anchoredPosition = new Vector2(Mathf.Lerp(-60, 0, m), 0);
            }

            // la línea se abre desde el centro
            float lw = Ease((tin - 0.5f) / 1.6f);
            line.rectTransform.sizeDelta = new Vector2(Mathf.Lerp(0, 560, lw), 2);

            // resplandor que aparece y respira lento
            float breathe = 1 + 0.12f * Mathf.Sin(t * 1.3f);
            var gc = glow.color;
            gc.a = 0.16f * Ease(tin / 2.2f) * breathe * content;
            glow.color = gc;

            float motesIn = Ease(tin / 2.5f) * content;
            for (int i = 0; i < motes.Count; i++)
            {
                var m = motes[i];
                float y = m.start.y + t * m.speed;
                y = Mathf.Repeat(y + 560f, 1120f) - 560f;
                float x = m.start.x + Mathf.Sin(t * 0.6f + m.phase) * m.sway;
                m.rect.anchoredPosition = new Vector2(x, y);
                float flicker = 0.75f + 0.25f * Mathf.Sin(t * 2.1f + m.phase * 3f);
                var c = m.img.color;
                c.a = m.alpha * flicker * motesIn;
                m.img.color = c;
            }
        }
    }
}
