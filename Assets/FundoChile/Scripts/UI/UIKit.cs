// Kit para armar la interfaz (UGUI) desde código: paneles redondeados, textos, botones, campos y listas.
// Los textos son de TextMeshPro (nítidos a cualquier tamaño) con las fuentes de UI/Fuentes.cs.
using System;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace FundoChile.UI
{
    public static class UIKit
    {
        public static readonly Color Ink = Paleta.Tinta;
        public static readonly Color Muted = Paleta.Apagado;
        public static readonly Color Cream = Paleta.Crema;
        public static readonly Color Paper = Paleta.Papel;
        public static readonly Color Red = Paleta.Rojo;
        public static readonly Color RedDark = Paleta.RojoOscuro;
        public static readonly Color Blue = Paleta.Azul;
        public static readonly Color BlueDark = Paleta.AzulOscuro;
        public static readonly Color Gold = Paleta.Oro;
        public static readonly Color Line = Paleta.Linea;
        public static readonly Color Green = Paleta.Verde;

        static Sprite round, roundSmall, circle;

        public static Color Hex(string h)
        {
            ColorUtility.TryParseHtmlString(h, out var c);
            return c;
        }

        public static Color Alpha(Color c, float a) => new Color(c.r, c.g, c.b, a);

        // Sprite redondeado de 9 cortes generado en código.
        static Sprite MakeRound(int size, int radius)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float cx = Mathf.Clamp(x + 0.5f, radius, size - radius);
                    float cy = Mathf.Clamp(y + 0.5f, radius, size - radius);
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(cx, cy));
                    float a = Mathf.Clamp01(radius - d + 0.5f);
                    tex.SetPixel(x, y, new Color(1, 1, 1, a));
                }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100, 0, SpriteMeshType.FullRect, new Vector4(radius, radius, radius, radius));
        }

        public static Sprite Round => round ? round : (round = MakeRound(64, 22));
        public static Sprite RoundSmall => roundSmall ? roundSmall : (roundSmall = MakeRound(32, 10));
        public static Sprite Circle => circle ? circle : (circle = MakeRound(64, 32));

        // ---------- papel ----------
        // Las superficies crema (ventanas, cartas, tarjetas, paneles) llevan una textura de papel muy suave:
        // un grano fino que oscurece apenas un 2-3 %. El grano va dentro del mismo sprite redondeado y la
        // imagen se dibuja en modo Tiled, así el grano no se estira en las ventanas grandes. El ruido se repite
        // cada PaperPeriod píxeles (también en los bordes y esquinas), por eso los mosaicos no muestran costuras.
        const int PaperPeriod = 128;
        static Sprite paperRound, paperSmall;

        public static Sprite PaperRound => paperRound ? paperRound : (paperRound = MakePaper(22));
        public static Sprite PaperRoundSmall => paperSmall ? paperSmall : (paperSmall = MakePaper(10));

        static float PaperHash(int x, int y)
        {
            unchecked
            {
                uint h = (uint)(x * 374761393 + y * 668265263);
                h = (h ^ (h >> 13)) * 1274126177;
                return ((h ^ (h >> 16)) & 0xffff) / 65535f;
            }
        }

        // Ruido de valor que se repite cada PaperPeriod píxeles (celdas de 'cell' píxeles).
        static float PaperNoise(int x, int y, int cell)
        {
            int n = PaperPeriod / cell;
            float fx = (float)x / cell, fy = (float)y / cell;
            int x0 = Mathf.FloorToInt(fx), y0 = Mathf.FloorToInt(fy);
            float tx = fx - x0, ty = fy - y0;
            tx = tx * tx * (3 - 2 * tx);
            ty = ty * ty * (3 - 2 * ty);
            int ax = ((x0 % n) + n) % n, ay = ((y0 % n) + n) % n, bx = (ax + 1) % n, by = (ay + 1) % n;
            float a = Mathf.Lerp(PaperHash(ax, ay + cell * 7919), PaperHash(bx, ay + cell * 7919), tx);
            float b = Mathf.Lerp(PaperHash(ax, by + cell * 7919), PaperHash(bx, by + cell * 7919), tx);
            return Mathf.Lerp(a, b, ty);
        }

        static Sprite MakePaper(int radius)
        {
            int size = PaperPeriod + radius * 2;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, name = "papel" };
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    // posición dentro del período: el centro del sprite empieza en 0
                    int u = ((x - radius) % PaperPeriod + PaperPeriod) % PaperPeriod;
                    int v = ((y - radius) % PaperPeriod + PaperPeriod) % PaperPeriod;
                    float grain = 0.016f * PaperNoise(u, v, 8) + 0.014f * PaperNoise(u, v, 4) + 0.022f * PaperHash(u, v);
                    float g = 1f - grain;
                    float cx = Mathf.Clamp(x + 0.5f, radius, size - radius);
                    float cy = Mathf.Clamp(y + 0.5f, radius, size - radius);
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(cx, cy));
                    float a = Mathf.Clamp01(radius - d + 0.5f);
                    px[y * size + x] = new Color(g, g, g, a);
                }
            tex.SetPixels32(px);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100, 0, SpriteMeshType.FullRect, new Vector4(radius, radius, radius, radius));
        }

        // ---------- marco fino ----------
        // Solo el borde de un rectángulo redondeado (2 px), para el filete interior de las cartas.
        static Sprite frame;

        public static Sprite FrameSprite => frame ? frame : (frame = MakeFrame(48, 14, 2f));

        static Sprite MakeFrame(int size, int radius, float thickness)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, name = "marco" };
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float cx = Mathf.Clamp(x + 0.5f, radius, size - radius);
                    float cy = Mathf.Clamp(y + 0.5f, radius, size - radius);
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(cx, cy));
                    float a = Mathf.Clamp01(radius - d + 0.5f) - Mathf.Clamp01(radius - thickness - d + 0.5f);
                    tex.SetPixel(x, y, new Color(1, 1, 1, a));
                }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100, 0, SpriteMeshType.FullRect, new Vector4(radius, radius, radius, radius));
        }

        // Filete de color a 'inset' píxeles del borde de su padre.
        public static Image FrameLine(Transform parent, Color color, float inset)
        {
            var img = Panel(parent, color, "filete", FrameSprite);
            img.raycastTarget = false;
            Stretch(img.rectTransform, inset, inset, inset, inset);
            return img;
        }

        // Ícono de casilla (el mismo círculo con dibujo blanco del tablero), del tamaño pedido y centrado.
        public static RawImage Icon(Transform parent, string icon, float size)
        {
            var img = new GameObject("icono " + icon, typeof(RectTransform)).AddComponent<RawImage>();
            img.transform.SetParent(parent, false);
            img.texture = FundoChile.View.TileIcons.Texture(icon);
            img.raycastTarget = false;
            Place(img.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(size, size));
            return img;
        }

        // Muestra una foto recortada al centro para llenar un recuadro de w x h sin deformarse.
        public static RawImage PhotoFill(Transform parent, Texture2D tex, float w, float h)
        {
            var img = new GameObject("foto", typeof(RectTransform)).AddComponent<RawImage>();
            img.transform.SetParent(parent, false);
            img.texture = tex;
            float target = w / h, a = tex.width / (float)tex.height;
            img.uvRect = a > target ? new Rect((1 - target / a) / 2, 0, target / a, 1) : new Rect(0, (1 - a / target) / 2, 1, a / target);
            img.raycastTarget = false;
            return img;
        }

        // Igual que Panel, pero con textura de papel. Para las superficies crema y de papel.
        public static Image PaperPanel(Transform parent, Color color, string name = "papel", Sprite sprite = null, bool shadow = false)
        {
            var img = Panel(parent, color, name, sprite == RoundSmall ? PaperRoundSmall : PaperRound, shadow);
            img.type = Image.Type.Tiled;
            return img;
        }

        public static RectTransform Rect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        public static RectTransform Stretch(RectTransform r, float l = 0, float t = 0, float rt = 0, float b = 0)
        {
            r.anchorMin = Vector2.zero;
            r.anchorMax = Vector2.one;
            r.offsetMin = new Vector2(l, b);
            r.offsetMax = new Vector2(-rt, -t);
            return r;
        }

        public static RectTransform Place(RectTransform r, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            r.anchorMin = r.anchorMax = anchor;
            r.pivot = pivot;
            r.anchoredPosition = pos;
            r.sizeDelta = size;
            return r;
        }

        public static Image Panel(Transform parent, Color color, string name = "panel", Sprite sprite = null, bool shadow = false)
        {
            var r = Rect(name, parent);
            var img = r.gameObject.AddComponent<Image>();
            img.sprite = sprite ?? Round;
            img.type = Image.Type.Sliced;
            img.color = color;
            if (shadow)
            {
                var sh = r.gameObject.AddComponent<Shadow>();
                sh.effectColor = new Color(0, 0, 0, 0.25f);
                sh.effectDistance = new Vector2(0, -4);
            }
            return img;
        }

        // Texto en Nunito: normal, negrita (Bold) o cursiva (Italic). Acepta <b>, <i>, <color> y <size>.
        public static TextMeshProUGUI Label(Transform parent, string text, int size = 20, Color? color = null, TextAnchor align = TextAnchor.MiddleLeft, FontStyle style = FontStyle.Normal, string name = "texto")
        {
            var r = Rect(name, parent);
            var t = r.gameObject.AddComponent<TextMeshProUGUI>();
            bool bold = style == FontStyle.Bold || style == FontStyle.BoldAndItalic;
            var f = bold ? Fuentes.TextoGrueso : style == FontStyle.Italic ? Fuentes.TextoCursiva : Fuentes.Texto;
            if (f != null) t.font = f;
            if (style == FontStyle.BoldAndItalic) t.fontStyle = FontStyles.Italic;
            t.text = text;
            t.fontSize = size;
            t.color = color ?? Ink;
            t.alignment = Align(align);
            t.textWrappingMode = TextWrappingModes.Normal;
            t.overflowMode = TextOverflowModes.Overflow;
            t.richText = true;
            t.raycastTarget = false;
            return t;
        }

        // Título en Fredoka (FUNDO CHILE, botones, encabezados de ventanas y cartas).
        public static TextMeshProUGUI Title(Transform parent, string text, int size, Color? color = null, TextAnchor align = TextAnchor.MiddleLeft, bool heavy = false, string name = "titulo")
        {
            var t = Label(parent, text, size, color, align, FontStyle.Normal, name);
            var f = heavy ? Fuentes.TituloGrueso : Fuentes.Titulo;
            if (f != null) t.font = f;
            return t;
        }

        public static TextAlignmentOptions Align(TextAnchor a)
        {
            switch (a)
            {
                case TextAnchor.UpperLeft: return TextAlignmentOptions.TopLeft;
                case TextAnchor.UpperCenter: return TextAlignmentOptions.Top;
                case TextAnchor.UpperRight: return TextAlignmentOptions.TopRight;
                case TextAnchor.MiddleCenter: return TextAlignmentOptions.Center;
                case TextAnchor.MiddleRight: return TextAlignmentOptions.Right;
                case TextAnchor.LowerLeft: return TextAlignmentOptions.BottomLeft;
                case TextAnchor.LowerCenter: return TextAlignmentOptions.Bottom;
                case TextAnchor.LowerRight: return TextAlignmentOptions.BottomRight;
                default: return TextAlignmentOptions.Left;
            }
        }

        // Sombra suave detrás de un texto: una copia oscura un poco corrida. (El componente Shadow no
        // funciona con TextMeshPro, y la sombra del shader se pierde en el build si ningún material la usa.)
        public static TextMeshProUGUI TextShadow(TextMeshProUGUI t, Color color, Vector2 offset)
        {
            var copy = UnityEngine.Object.Instantiate(t, t.transform.parent);
            copy.name = t.name + " sombra";
            copy.transform.SetSiblingIndex(t.transform.GetSiblingIndex());
            copy.color = color;
            copy.rectTransform.anchoredPosition += offset;
            return copy;
        }

        public enum Style { Primary, Secondary, Ghost, Blue, Danger, Gold }

        public static Button Button(Transform parent, string text, UnityAction onClick, Style style = Style.Secondary, int size = 20, string name = "boton")
        {
            Color bg, fg, pressed;
            switch (style)
            {
                case Style.Primary: bg = Red; fg = Color.white; pressed = RedDark; break;
                case Style.Blue: bg = Blue; fg = Color.white; pressed = BlueDark; break;
                case Style.Gold: bg = Gold; fg = Ink; pressed = Paleta.OroOscuro; break;
                case Style.Danger: bg = Paleta.AvisoFondo; fg = RedDark; pressed = Paleta.AvisoPresionado; break;
                case Style.Ghost: bg = Alpha(Color.white, 0.0f); fg = Ink; pressed = Alpha(Ink, 0.08f); break;
                default: bg = Paleta.Arena; fg = Ink; pressed = Paleta.ArenaPresionada; break;
            }
            var img = Panel(parent, Color.white, name, RoundSmall);
            var b = img.gameObject.AddComponent<Button>();
            var cb = b.colors;
            cb.normalColor = bg;
            cb.highlightedColor = Color.Lerp(bg, Color.white, 0.12f);
            cb.pressedColor = pressed;
            cb.selectedColor = bg;
            cb.disabledColor = Alpha(bg, 0.4f);
            cb.fadeDuration = 0.08f;
            b.colors = cb;
            b.targetGraphic = img;
            if (style == Style.Primary || style == Style.Blue || style == Style.Gold)
            {
                var sh = img.gameObject.AddComponent<Shadow>();
                sh.effectColor = Alpha(Color.black, 0.3f);
                sh.effectDistance = new Vector2(0, -3);
            }
            var t = Title(img.transform, text, size, fg, TextAnchor.MiddleCenter);
            t.textWrappingMode = TextWrappingModes.NoWrap;
            Stretch(t.rectTransform, 8, 2, 8, 2);
            if (onClick != null) b.onClick.AddListener(onClick);
            return b;
        }

        public static void SetButtonText(Button b, string text)
        {
            var t = b.GetComponentInChildren<TMP_Text>();
            if (t) t.text = text;
        }

        public static TMP_InputField Input(Transform parent, string placeholder, int size = 20, int limit = 0)
        {
            var img = Panel(parent, Color.white, "campo", RoundSmall);
            // se arma apagado: TMP_InputField se prepara al activarse y necesita sus partes ya puestas
            img.gameObject.SetActive(false);
            var outline = img.gameObject.AddComponent<Outline>();
            outline.effectColor = Line;
            outline.effectDistance = new Vector2(1, -1);
            var area = Rect("area", img.transform);
            Stretch(area, 12, 4, 12, 4);
            area.gameObject.AddComponent<RectMask2D>();
            var ph = Label(area, placeholder, size, Alpha(Muted, 0.8f), TextAnchor.MiddleLeft, FontStyle.Italic, "pista");
            Stretch(ph.rectTransform);
            ph.textWrappingMode = TextWrappingModes.NoWrap;
            var text = Label(area, "", size, Ink);
            Stretch(text.rectTransform);
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.richText = false;
            var field = img.gameObject.AddComponent<TMP_InputField>();
            field.textViewport = area;
            field.textComponent = text;
            field.placeholder = ph;
            field.richText = false;
            field.caretWidth = 2;
            field.characterLimit = limit;
            field.targetGraphic = img;
            field.caretColor = Ink;
            field.customCaretColor = true;
            field.selectionColor = Alpha(Blue, 0.25f);
            img.gameObject.SetActive(true);
            return field;
        }

        // Barra para elegir un valor de 0 a 1 (volumen): riel RielBarra, relleno azul y manija azul con sombra de botón.
        public static Slider Slider(Transform parent, float value, UnityAction<float> onChange, string name = "barra")
        {
            const float knob = 28, rail = 12;
            var root = Rect(name, parent);
            var track = Panel(root, Paleta.RielBarra, "riel", Circle);
            track.pixelsPerUnitMultiplier = 64f / rail; // puntas redondas: el círculo de 64 px queda del alto del riel
            Place(track.rectTransform, new Vector2(0, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(0, rail));
            track.rectTransform.anchorMax = new Vector2(1, 0.5f);
            var fillArea = Rect("relleno", root);
            Place(fillArea, new Vector2(0, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(0, rail));
            fillArea.anchorMax = new Vector2(1, 0.5f);
            var fill = Panel(fillArea, Blue, "azul", Circle);
            fill.pixelsPerUnitMultiplier = 64f / rail;
            fill.rectTransform.sizeDelta = Vector2.zero;
            // la manija recorre el riel sin salirse: su área queda media manija adentro de cada lado
            var handleArea = Rect("recorrido", root);
            Place(handleArea, new Vector2(0, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(-knob, knob));
            handleArea.anchorMax = new Vector2(1, 0.5f);
            var handle = Panel(handleArea, Color.white, "manija", Circle); // el azul lo pone el tinte del Slider
            handle.rectTransform.sizeDelta = new Vector2(knob, 0);
            var sh = handle.gameObject.AddComponent<Shadow>();
            sh.effectColor = Alpha(Color.black, 0.3f);
            sh.effectDistance = new Vector2(0, -3);

            var s = root.gameObject.AddComponent<Slider>();
            s.fillRect = fill.rectTransform;
            s.handleRect = handle.rectTransform;
            s.targetGraphic = handle;
            s.direction = UnityEngine.UI.Slider.Direction.LeftToRight;
            var cb = s.colors;
            cb.normalColor = Blue;
            cb.highlightedColor = Color.Lerp(Blue, Color.white, 0.12f); // mismo aclarado que los botones
            cb.pressedColor = BlueDark;
            cb.selectedColor = Blue;
            cb.disabledColor = Alpha(Blue, 0.4f);
            cb.fadeDuration = 0.08f;
            s.colors = cb;
            s.minValue = 0;
            s.maxValue = 1;
            s.SetValueWithoutNotify(value);
            if (onChange != null) s.onValueChanged.AddListener(onChange);
            return s;
        }

        // Selector de una lista corta: flecha, el valor elegido sobre una nota de papel, flecha.
        // Devuelve el texto del valor para cambiarlo desde afuera.
        public static TextMeshProUGUI Selector(Transform parent, UnityAction prev, UnityAction next, int size = 18)
        {
            var row = Rect("selector", parent);
            HStack(row, 6, 0);
            var back = Button(row, "<", prev, Style.Secondary, 22);
            back.GetComponentInChildren<TMP_Text>().richText = false;
            Size(back, 44, 44, 44, 44);
            var note = Panel(row, Paper, "valor", RoundSmall);
            Size(note, 44, 44, 120, 200, 1);
            var value = Label(note.transform, "", size, Ink, TextAnchor.MiddleCenter, FontStyle.Bold);
            Stretch(value.rectTransform, 8, 0, 8, 0);
            var fwd = Button(row, ">", next, Style.Secondary, 22);
            fwd.GetComponentInChildren<TMP_Text>().richText = false;
            Size(fwd, 44, 44, 44, 44);
            return value;
        }

        public static LayoutElement Size(Component c,float minH = -1, float prefH = -1, float minW = -1, float prefW = -1, float flexW = -1, float flexH = -1)
        {
            var le = c.TryGetComponent(out LayoutElement found) ? found : c.gameObject.AddComponent<LayoutElement>();
            if (minH >= 0) le.minHeight = minH;
            if (prefH >= 0) le.preferredHeight = prefH;
            if (minW >= 0) le.minWidth = minW;
            if (prefW >= 0) le.preferredWidth = prefW;
            if (flexW >= 0) le.flexibleWidth = flexW;
            if (flexH >= 0) le.flexibleHeight = flexH;
            return le;
        }

        public static VerticalLayoutGroup VStack(Component c, float spacing = 8, int pad = 0, bool expandW = true, TextAnchor align = TextAnchor.UpperLeft)
        {
            var v = c.gameObject.AddComponent<VerticalLayoutGroup>();
            v.spacing = spacing;
            v.padding = new RectOffset(pad, pad, pad, pad);
            v.childControlWidth = true;
            v.childControlHeight = true;
            v.childForceExpandWidth = expandW;
            v.childForceExpandHeight = false;
            v.childAlignment = align;
            return v;
        }

        public static HorizontalLayoutGroup HStack(Component c, float spacing = 8, int pad = 0, TextAnchor align = TextAnchor.MiddleLeft, bool expandW = false)
        {
            var h = c.gameObject.AddComponent<HorizontalLayoutGroup>();
            h.spacing = spacing;
            h.padding = new RectOffset(pad, pad, pad, pad);
            h.childControlWidth = true;
            h.childControlHeight = true;
            h.childForceExpandWidth = expandW;
            h.childForceExpandHeight = false;
            h.childAlignment = align;
            return h;
        }

        public static RectTransform Row(Transform parent, float spacing = 8, float height = 44, TextAnchor align = TextAnchor.MiddleLeft)
        {
            var r = Rect("fila", parent);
            HStack(r, spacing, 0, align);
            Size(r, height, height);
            return r;
        }

        public static void Fit(Component c, bool vertical = true, bool horizontal = false)
        {
            var f = c.gameObject.AddComponent<ContentSizeFitter>();
            f.verticalFit = vertical ? ContentSizeFitter.FitMode.PreferredSize : ContentSizeFitter.FitMode.Unconstrained;
            f.horizontalFit = horizontal ? ContentSizeFitter.FitMode.PreferredSize : ContentSizeFitter.FitMode.Unconstrained;
        }

        // Lista con scroll. Devuelve el contenedor donde se agregan los elementos.
        public static RectTransform Scroll(Transform parent, out ScrollRect scroll, bool horizontal = false)
        {
            var view = Rect("scroll", parent);
            var img = view.gameObject.AddComponent<Image>();
            img.color = new Color(0, 0, 0, 0.001f);
            view.gameObject.AddComponent<RectMask2D>();
            scroll = view.gameObject.AddComponent<ScrollRect>();
            scroll.horizontal = horizontal;
            scroll.vertical = !horizontal;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 30;
            var content = Rect("contenido", view);
            if (horizontal)
            {
                content.anchorMin = new Vector2(0, 0);
                content.anchorMax = new Vector2(0, 1);
                content.pivot = new Vector2(0, 0.5f);
                content.offsetMin = content.offsetMax = Vector2.zero;
                HStack(content, 8, 4);
                Fit(content, false, true);
            }
            else
            {
                content.anchorMin = new Vector2(0, 1);
                content.anchorMax = new Vector2(1, 1);
                content.pivot = new Vector2(0.5f, 1);
                content.offsetMin = content.offsetMax = Vector2.zero;
                VStack(content, 4, 0);
                Fit(content, true, false);
            }
            scroll.content = content;
            scroll.viewport = view;
            return content;
        }

        public static void Clear(Transform t)
        {
            for (int i = t.childCount - 1; i >= 0; i--)
            {
                var c = t.GetChild(i).gameObject;
                c.SetActive(false);
                UnityEngine.Object.Destroy(c);
            }
        }

        public static Image Dot(Transform parent, Color c, float size)
        {
            var img = Panel(parent, c, "punto", Circle);
            img.type = Image.Type.Simple;
            Size(img, size, size, size, size);
            return img;
        }

        // Bloquea los clics al mundo 3D detrás de un panel.
        public static void BlockRaycasts(Image img) => img.raycastTarget = true;

        public static Canvas MakeCanvas(string name, int order)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var c = go.AddComponent<Canvas>();
            c.renderMode = RenderMode.ScreenSpaceOverlay;
            c.sortingOrder = order;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.6f;
            go.AddComponent<GraphicRaycaster>();
            return c;
        }

        public static void EnsureEventSystem()
        {
            if (UnityEngine.Object.FindAnyObjectByType<EventSystem>() != null) return;
            var es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
            es.AddComponent<StandaloneInputModule>();
        }
    }

    // Cartelito con un texto que aparece al pasar el mouse por encima.
    public class Tooltip : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        public string Text;
        GameObject tip;

        public void OnPointerEnter(PointerEventData e)
        {
            if (tip == null)
            {
                var bg = UIKit.Panel(transform, new Color(0.08f, 0.12f, 0.22f, 0.95f), "cartel", UIKit.RoundSmall);
                tip = bg.gameObject;
                tip.AddComponent<LayoutElement>().ignoreLayout = true;
                var c = tip.AddComponent<Canvas>();
                c.overrideSorting = true;
                c.sortingOrder = 200;
                var rt = bg.rectTransform;
                rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1);
                rt.pivot = new Vector2(0.5f, 0);
                rt.anchoredPosition = new Vector2(0, 6);
                rt.sizeDelta = new Vector2(Mathf.Max(90, Text.Length * 11 + 24), 32);
                var t = UIKit.Label(tip.transform, Text, 17, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
                t.raycastTarget = false;
                bg.raycastTarget = false;
                UIKit.Stretch(t.rectTransform);
            }
            tip.SetActive(true);
        }

        public void OnPointerExit(PointerEventData e)
        {
            if (tip != null) tip.SetActive(false);
        }

        void OnDisable()
        {
            if (tip != null) tip.SetActive(false);
        }
    }
}
