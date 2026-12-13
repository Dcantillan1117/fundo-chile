// Figuras de fichas hechas a partir de modelos 3D descargados (Poly Pizza, CC0 / CC-BY; ver CREDITOS-MODELOS.md).
// Los archivos .glb van tal cual en Resources/Fichas/<nombre>.bytes y se leen aquí al iniciar, sin paquetes extra:
// se juntan todas las mallas, cada triángulo toma el color de su material (o de la textura, o del color de
// vértice) y se arma una sola malla con caras planas, una parte por color, con el mismo acabado mate del resto.
// Después se centra sobre la peana y se escala para que quepa: unos 0,6 de alto y no más ancha que la peana.
using System;
using System.Collections.Generic;
using System.Text;
using Newtonsoft.Json.Linq;
using UnityEngine;
using static FundoChile.View.Kit;

namespace FundoChile.View
{
    public static class ModelToken
    {
        public class Spec
        {
            public string file;
            public float height = 0.6f, maxWidth = 0.5f, yaw;
            public Func<Color, Color> tint; // retoque de colores (por ejemplo, pasar un jote a cóndor)
        }

        class Built { public Mesh mesh; public Color[] colors; }
        static readonly Dictionary<string, Built> cache = new Dictionary<string, Built>();

        // Pone la figura dentro de f (el punto de apoyo sobre la peana). Devuelve false si el archivo no está.
        public static bool Place(Transform f, Spec spec, float gloss)
        {
            if (!cache.TryGetValue(spec.file, out var b))
            {
                var asset = Resources.Load<TextAsset>("Fichas/" + spec.file);
                if (asset == null) return false;
                try { b = Load(asset.bytes, spec); }
                catch (Exception e)
                {
                    Debug.LogWarning("Ficha " + spec.file + ": no se pudo leer el modelo (" + e.Message + ")");
                    return false;
                }
                cache[spec.file] = b;
            }
            var go = new GameObject("modelo " + spec.file);
            go.transform.SetParent(f, false);
            go.AddComponent<MeshFilter>().sharedMesh = b.mesh;
            var r = go.AddComponent<MeshRenderer>();
            var mats = new Material[b.colors.Length];
            for (int k = 0; k < mats.Length; k++) mats[k] = Mat(b.colors[k], gloss);
            r.sharedMaterials = mats;
            return true;
        }

