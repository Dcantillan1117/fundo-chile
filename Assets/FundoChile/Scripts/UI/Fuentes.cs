// Las fuentes del juego (TextMeshPro), en un solo lugar: para cambiar una fuente se cambia aquí.
// Los archivos están en Resources/Fonts & Materials (se generan con el menú Fundo Chile → Crear fuentes TMP).
//   Presentación: Cormorant Garamond · Títulos: Fredoka · Textos: Nunito
using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace FundoChile.UI
{
    public static class Fuentes
    {
        public static TMP_FontAsset Presentacion => Load("CormorantGaramond-Regular SDF");
        public static TMP_FontAsset PresentacionGruesa => Load("CormorantGaramond-SemiBold SDF");
        public static TMP_FontAsset PresentacionCursiva => Load("CormorantGaramond-Italic SDF");

        public static TMP_FontAsset Titulo => Load("Fredoka-SemiBold SDF");
        public static TMP_FontAsset TituloGrueso => Load("Fredoka-Bold SDF");

        public static TMP_FontAsset Texto => Load("Nunito-Regular SDF");
        public static TMP_FontAsset TextoMedio => Load("Nunito-SemiBold SDF");
        public static TMP_FontAsset TextoGrueso => Load("Nunito-Bold SDF");
        public static TMP_FontAsset TextoCursiva => Load("Nunito-Italic SDF");

        static readonly Dictionary<string, TMP_FontAsset> cache = new Dictionary<string, TMP_FontAsset>();

        static TMP_FontAsset Load(string name)
        {
            if (cache.TryGetValue(name, out var f) && f != null) return f;
            f = Resources.Load<TMP_FontAsset>(TMP_Settings.defaultFontAssetPath + name);
            if (f == null) Debug.LogWarning("Fundo Chile: falta la fuente " + name + " (menú Fundo Chile → Crear fuentes TMP)");
            cache[name] = f;
            return f;
        }

        // Texto de TextMeshPro para la interfaz, con lo que usamos siempre.
        public static TextMeshProUGUI Label(Transform parent, string text, TMP_FontAsset font, float size, Color color,
                                            TextAlignmentOptions align = TextAlignmentOptions.Center, string name = "texto")
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var t = go.AddComponent<TextMeshProUGUI>();
            if (font != null) t.font = font;
            t.text = text;
            t.fontSize = size;
            t.color = color;
            t.alignment = align;
            t.raycastTarget = false;
            t.richText = true;
            return t;
        }
    }
}
