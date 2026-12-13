// Fuentes de TextMeshPro: importa los recursos esenciales de TMP y crea los Font Assets (SDF) de las
// fuentes del juego, con un atlas fijo que trae todo el español. Desde el editor: menú "Fundo Chile".
// Desde la consola (dos pasos, porque los shaders de TMP tienen que estar importados antes de crear):
//   Unity.exe -batchmode -quit -projectPath . -executeMethod FundoChile.EditorTools.FundoFonts.ImportTmpResources
//   Unity.exe -batchmode -quit -projectPath . -executeMethod FundoChile.EditorTools.FundoFonts.CreateFontAssets
using System.IO;
using System.Linq;
using System.Text;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

namespace FundoChile.EditorTools
{
    public static class FundoFonts
    {
        const string FontsDir = "Assets/FundoChile/Fonts";
        // en Resources/Fonts & Materials: así el juego las carga por nombre y sirven las etiquetas <font="...">
        const string OutParent = "Assets/FundoChile/Resources";
        const string OutDir = OutParent + "/Fonts & Materials";

        // archivo, tamaño del atlas, tamaño de muestreo inicial (baja solo si no cabe todo)
        static readonly (string file, int atlas, int size)[] Fonts =
        {
            ("CormorantGaramond/CormorantGaramond-Regular.ttf", 1024, 96),
            ("CormorantGaramond/CormorantGaramond-SemiBold.ttf", 1024, 96),
            ("CormorantGaramond/CormorantGaramond-Italic.ttf", 1024, 96),
            ("Fredoka/Fredoka-SemiBold.ttf", 1024, 96),
            ("Fredoka/Fredoka-Bold.ttf", 1024, 96),
            ("Nunito/Nunito-Regular.ttf", 512, 64),
            ("Nunito/Nunito-SemiBold.ttf", 512, 64),
            ("Nunito/Nunito-Bold.ttf", 512, 64),
            ("Nunito/Nunito-Italic.ttf", 512, 64),
        };

        // ASCII, Latin-1 (ñ, tildes, ¿, ¡, °...) y la tipografía de siempre: comillas, rayas, puntos suspensivos, €
        static string Charset()
        {
            var sb = new StringBuilder();
            for (int c = 32; c <= 126; c++) sb.Append((char)c);
            for (int c = 160; c <= 255; c++) sb.Append((char)c);
            sb.Append("‘’‚“”„–—…•·€™");
            return sb.ToString();
        }

        [MenuItem("Fundo Chile/Importar recursos de TextMeshPro")]
        public static void ImportTmpResources()
        {
            if (AssetDatabase.IsValidFolder("Assets/TextMesh Pro"))
            {
                Debug.Log("Fundo Chile: los recursos de TextMeshPro ya están importados.");
                return;
            }
            var pkg = UnityEditor.PackageManager.PackageInfo.FindForAssembly(typeof(TMP_FontAsset).Assembly);
            var path = Path.Combine(pkg.resolvedPath, "Package Resources", "TMP Essential Resources.unitypackage");
            AssetDatabase.ImportPackage(path, false);
            AssetDatabase.Refresh();
            Debug.Log("Fundo Chile: recursos de TextMeshPro importados.");
        }

