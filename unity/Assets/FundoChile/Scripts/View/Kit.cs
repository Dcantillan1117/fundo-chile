// Utilidades para construir todo el mundo 3D desde código: materiales, mallas y texto.
using System.Collections.Generic;
using UnityEngine;

namespace FundoChile.View
{
    public static class Kit
    {
        static Shader lit, text3d;
        static readonly Dictionary<string, Material> mats = new Dictionary<string, Material>();
        static Font font;
        static Material textMat;

        public static Shader LitShader => lit ? lit : (lit = Resources.Load<Shader>("Shaders/FundoLit") ?? Shader.Find("Standard"));

        public static Font Font
        {
            get
            {
                if (font == null) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                return font;
            }
        }

        public static Color Hex(string hex)
        {
            ColorUtility.TryParseHtmlString(hex, out var c);
            return c;
        }

        public static Material Mat(Color c, float gloss = 0.15f, Color? emission = null)
        {
            string key = ColorUtility.ToHtmlStringRGBA(c) + gloss + (emission.HasValue ? ColorUtility.ToHtmlStringRGB(emission.Value) : "");
            if (mats.TryGetValue(key, out var m) && m) return m;
            m = new Material(LitShader) { color = c };
            m.SetFloat("_Gloss", gloss);
            if (emission.HasValue) m.SetColor("_Emission", emission.Value);
            mats[key] = m;
            return m;
        }

        public static Material Mat(string hex, float gloss = 0.15f) => Mat(Hex(hex), gloss);

        public static Material TexMat(Texture tex, Color tint)
        {
            var m = new Material(LitShader) { color = tint, mainTexture = tex };
            return m;
        }

        public static GameObject Prim(PrimitiveType type, Transform parent, Vector3 pos, Vector3 scale, Material mat, bool collider = false, string name = null)
        {
            var go = GameObject.CreatePrimitive(type);
            if (name != null) go.name = name;
            if (!collider) Object.Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            return go;
        }

        public static GameObject Box(Transform p, Vector3 pos, Vector3 size, Material m, bool collider = false) => Prim(PrimitiveType.Cube, p, pos, size, m, collider);
        public static GameObject Ball(Transform p, Vector3 pos, Vector3 size, Material m) => Prim(PrimitiveType.Sphere, p, pos, size, m);
        public static GameObject Cyl(Transform p, Vector3 pos, Vector3 size, Material m) => Prim(PrimitiveType.Cylinder, p, pos, size, m);
        public static GameObject Caps(Transform p, Vector3 pos, Vector3 size, Material m) => Prim(PrimitiveType.Capsule, p, pos, size, m);

        public static GameObject MeshObj(string name, Transform parent, Mesh mesh, Material m, Vector3 pos, Vector3 scale)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = m;
            return go;
        }

        static Mesh cone, prism, pyramid;

        // Cono de radio 0.5 y alto 1, con la base en y=0.
        public static Mesh Cone
        {
            get
            {
                if (cone) return cone;
                const int n = 24;
                var v = new List<Vector3>();
                var t = new List<int>();
                for (int i = 0; i < n; i++)
                {
                    float a0 = i * Mathf.PI * 2 / n, a1 = (i + 1) * Mathf.PI * 2 / n;
                    var p0 = new Vector3(Mathf.Cos(a0) * 0.5f, 0, Mathf.Sin(a0) * 0.5f);
                    var p1 = new Vector3(Mathf.Cos(a1) * 0.5f, 0, Mathf.Sin(a1) * 0.5f);
                    int b = v.Count;
                    v.Add(p0); v.Add(new Vector3(0, 1, 0)); v.Add(p1);
                    t.Add(b); t.Add(b + 1); t.Add(b + 2);
                    b = v.Count;
                    v.Add(p0); v.Add(p1); v.Add(Vector3.zero);
                    t.Add(b); t.Add(b + 1); t.Add(b + 2);
                }
                cone = Build("Cono", v, t);
                return cone;
            }
        }