        // ---------- lectura del .glb ----------
        static Built Load(byte[] data, Spec spec)
        {
            if (data.Length < 20 || Encoding.ASCII.GetString(data, 0, 4) != "glTF") throw new Exception("no es un .glb");
            int jsonLen = BitConverter.ToInt32(data, 12);
            var json = JObject.Parse(Encoding.UTF8.GetString(data, 20, jsonLen));
            int binStart = 20 + jsonLen + 8; // salta el encabezado del bloque binario
            var accessors = (JArray)json["accessors"];
            var views = (JArray)json["bufferViews"];
            var materials = json["materials"] as JArray;
            var textures = json["textures"] as JArray;
            var images = json["images"] as JArray;
            var meshes = (JArray)json["meshes"];
            var nodes = json["nodes"] as JArray ?? new JArray();

            var texCache = new Dictionary<int, Texture2D>();
            Texture2D Texture(int texIndex)
            {
                if (texCache.TryGetValue(texIndex, out var t)) return t;
                int img = (int)textures[texIndex]["source"];
                var view = views[(int)images[img]["bufferView"]];
                int off = binStart + ((int?)view["byteOffset"] ?? 0), len = (int)view["byteLength"];
                var bytes = new byte[len];
                Buffer.BlockCopy(data, off, bytes, 0, len);
                t = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                t.LoadImage(bytes);
                texCache[texIndex] = t;
                return t;
            }

            // matrices de cada nodo en el mundo (las mallas con esqueleto se toman tal como vienen)
            var world = new Dictionary<int, Matrix4x4>();
            var scenes = json["scenes"] as JArray;
            var roots = new List<int>();
            if (scenes != null && scenes.Count > 0) foreach (var n in (JArray)scenes[(int?)json["scene"] ?? 0]["nodes"]) roots.Add((int)n);
            else for (int k = 0; k < nodes.Count; k++) roots.Add(k);
            void Walk(int n, Matrix4x4 parent)
            {
                var m = parent * Local(nodes[n]);
                world[n] = m;
                if (nodes[n]["children"] is JArray ch) foreach (var c in ch) Walk((int)c, m);
            }
            foreach (var n in roots) Walk(n, Matrix4x4.identity);

            var tris = new List<(Vector3 a, Vector3 b, Vector3 c, Color col)>();
            foreach (var kv in world)
            {
                var node = nodes[kv.Key];
                if (node["mesh"] == null) continue;
                var m = node["skin"] != null ? SkinBind(data, binStart, json, accessors, views, world, (int)node["skin"]) : kv.Value;
                foreach (JObject prim in (JArray)meshes[(int)node["mesh"]]["primitives"])
                {
                    if (((int?)prim["mode"] ?? 4) != 4) continue;
                    var attrs = (JObject)prim["attributes"];
                    var pos = ReadFloats(data, binStart, accessors, views, (int)attrs["POSITION"]);
                    var uv = attrs["TEXCOORD_0"] != null ? ReadFloats(data, binStart, accessors, views, (int)attrs["TEXCOORD_0"]) : null;
                    var vcol = attrs["COLOR_0"] != null ? ReadFloats(data, binStart, accessors, views, (int)attrs["COLOR_0"]) : null;
                    int vcolN = vcol != null ? Comps((string)accessors[(int)attrs["COLOR_0"]]["type"]) : 0;
                    int count = pos.Length / 3;
                    var idx = prim["indices"] != null ? ReadInts(data, binStart, accessors, views, (int)prim["indices"]) : Seq(count);

                    Color baseCol = Color.white;
                    Texture2D tex = null;
                    if (prim["material"] != null && materials != null)
                    {
                        var pbr = materials[(int)prim["material"]]["pbrMetallicRoughness"];
                        if (pbr?["baseColorFactor"] is JArray f)
                            baseCol = new Color((float)f[0], (float)f[1], (float)f[2]).gamma; // en el .glb viene lineal
                        if (pbr?["baseColorTexture"] != null && uv != null) tex = Texture((int)pbr["baseColorTexture"]["index"]);
                    }

                    for (int k = 0; k + 2 < idx.Length; k += 3)
                    {
                        int i0 = idx[k], i1 = idx[k + 1], i2 = idx[k + 2];
                        Vector3 P(int i) => m.MultiplyPoint3x4(new Vector3(pos[i * 3], pos[i * 3 + 1], pos[i * 3 + 2]));
                        var col = baseCol;
                        if (tex != null)
                        {
                            float u = (uv[i0 * 2] + uv[i1 * 2] + uv[i2 * 2]) / 3f, v = (uv[i0 * 2 + 1] + uv[i1 * 2 + 1] + uv[i2 * 2 + 1]) / 3f;
                            col *= tex.GetPixelBilinear(u, 1 - v); // glTF cuenta la v desde arriba
                        }
                        if (vcol != null)
                        {
                            Color V(int i) => new Color(vcol[i * vcolN], vcol[i * vcolN + 1], vcol[i * vcolN + 2]);
                            col *= ((V(i0) + V(i1) + V(i2)) / 3f).gamma;
                        }
                        col.a = 1;
                        tris.Add((P(i0), P(i1), P(i2), col));
                    }
                }
            }
            foreach (var t in texCache.Values) { if (Application.isPlaying) UnityEngine.Object.Destroy(t); else UnityEngine.Object.DestroyImmediate(t); }
            if (tris.Count == 0) throw new Exception("sin triángulos");
            return BuildMesh(tris, spec);
        }

        // Centra, gira, escala y junta los triángulos por color (redondeado, para que queden pocas partes).
        static Built BuildMesh(List<(Vector3 a, Vector3 b, Vector3 c, Color col)> tris, Spec spec)
        {
            var rot = Quaternion.Euler(0, spec.yaw, 0);
            Vector3 min = Vector3.positiveInfinity, max = Vector3.negativeInfinity;
            foreach (var t in tris)
                foreach (var p in new[] { t.a, t.b, t.c })
                {
                    var q = rot * p;
                    min = Vector3.Min(min, q);
                    max = Vector3.Max(max, q);
                }
            var size = max - min;
            float scale = Mathf.Min(spec.height / Mathf.Max(size.y, 1e-4f), spec.maxWidth / Mathf.Max(Mathf.Max(size.x, size.z), 1e-4f));
            var offset = new Vector3(-(min.x + max.x) / 2, -min.y, -(min.z + max.z) / 2);
            // glTF usa la mano derecha y Unity la izquierda: se refleja la x (y más abajo se invierte el orden)
            Vector3 Fix(Vector3 p) { var q = (rot * p + offset) * scale; q.x = -q.x; return q; }

            var groups = new Dictionary<int, List<int>>();
            var colorOf = new List<Color>();
            var keyToSub = new Dictionary<int, int>();
            var verts = new List<Vector3>();
            var normals = new List<Vector3>();
            foreach (var t in tris)
            {
                var col = spec.tint != null ? spec.tint(t.col) : t.col;
                int key = Q(col.r) << 16 | Q(col.g) << 8 | Q(col.b);
                if (!keyToSub.TryGetValue(key, out int sub))
                {
                    sub = colorOf.Count;
                    keyToSub[key] = sub;
                    colorOf.Add(new Color(Q(col.r) / 24f, Q(col.g) / 24f, Q(col.b) / 24f));
                    groups[sub] = new List<int>();
                }
                Vector3 a = Fix(t.a), b = Fix(t.b), c = Fix(t.c);
                // orden a, c, b: con la x reflejada, así las caras siguen mirando hacia afuera
                var n = Vector3.Cross(c - a, b - a).normalized;
                int i = verts.Count;
                verts.Add(a); verts.Add(c); verts.Add(b);
                normals.Add(n); normals.Add(n); normals.Add(n);
                groups[sub].Add(i); groups[sub].Add(i + 1); groups[sub].Add(i + 2);
            }
            var mesh = new Mesh { name = spec.file, indexFormat = verts.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16 };
            mesh.SetVertices(verts);
            mesh.SetNormals(normals);
            mesh.subMeshCount = colorOf.Count;
            for (int k = 0; k < colorOf.Count; k++) mesh.SetTriangles(groups[k], k);
            mesh.RecalculateBounds();
            return new Built { mesh = mesh, colors = colorOf.ToArray() };
        }