        [MenuItem("Fundo Chile/Crear fuentes TMP")]
        public static void CreateFontAssets()
        {
            if (!AssetDatabase.IsValidFolder("Assets/TextMesh Pro"))
            {
                Debug.LogError("Fundo Chile: primero importa los recursos de TextMeshPro (menú Fundo Chile).");
                if (Application.isBatchMode) EditorApplication.Exit(1);
                return;
            }
            if (!AssetDatabase.IsValidFolder(OutDir)) AssetDatabase.CreateFolder(OutParent, "Fonts & Materials");
            string chars = Charset();
            foreach (var (file, atlas, size) in Fonts)
            {
                var font = AssetDatabase.LoadAssetAtPath<Font>($"{FontsDir}/{file}");
                if (font == null) { Debug.LogError("Fundo Chile: no encontré " + file); continue; }
                string name = Path.GetFileNameWithoutExtension(file) + " SDF";

                // el tamaño de muestreo más grande con el que todo el español cabe en un solo atlas
                TMP_FontAsset fa = null;
                int s = size;
                for (; s >= 16; s -= 4)
                {
                    fa = TMP_FontAsset.CreateFontAsset(font, s, Mathf.Max(4, s / 10), GlyphRenderMode.SDFAA, atlas, atlas, AtlasPopulationMode.Dynamic, false);
                    if (fa.TryAddCharacters(chars, out string missing) || OnlyAbsentGlyphs(font, missing)) break;
                    if (s - 4 < 16) Debug.LogWarning($"Fundo Chile: en {file} faltan: " + string.Join(" ", missing.Select(c => $"U+{(int)c:X4}")));
                    Object.DestroyImmediate(fa);
                    fa = null;
                }
                if (fa == null) { Debug.LogError("Fundo Chile: no cupo " + file); continue; }
                fa.atlasPopulationMode = AtlasPopulationMode.Static; // fijo: no cambia el archivo al jugar
                fa.name = name;
                // shader completo (no el de móviles): permite contorno y sombra en el texto
                var sdf = Shader.Find("TextMeshPro/Distance Field");
                if (sdf != null) fa.material.shader = sdf;
                foreach (var tex in fa.atlasTextures) tex.name = name + " Atlas";
                fa.material.name = name + " Material";

                string path = $"{OutDir}/{name}.asset";
                var existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
                if (existing == null)
                {
                    AssetDatabase.CreateAsset(fa, path);
                    foreach (var tex in fa.atlasTextures) AssetDatabase.AddObjectToAsset(tex, fa);
                    AssetDatabase.AddObjectToAsset(fa.material, fa);
                    EditorUtility.SetDirty(fa);
                }
                else
                {
                    // al regenerar se actualiza el mismo archivo para no cambiar su GUID (y no romper referencias)
                    foreach (var old in AssetDatabase.LoadAllAssetsAtPath(path).Where(o => o != existing))
                    {
                        AssetDatabase.RemoveObjectFromAsset(old);
                        Object.DestroyImmediate(old, true);
                    }
                    EditorUtility.CopySerialized(fa, existing);
                    existing.name = name;
                    foreach (var tex in fa.atlasTextures) AssetDatabase.AddObjectToAsset(tex, existing);
                    AssetDatabase.AddObjectToAsset(fa.material, existing);
                    EditorUtility.SetDirty(existing);
                }
                Debug.Log($"Fundo Chile: {name} -> muestreo {s}, atlas {atlas}x{atlas}, {fa.characterTable.Count} caracteres");
            }
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            LinkWeights();
        }

        // Negrita y cursiva de verdad: <b> e <i> dentro de un texto usan el archivo grueso o cursivo de la
        // misma familia en vez de engrosar o inclinar la letra normal.
        // (regular, negrita, cursiva) — índice 4 de la tabla es peso 400 y el 7 es peso 700
        static readonly (string regular, string bold, string italic)[] Families =
        {
            ("CormorantGaramond-Regular", "CormorantGaramond-SemiBold", "CormorantGaramond-Italic"),
            ("Fredoka-SemiBold", "Fredoka-Bold", null),
            ("Nunito-Regular", "Nunito-Bold", "Nunito-Italic"),
            ("Nunito-SemiBold", "Nunito-Bold", "Nunito-Italic"),
        };

        [MenuItem("Fundo Chile/Enlazar negritas y cursivas")]
        public static void LinkWeights()
        {
            TMP_FontAsset Load(string n) => n == null ? null : AssetDatabase.LoadAssetAtPath<TMP_FontAsset>($"{OutDir}/{n} SDF.asset");
            foreach (var (regular, bold, italic) in Families)
            {
                var fa = Load(regular);
                if (fa == null) { Debug.LogError("Fundo Chile: no encontré " + regular); continue; }
                var table = fa.fontWeightTable;
                table[4].italicTypeface = Load(italic);
                table[7].regularTypeface = Load(bold);
                EditorUtility.SetDirty(fa);
                Debug.Log($"Fundo Chile: {regular} -> negrita {bold}, cursiva {italic ?? "(simulada)"}");
            }
            AssetDatabase.SaveAssets();
        }

        // TryAddCharacters también reporta los caracteres que la fuente simplemente no trae (Cormorant no
        // tiene "µ", por ejemplo): esos no cuentan. Font.HasCharacter no sirve aquí, dice que sí a todo.
        static bool OnlyAbsentGlyphs(Font font, string missing)
        {
            if (string.IsNullOrEmpty(missing)) return true;
            FontEngine.LoadFontFace(font, 32);
            return missing.All(c => !FontEngine.TryGetGlyphIndex(c, out uint glyph) || glyph == 0);
        }
    }
}
