// Íconos planos (2D) para las casillas especiales: puertos, servicios, Fortuna, Cosas de Chile e impuestos.
// Todos tienen la misma forma: un círculo del color de su tipo con el dibujo en blanco adentro, con el mismo
// grosor de trazo. Se dibujan por código con figuras simples (distancias con signo) y la misma textura se usa
// en el tablero (como calcomanía sobre la casilla) y en la interfaz (cartas y tarjetas de propiedad).
using System;
using System.Collections.Generic;
using FundoChile.Core;
using FundoChile.UI;
using UnityEngine;

namespace FundoChile.View
{
    public static class TileIcons
    {
        const int Size = 192;
        const float BadgeRadius = 0.48f;   // círculo de color (la textura mide 1)
        const float GlyphScale = 0.64f;    // tamaño del dibujo blanco dentro del círculo
        static readonly Dictionary<string, Texture2D> textures = new Dictionary<string, Texture2D>();
        static readonly Dictionary<string, Material> mats = new Dictionary<string, Material>();
        static Mesh quad;

        // Qué ícono lleva una casilla (null si no lleva).
        public static string For(SquareInfo sq)
        {
            switch (sq.Type)
            {
                case "port": return "ancla";
                case "utility": return sq.Icon == "luz" ? "ampolleta" : "gota";
                case "card": return sq.Deck == "fortuna" ? "pregunta" : "estrella";
                case "tax": return sq.Name.Contains("TAG") ? "auto" : "monedas";
                default: return null;
            }
        }

        public static Color Tint(string icon)
        {
            switch (icon)
            {
                case "ancla": return Paleta.IconoAncla;
                case "ampolleta": return Paleta.IconoAmpolleta;
                case "gota": return Paleta.IconoGota;
                case "pregunta": return Paleta.Rojo;
                case "estrella": return Paleta.Azul;
                case "auto": return Paleta.IconoAuto;
                default: return Paleta.IconoOtro;
            }
        }

        // Pone el ícono acostado sobre la casilla, centrado en pos (coordenadas locales de la casilla).
        public static GameObject Place(Transform tile, string icon, Vector3 pos, float size)
        {
            var go = new GameObject("icono " + icon);
            go.transform.SetParent(tile, false);
            go.transform.localPosition = pos;
            go.transform.localScale = Vector3.one * size;
            go.AddComponent<MeshFilter>().sharedMesh = Quad();
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = Material(icon);
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            return go;
        }

        // Cuadrado plano de 1x1 mirando hacia arriba, con colores blancos para el shader de sprites.
        static Mesh Quad()
        {
            if (quad) return quad;
            quad = new Mesh { name = "calcomania" };
            quad.vertices = new[] { new Vector3(-0.5f, 0, -0.5f), new Vector3(-0.5f, 0, 0.5f), new Vector3(0.5f, 0, 0.5f), new Vector3(0.5f, 0, -0.5f) };
            quad.uv = new[] { new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 1), new Vector2(1, 0) };
            quad.colors = new[] { Color.white, Color.white, Color.white, Color.white };
            quad.triangles = new[] { 0, 1, 2, 0, 2, 3 };
            quad.RecalculateNormals();
            quad.RecalculateBounds();
            return quad;
        }

        static Material Material(string icon)
        {
            if (mats.TryGetValue(icon, out var m) && m) return m;
            m = new Material(Shader.Find("Sprites/Default")) { mainTexture = Texture(icon), color = Color.white };
            m.renderQueue = 3000;
            mats[icon] = m;
            return m;
        }

        public static Texture2D Texture(string icon)
        {
            if (textures.TryGetValue(icon, out var t) && t) return t;
            Func<Vector2, float> sdf = Shape(icon);
            t = new Texture2D(Size, Size, TextureFormat.RGBA32, true) { name = "icono " + icon, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear, anisoLevel = 4 };
            var px = new Color32[Size * Size];
            float aa = 1.3f / Size;
            var center = new Vector2(0.5f, 0.5f);
            Color tint = Tint(icon);
            for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                {
                    var p = new Vector2((x + 0.5f) / Size, (y + 0.5f) / Size);
                    float badge = Mathf.Clamp01(0.5f - Circle(p, center, BadgeRadius) / aa);
                    var q = (p - center) / GlyphScale + center;
                    float glyph = Mathf.Clamp01(0.5f - sdf(q) * GlyphScale / aa);
                    var c = Color.Lerp(tint, Color.white, glyph);
                    c.a = badge;
                    px[y * Size + x] = c;
                }
            t.SetPixels32(px);
            t.Apply(true);
            textures[icon] = t;
            return t;
        }

        // ---------- figuras (coordenadas 0..1, Y hacia arriba; valor < 0 = adentro) ----------
        static Func<Vector2, float> Shape(string icon)
        {
            switch (icon)
            {
                case "ancla": return Anchor;
                case "ampolleta": return Bulb;
                case "gota": return Drop;
                case "pregunta": return Question;
                case "estrella": return p => Star5(p - new Vector2(0.5f, 0.47f), 0.42f, 0.45f);
                case "auto": return Car;
                default: return Coins;
            }
        }