        // Malla con esqueleto: en la pose de reposo cada hueso lleva los vértices al mismo lugar, así que basta
        // con el primero (su matriz en el mundo por su matriz inversa de enlace).
        static Matrix4x4 SkinBind(byte[] data, int binStart, JObject json, JArray accessors, JArray views, Dictionary<int, Matrix4x4> world, int skinIndex)
        {
            var skin = json["skins"][skinIndex];
            int joint = (int)skin["joints"][0];
            var jw = world.TryGetValue(joint, out var w) ? w : Matrix4x4.identity;
            if (skin["inverseBindMatrices"] == null) return jw;
            var f = ReadFloats(data, binStart, accessors, views, (int)skin["inverseBindMatrices"]);
            var ibm = new Matrix4x4();
            for (int k = 0; k < 16; k++) ibm[k % 4, k / 4] = f[k];
            return jw * ibm;
        }

        static int Q(float x) => Mathf.Clamp(Mathf.RoundToInt(x * 24), 0, 24);

        static Matrix4x4 Local(JToken node)
        {
            if (node["matrix"] is JArray mm)
            {
                var m = new Matrix4x4();
                for (int k = 0; k < 16; k++) m[k % 4, k / 4] = (float)mm[k]; // viene por columnas
                return m;
            }
            var t = node["translation"] is JArray tt ? new Vector3((float)tt[0], (float)tt[1], (float)tt[2]) : Vector3.zero;
            var r = node["rotation"] is JArray rr ? new Quaternion((float)rr[0], (float)rr[1], (float)rr[2], (float)rr[3]) : Quaternion.identity;
            var s = node["scale"] is JArray ss ? new Vector3((float)ss[0], (float)ss[1], (float)ss[2]) : Vector3.one;
            return Matrix4x4.TRS(t, r, s);
        }

        static int Comps(string type) => type == "SCALAR" ? 1 : type == "VEC2" ? 2 : type == "VEC3" ? 3 : type == "VEC4" ? 4 : 16;

        static float[] ReadFloats(byte[] data, int binStart, JArray accessors, JArray views, int a)
        {
            var acc = accessors[a];
            int n = (int)acc["count"] * Comps((string)acc["type"]);
            int ctype = (int)acc["componentType"];
            int csize = ctype == 5126 || ctype == 5125 ? 4 : ctype == 5123 || ctype == 5122 ? 2 : 1;
            var view = views[(int)acc["bufferView"]];
            int comps = Comps((string)acc["type"]);
            int stride = (int?)view["byteStride"] ?? comps * csize;
            int start = binStart + ((int?)view["byteOffset"] ?? 0) + ((int?)acc["byteOffset"] ?? 0);
            var o = new float[n];
            for (int e = 0; e < (int)acc["count"]; e++)
                for (int c = 0; c < comps; c++)
                {
                    int p = start + e * stride + c * csize;
                    float v;
                    switch (ctype)
                    {
                        case 5126: v = BitConverter.ToSingle(data, p); break;
                        case 5123: v = BitConverter.ToUInt16(data, p) / 65535f; break;
                        case 5121: v = data[p] / 255f; break;
                        case 5122: v = Mathf.Max(BitConverter.ToInt16(data, p) / 32767f, -1); break;
                        default: v = Mathf.Max((sbyte)data[p] / 127f, -1); break;
                    }
                    o[e * comps + c] = v;
                }
            return o;
        }

        static int[] ReadInts(byte[] data, int binStart, JArray accessors, JArray views, int a)
        {
            var acc = accessors[a];
            int count = (int)acc["count"];
            int ctype = (int)acc["componentType"];
            int csize = ctype == 5125 ? 4 : ctype == 5123 ? 2 : 1;
            var view = views[(int)acc["bufferView"]];
            int stride = (int?)view["byteStride"] ?? csize;
            int start = binStart + ((int?)view["byteOffset"] ?? 0) + ((int?)acc["byteOffset"] ?? 0);
            var o = new int[count];
            for (int e = 0; e < count; e++)
            {
                int p = start + e * stride;
                o[e] = ctype == 5125 ? (int)BitConverter.ToUInt32(data, p) : ctype == 5123 ? BitConverter.ToUInt16(data, p) : data[p];
            }
            return o;
        }

        static int[] Seq(int n)
        {
            var o = new int[n];
            for (int k = 0; k < n; k++) o[k] = k;
            return o;
        }
    }
}