        // Prisma triangular (techo): base 1x1 en y=0, cumbrera a lo largo de X en y=1.
        public static Mesh Prism
        {
            get
            {
                if (prism) return prism;
                var a = new Vector3(-0.5f, 0, -0.5f); var b = new Vector3(0.5f, 0, -0.5f);
                var c = new Vector3(0.5f, 0, 0.5f); var d = new Vector3(-0.5f, 0, 0.5f);
                var e = new Vector3(-0.5f, 1, 0); var f = new Vector3(0.5f, 1, 0);
                var v = new List<Vector3>();
                var t = new List<int>();
                void Tri(Vector3 p, Vector3 q, Vector3 r) { int k = v.Count; v.Add(p); v.Add(q); v.Add(r); t.Add(k); t.Add(k + 1); t.Add(k + 2); }
                void Quad(Vector3 p, Vector3 q, Vector3 r, Vector3 s) { Tri(p, q, r); Tri(p, r, s); }
                Quad(a, e, f, b);      // faldón frontal
                Quad(c, f, e, d);      // faldón trasero
                Tri(a, d, e);          // frontón izquierdo
                Tri(b, f, c);          // frontón derecho
                Quad(a, b, c, d);      // base
                prism = Build("Techo", v, t);
                return prism;
            }
        }

        public static Mesh Pyramid
        {
            get
            {
                if (pyramid) return pyramid;
                var a = new Vector3(-0.5f, 0, -0.5f); var b = new Vector3(0.5f, 0, -0.5f);
                var c = new Vector3(0.5f, 0, 0.5f); var d = new Vector3(-0.5f, 0, 0.5f);
                var top = new Vector3(0, 1, 0);
                var v = new List<Vector3>();
                var t = new List<int>();
                void Tri(Vector3 p, Vector3 q, Vector3 r) { int k = v.Count; v.Add(p); v.Add(q); v.Add(r); t.Add(k); t.Add(k + 1); t.Add(k + 2); }
                Tri(a, top, b); Tri(b, top, c); Tri(c, top, d); Tri(d, top, a); Tri(a, b, c); Tri(a, c, d);
                pyramid = Build("Piramide", v, t);
                return pyramid;
            }
        }

        public static Mesh Build(string name, List<Vector3> v, List<int> t, List<Color> colors = null)
        {
            var m = new Mesh { name = name };
            if (v.Count > 65000) m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            m.SetVertices(v);
            m.SetTriangles(t, 0);
            if (colors != null) m.SetColors(colors);
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }

        public static GameObject ConeObj(Transform p, Vector3 pos, Vector3 scale, Material m) => MeshObj("cono", p, Cone, m, pos, scale);
        public static GameObject RoofObj(Transform p, Vector3 pos, Vector3 scale, Material m) => MeshObj("techo", p, Prism, m, pos, scale);

        // Texto 3D plano, apoyado sobre el tablero y legible desde la cámara.
        public static TextMesh Text3D(Transform parent, string text, Vector3 pos, float size, Color color, TextAnchor anchor = TextAnchor.MiddleCenter, FontStyle style = FontStyle.Normal, float yaw = 0)
        {
            var go = new GameObject("texto");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(90, yaw, 0);
            var tm = go.AddComponent<TextMesh>();
            tm.font = Font;
            tm.fontSize = 64;
            tm.characterSize = size / 64f * 10f;
            tm.anchor = anchor;
            tm.alignment = anchor == TextAnchor.MiddleLeft ? TextAlignment.Left : TextAlignment.Center;
            tm.fontStyle = style;
            tm.color = color;
            tm.text = text;
            var mr = go.GetComponent<MeshRenderer>();
            if (textMat == null)
            {
                var sh = Resources.Load<Shader>("Shaders/FundoText3D");
                textMat = sh ? new Material(sh) : new Material(Font.material);
                textMat.mainTexture = Font.material.mainTexture;
            }
            mr.sharedMaterial = textMat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return tm;
        }

        // Parte un nombre largo en dos líneas para que quepa en la casilla.
        public static string Wrap(string s, int max)
        {
            if (s.Length <= max) return s;
            var words = s.Split(' ');
            var line1 = "";
            int i = 0;
            while (i < words.Length && (line1.Length == 0 || line1.Length + 1 + words[i].Length <= max))
            {
                line1 = line1.Length == 0 ? words[i] : line1 + " " + words[i];
                i++;
            }
            if (i >= words.Length) return line1;
            return line1 + "\n" + string.Join(" ", words, i, words.Length - i);
        }

        public static void NoShadows(GameObject go)
        {
            foreach (var r in go.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
    }
}