        const float Stroke = 0.05f; // grosor de los trazos de todos los dibujos

        static float Union(params float[] d) { float m = d[0]; for (int i = 1; i < d.Length; i++) m = Mathf.Min(m, d[i]); return m; }
        static float Cut(float a, float b) => Mathf.Max(a, -b);

        static float SmoothUnion(float a, float b, float k)
        {
            float h = Mathf.Clamp01(0.5f + 0.5f * (b - a) / k);
            return Mathf.Lerp(b, a, h) - k * h * (1 - h);
        }

        static float Circle(Vector2 p, Vector2 c, float r) => (p - c).magnitude - r;

        static float Ring(Vector2 p, Vector2 c, float r, float th) => Mathf.Abs((p - c).magnitude - r) - th;

        static float Seg(Vector2 p, Vector2 a, Vector2 b, float r)
        {
            var pa = p - a;
            var ba = b - a;
            float h = Mathf.Clamp01(Vector2.Dot(pa, ba) / Vector2.Dot(ba, ba));
            return (pa - ba * h).magnitude - r;
        }

        static float RBox(Vector2 p, Vector2 c, Vector2 half, float round)
        {
            var q = new Vector2(Mathf.Abs(p.x - c.x), Mathf.Abs(p.y - c.y)) - half + new Vector2(round, round);
            return new Vector2(Mathf.Max(q.x, 0), Mathf.Max(q.y, 0)).magnitude + Mathf.Min(Mathf.Max(q.x, q.y), 0) - round;
        }

        // Arco de circunferencia entre los ángulos a0 y a1 (grados, sentido antihorario).
        static float Arc(Vector2 p, Vector2 c, float r, float th, float a0, float a1)
        {
            var d = p - c;
            float ang = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
            float rel = Mathf.Repeat(ang - a0, 360);
            if (rel <= Mathf.Repeat(a1 - a0, 360)) return Mathf.Abs(d.magnitude - r) - th;
            var e0 = c + new Vector2(Mathf.Cos(a0 * Mathf.Deg2Rad), Mathf.Sin(a0 * Mathf.Deg2Rad)) * r;
            var e1 = c + new Vector2(Mathf.Cos(a1 * Mathf.Deg2Rad), Mathf.Sin(a1 * Mathf.Deg2Rad)) * r;
            return Mathf.Min((p - e0).magnitude, (p - e1).magnitude) - th;
        }

        static float Triangle(Vector2 p, Vector2 p0, Vector2 p1, Vector2 p2)
        {
            Vector2 e0 = p1 - p0, e1 = p2 - p1, e2 = p0 - p2;
            Vector2 v0 = p - p0, v1 = p - p1, v2 = p - p2;
            Vector2 pq0 = v0 - e0 * Mathf.Clamp01(Vector2.Dot(v0, e0) / Vector2.Dot(e0, e0));
            Vector2 pq1 = v1 - e1 * Mathf.Clamp01(Vector2.Dot(v1, e1) / Vector2.Dot(e1, e1));
            Vector2 pq2 = v2 - e2 * Mathf.Clamp01(Vector2.Dot(v2, e2) / Vector2.Dot(e2, e2));
            float s = Mathf.Sign(e0.x * e2.y - e0.y * e2.x);
            var d0 = new Vector2(Vector2.Dot(pq0, pq0), s * (v0.x * e0.y - v0.y * e0.x));
            var d1 = new Vector2(Vector2.Dot(pq1, pq1), s * (v1.x * e1.y - v1.y * e1.x));
            var d2 = new Vector2(Vector2.Dot(pq2, pq2), s * (v2.x * e2.y - v2.y * e2.x));
            var d = Vector2.Min(Vector2.Min(d0, d1), d2);
            return -Mathf.Sqrt(d.x) * Mathf.Sign(d.y);
        }

        static float Star5(Vector2 p, float r, float rf)
        {
            var k1 = new Vector2(0.809016994f, -0.587785252f);
            var k2 = new Vector2(-k1.x, k1.y);
            p.x = Mathf.Abs(p.x);
            p -= 2 * Mathf.Max(Vector2.Dot(k1, p), 0) * k1;
            p -= 2 * Mathf.Max(Vector2.Dot(k2, p), 0) * k2;
            p.x = Mathf.Abs(p.x);
            p.y -= r;
            var ba = rf * new Vector2(-k1.y, k1.x) - new Vector2(0, 1);
            float h = Mathf.Clamp(Vector2.Dot(p, ba) / Vector2.Dot(ba, ba), 0, r);
            return (p - ba * h).magnitude * Mathf.Sign(p.y * ba.x - p.x * ba.y);
        }

