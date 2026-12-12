// Pantalla de presentación que aparece justo después del logo de Unity:
// "A Osito & Seon Production". Aparece, se queda un momento y se desvanece hacia el menú.
// Un clic o cualquier tecla la salta.
using UnityEngine;
using UnityEngine.UI;
using static FundoChile.UI.UIKit;

namespace FundoChile.UI
{
    public class Intro : MonoBehaviour
    {
        const float FadeIn = 0.9f, Hold = 2.0f, FadeOut = 0.8f;

        CanvasGroup group, titleGroup;
        RectTransform title;
        Image line;
        float t, endAt = -1;

        public static bool Playing { get; private set; }

        public static void Show()
        {
            var canvas = MakeCanvas("Presentacion", 100);
            canvas.gameObject.AddComponent<Intro>().Build(canvas);
        }

        void Build(Canvas canvas)
        {
            Playing = true;
            group = canvas.gameObject.AddComponent<CanvasGroup>();
            group.alpha = 1;
            var root = (RectTransform)canvas.transform;

            var bg = Panel(root, Hex("#0b1730"), "fondo", null);
            bg.sprite = null;
            Stretch(bg.rectTransform);
            // un brillo suave al centro
            var glow = Panel(root, new Color(0.2f, 0.32f, 0.6f, 0.35f), "brillo", Circle);
            glow.type = Image.Type.Simple;
            Place(glow.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1500, 1000));

            title = Rect("titulo", root);
            titleGroup = title.gameObject.AddComponent<CanvasGroup>();
            Place(title, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1400, 400));

            var a = Label(title, "A", 34, new Color(1, 1, 1, 0.7f), TextAnchor.MiddleCenter, FontStyle.Italic);
            Place(a.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 118), new Vector2(400, 50));

            var names = Label(title, "OSITO <color=#e8a317>&</color> SEON", 112, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
            Place(names.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 20), new Vector2(1400, 140));
            var sh = names.gameObject.AddComponent<Shadow>();
            sh.effectColor = new Color(0, 0, 0, 0.5f);
            sh.effectDistance = new Vector2(0, -5);

            line = Panel(title, Hex("#d52b1e"), "linea", null);
            line.sprite = null;
            Place(line.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -62), new Vector2(0, 4));

            var prod = Label(title, "P R O D U C T I O N", 30, new Color(1, 1, 1, 0.85f), TextAnchor.MiddleCenter, FontStyle.Bold);
            Place(prod.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -108), new Vector2(900, 50));

            var skip = Label(root, "clic o cualquier tecla para saltar", 18, new Color(1, 1, 1, 0.35f), TextAnchor.LowerRight);
            Place(skip.rectTransform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-30, 24), new Vector2(600, 30));

            // bloquea los clics al menú mientras se ve
            bg.raycastTarget = true;
            Apply();
        }

        void Update()
        {
            t += Mathf.Min(Time.unscaledDeltaTime, 1f / 30f); // los primeros cuadros tras cargar son lentos: no deben comerse la intro
            if (endAt < 0 && t > 0.3f && (UnityEngine.Input.anyKeyDown || UnityEngine.Input.GetMouseButtonDown(0))) endAt = t;
            if (endAt < 0 && t >= FadeIn + Hold) endAt = t;
            Apply();
            if (endAt >= 0 && t >= endAt + FadeOut)
            {
                Playing = false;
                Destroy(gameObject);
            }
        }

        void Apply()
        {
            // el texto aparece desde abajo y un poco más chico; la línea roja se abre desde el centro
            float pin = Mathf.Clamp01(t / FadeIn);
            float e = 1 - Mathf.Pow(1 - pin, 3);
            title.localScale = Vector3.one * Mathf.Lerp(0.92f, 1f, e) * (1 + Mathf.Clamp01((t - FadeIn) / Hold) * 0.03f);
            title.anchoredPosition = new Vector2(0, Mathf.Lerp(-30, 0, e));
            titleGroup.alpha = e;
            float lw = Mathf.Clamp01((t - FadeIn * 0.5f) / 0.8f);
            line.rectTransform.sizeDelta = new Vector2(Mathf.Lerp(0, 620, 1 - Mathf.Pow(1 - lw, 3)), 4);
            group.alpha = endAt < 0 ? 1 : 1 - Mathf.Clamp01((t - endAt) / FadeOut);
        }
    }
}