        static float Anchor(Vector2 p)
        {
            var c = new Vector2(0.5f, 0.45f);
            return Union(
                Ring(p, new Vector2(0.5f, 0.83f), 0.075f, Stroke),
                Seg(p, new Vector2(0.5f, 0.74f), new Vector2(0.5f, 0.16f), Stroke),
                Seg(p, new Vector2(0.33f, 0.63f), new Vector2(0.67f, 0.63f), Stroke),
                Arc(p, c, 0.29f, Stroke, 200, 340),
                Triangle(p, new Vector2(0.15f, 0.42f), new Vector2(0.27f, 0.3f), new Vector2(0.13f, 0.27f)),
                Triangle(p, new Vector2(0.85f, 0.42f), new Vector2(0.87f, 0.27f), new Vector2(0.73f, 0.3f)));
        }

        static float Bulb(Vector2 p)
        {
            float glass = SmoothUnion(Circle(p, new Vector2(0.5f, 0.6f), 0.24f), RBox(p, new Vector2(0.5f, 0.37f), new Vector2(0.11f, 0.08f), 0.03f), 0.06f);
            float filament = Union(Seg(p, new Vector2(0.44f, 0.42f), new Vector2(0.47f, 0.6f), Stroke * 0.5f), Seg(p, new Vector2(0.56f, 0.42f), new Vector2(0.53f, 0.6f), Stroke * 0.5f));
            float base1 = RBox(p, new Vector2(0.5f, 0.24f), new Vector2(0.1f, 0.025f), 0.02f);
            float base2 = RBox(p, new Vector2(0.5f, 0.175f), new Vector2(0.085f, 0.025f), 0.02f);
            float tip = RBox(p, new Vector2(0.5f, 0.12f), new Vector2(0.05f, 0.02f), 0.02f);
            float rays = Union(
                Seg(p, new Vector2(0.5f, 0.92f), new Vector2(0.5f, 0.97f), Stroke * 0.7f),
                Seg(p, new Vector2(0.21f, 0.81f), new Vector2(0.17f, 0.86f), Stroke * 0.7f),
                Seg(p, new Vector2(0.79f, 0.81f), new Vector2(0.83f, 0.86f), Stroke * 0.7f));
            return Union(Cut(glass, filament), base1, base2, tip, rays);
        }

        static float Drop(Vector2 p)
        {
            float body = SmoothUnion(Circle(p, new Vector2(0.5f, 0.36f), 0.24f),
                Triangle(p, new Vector2(0.5f, 0.9f), new Vector2(0.29f, 0.45f), new Vector2(0.71f, 0.45f)), 0.05f);
            float shine = Arc(p, new Vector2(0.5f, 0.36f), 0.14f, Stroke * 0.6f, 195, 255);
            return Cut(body, shine);
        }

        static float Question(Vector2 p)
        {
            var c = new Vector2(0.5f, 0.64f);
            float r = 0.17f;
            var end = c + new Vector2(Mathf.Cos(-50 * Mathf.Deg2Rad), Mathf.Sin(-50 * Mathf.Deg2Rad)) * r;
            return Union(
                Arc(p, c, r, Stroke * 1.2f, -50, 180),
                Seg(p, end, new Vector2(0.5f, 0.43f), Stroke * 1.2f),
                Seg(p, new Vector2(0.5f, 0.43f), new Vector2(0.5f, 0.36f), Stroke * 1.2f),
                Circle(p, new Vector2(0.5f, 0.17f), Stroke * 1.35f));
        }

        static float Coins(Vector2 p)
        {
            float d = 1;
            float[] xs = { 0.5f, 0.47f, 0.53f, 0.49f };
            for (int k = 0; k < 4; k++)
            {
                float y = 0.2f + k * 0.12f;
                float coin = RBox(p, new Vector2(xs[k], y), new Vector2(0.27f, 0.05f), 0.05f);
                d = Mathf.Min(Mathf.Max(d, -RBox(p, new Vector2(xs[k], y), new Vector2(0.3f, 0.075f), 0.07f)), coin);
            }
            // billete de un lado
            float bill = RBox(p, new Vector2(0.78f, 0.72f), new Vector2(0.14f, 0.09f), 0.02f);
            float billHole = Circle(p, new Vector2(0.78f, 0.72f), 0.04f);
            return Union(d, Cut(bill, billHole));
        }

        static float Car(Vector2 p)
        {
            float body = RBox(p, new Vector2(0.5f, 0.42f), new Vector2(0.38f, 0.1f), 0.06f);
            float cabin = RBox(p, new Vector2(0.47f, 0.58f), new Vector2(0.21f, 0.1f), 0.08f);
            float windows = Union(RBox(p, new Vector2(0.38f, 0.59f), new Vector2(0.075f, 0.055f), 0.025f), RBox(p, new Vector2(0.57f, 0.59f), new Vector2(0.075f, 0.055f), 0.025f));
            float wheels = Union(Circle(p, new Vector2(0.29f, 0.3f), 0.095f), Circle(p, new Vector2(0.71f, 0.3f), 0.095f));
            float wheelGap = Union(Ring(p, new Vector2(0.29f, 0.3f), 0.11f, 0.012f), Ring(p, new Vector2(0.71f, 0.3f), 0.11f, 0.012f));
            float shape = Cut(Union(body, cabin), windows);
            return Union(Cut(shape, wheelGap), wheels);
        }
    }
}
