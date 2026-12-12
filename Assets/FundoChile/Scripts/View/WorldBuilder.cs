// Fondo del juego: el tablero está sobre una mesa en medio del campo chileno,
// con la cordillera nevada, un volcán humeante, araucarias, álamos, un lago y nubes.
using System.Collections.Generic;
using UnityEngine;
using static FundoChile.View.Kit;

namespace FundoChile.View
{
    public class WorldBuilder : MonoBehaviour
    {
        readonly List<Transform> clouds = new List<Transform>();
        System.Random rnd;

        float R(float a, float b) => a + (float)rnd.NextDouble() * (b - a);

        public void Build()
        {
            rnd = new System.Random(1810);
            SetupSkyAndLight();
            // la mesa la ve la cámara principal; el paisaje lo dibuja la cámara de fondo (ver CameraRig)
            var mesa = new GameObject("Mesa").transform;
            mesa.SetParent(transform, false);
            var t = new GameObject("Paisaje").transform;
            t.SetParent(transform, false);
            Ground(t);
            Table(mesa);
            Mountains(t);
            Volcano(t, new Vector3(-30, 0, 62), 15, 22);
            Lake(t);
            Trees(t);
            Clouds(t);
            Fence(t);
            SetLayer(t, LandscapeLayer);
        }

        public const int LandscapeLayer = 8;

        static void SetLayer(Transform t, int layer)
        {
            t.gameObject.layer = layer;
            foreach (Transform c in t) SetLayer(c, layer);
        }

        void SetupSkyAndLight()
        {
            var sky = Resources.Load<Shader>("Shaders/FundoSky");
            if (sky)
            {
                var m = new Material(sky);
                m.SetVector("_SunDir", new Vector4(0.45f, 0.32f, 0.85f, 0));
                RenderSettings.skybox = m;
            }
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.62f, 0.7f, 0.85f);
            RenderSettings.ambientEquatorColor = new Color(0.62f, 0.58f, 0.5f);
            RenderSettings.ambientGroundColor = new Color(0.3f, 0.3f, 0.25f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(0.86f, 0.8f, 0.72f);
            RenderSettings.fogStartDistance = 45;
            RenderSettings.fogEndDistance = 170;

            var sun = new GameObject("Sol").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1f, 0.93f, 0.82f);
            sun.intensity = 1.15f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.65f;
            sun.shadowBias = 0.03f;
            sun.shadowNormalBias = 0.25f;
            sun.transform.rotation = Quaternion.Euler(52, -35, 0);
            QualitySettings.shadowDistance = 60;
            QualitySettings.shadowCascades = 2;
            QualitySettings.shadowResolution = ShadowResolution.VeryHigh;
            QualitySettings.antiAliasing = 4;
        }

        void Ground(Transform t)
        {
            // terreno con ondulaciones suaves y colores de pasto y tierra
            const int n = 90;
            const float size = 320;
            var v = new List<Vector3>();
            var c = new List<Color>();
            var tri = new List<int>();
            var grass = Hex("#7fa851");
            var dry = Hex("#b7a565");
            var dark = Hex("#5d8a3c");
            for (int z = 0; z <= n; z++)
                for (int x = 0; x <= n; x++)
                {
                    float px = (x / (float)n - 0.5f) * size, pz = (z / (float)n - 0.5f) * size;
                    float dist = Mathf.Sqrt(px * px + pz * pz);
                    float h = (Mathf.PerlinNoise(px * 0.025f + 10, pz * 0.025f + 3) - 0.5f) * 5f * Mathf.Clamp01((dist - 16) / 25);
                    v.Add(new Vector3(px, h - 1.2f, pz));
                    float k = Mathf.PerlinNoise(px * 0.06f, pz * 0.06f);
                    var col = Color.Lerp(dark, grass, k);
                    col = Color.Lerp(col, dry, Mathf.Clamp01(Mathf.PerlinNoise(px * 0.015f + 50, pz * 0.015f) * 1.6f - 0.8f));
                    c.Add(col);
                }
            for (int z = 0; z < n; z++)
                for (int x = 0; x < n; x++)
                {
                    int i = z * (n + 1) + x;
                    tri.Add(i); tri.Add(i + n + 1); tri.Add(i + 1);
                    tri.Add(i + 1); tri.Add(i + n + 1); tri.Add(i + n + 2);
                }
            var mesh = Kit.Build("suelo", v, tri, c);
            MeshObj("Suelo", t, mesh, Mat(Color.white, 0.05f), Vector3.zero, Vector3.one);

            // potreros (franjas de cultivo) cerca de la mesa
            for (int k = 0; k < 7; k++)
            {
                var col = k % 2 == 0 ? Hex("#94b45a") : Hex("#c9b46a");
                var strip = Box(t, new Vector3(-48 + k * 4.2f, -1.05f, -40), new Vector3(4.1f, 0.1f, 22), Mat(col, 0.05f));
                strip.transform.localRotation = Quaternion.Euler(0, 18, 0);
            }
            for (int k = 0; k < 6; k++)
            {
                var col = k % 2 == 0 ? Hex("#6f9a45") : Hex("#88ad55");
                var strip = Box(t, new Vector3(36 + k * 3.6f, -1.05f, -36), new Vector3(3.5f, 0.1f, 20), Mat(col, 0.05f));
                strip.transform.localRotation = Quaternion.Euler(0, -14, 0);
                // hileras de parras
                for (int r = 0; r < 6; r++)
                    Box(strip.transform, new Vector3(-0.4f + r * 0.16f, 3.5f, 0), new Vector3(0.04f, 6f, 0.9f), Mat("#3f7a2a"));
            }
        }

        void Table(Transform t)
        {
            // mesa de madera bajo el tablero
            var wood = Mat("#8a5a34", 0.3f);
            var top = Box(t, new Vector3(0, -0.55f, 0), new Vector3(17.5f, 0.3f, 17.5f), wood);
            top.name = "Mesa";
            // borde un poco más oscuro, más abajo que la cubierta: si las dos caras quedan a la misma altura
            // la tarjeta de video no sabe cuál dibujar y el color parpadea
            Box(t, new Vector3(0, -0.425f, 0), new Vector3(17.6f, 0.02f, 17.6f), Mat("#6b4226", 0.3f));
            foreach (var x in new[] { -7.8f, 7.8f })
                foreach (var z in new[] { -7.8f, 7.8f })
                    Box(t, new Vector3(x, -1.2f, z), new Vector3(0.6f, 1.2f, 0.6f), Mat("#5e3b20"));
            // mantel con los colores de la bandera en el borde
            Box(t, new Vector3(0, -0.395f, -8.3f), new Vector3(17f, 0.02f, 0.5f), Mat("#d52b1e"));
            Box(t, new Vector3(0, -0.395f, 8.3f), new Vector3(17f, 0.02f, 0.5f), Mat("#1e40a8"));
            // tazón de sopaipillas y mate en la mesa
            Cyl(t, new Vector3(-7.2f, -0.28f, -6.9f), new Vector3(1.0f, 0.12f, 1.0f), Mat("#e6dccb", 0.6f));
            for (int k = 0; k < 6; k++)
                Cyl(t, new Vector3(-7.2f + Mathf.Cos(k) * 0.25f, -0.13f, -6.9f + Mathf.Sin(k) * 0.25f), new Vector3(0.3f, 0.03f, 0.3f), Mat("#d79a3e", 0.3f));
            Cyl(t, new Vector3(7.3f, -0.15f, -7.1f), new Vector3(0.35f, 0.25f, 0.35f), Mat("#7a4a26", 0.4f));
            Cyl(t, new Vector3(7.36f, 0.25f, -7.1f), new Vector3(0.03f, 0.25f, 0.03f), Mat("#c9c9c9", 0.9f)).transform.localRotation = Quaternion.Euler(0, 0, -12);
        }

        void Mountains(Transform t)
        {
            // la cordillera al fondo: un anillo irregular de cerros con cumbres nevadas
            var v = new List<Vector3>();
            var c = new List<Color>();
            var tri = new List<int>();
            const int seg = 160;
            var rock = Hex("#6d6a75");
            var rock2 = Hex("#857f86");
            var snow = Hex("#f4f6fa");
            var foot = Hex("#5f7d4a");
            for (int s = 0; s <= seg; s++)
            {
                float a = s / (float)seg * Mathf.PI * 2;
                // la cordillera es más alta hacia el "este" (fondo de la vista)
                float east = Mathf.Clamp01(Mathf.Cos(a - Mathf.PI / 2) * 0.8f + 0.5f);
                float noise = Mathf.PerlinNoise(s * 0.13f, 3.1f) * 0.6f + Mathf.PerlinNoise(s * 0.45f, 7.7f) * 0.4f;
                float h = Mathf.Lerp(6, 34, east) * (0.45f + noise);
                float r0 = 95, r1 = 130 + noise * 15;
                var dir = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                v.Add(dir * r0 + Vector3.up * -1.5f); c.Add(foot);
                v.Add(dir * ((r0 + r1) / 2) + Vector3.up * h * 0.55f); c.Add(Color.Lerp(rock, rock2, noise));
                v.Add(dir * r1 + Vector3.up * h); c.Add(h > 17 ? snow : Color.Lerp(rock2, snow, Mathf.Clamp01((h - 12) / 6)));
                v.Add(dir * (r1 + 25) + Vector3.up * h * 0.4f); c.Add(rock);
            }
            for (int s = 0; s < seg; s++)
            {
                int b = s * 4, nb = (s + 1) * 4;
                for (int k = 0; k < 3; k++)
                {
                    tri.Add(b + k); tri.Add(b + k + 1); tri.Add(nb + k);
                    tri.Add(nb + k); tri.Add(b + k + 1); tri.Add(nb + k + 1);
                }
            }
            var mesh = Kit.Build("cordillera", v, tri, c);
            var go = MeshObj("Cordillera", t, mesh, Mat(Color.white, 0.1f), Vector3.zero, Vector3.one);
            go.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        void Volcano(Transform t, Vector3 pos, float radius, float height)
        {
            var go = ConeObj(t, pos, new Vector3(radius * 2, height, radius * 2), Mat("#5b5560", 0.1f));
            go.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var cap = ConeObj(t, pos + Vector3.up * height * 0.62f, new Vector3(radius * 0.78f, height * 0.36f, radius * 0.78f), Mat("#f5f7fb", 0.2f));
            cap.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            // humo
            var smoke = new GameObject("Fumarola");
            smoke.transform.SetParent(t, false);
            smoke.transform.localPosition = pos + Vector3.up * (height - 0.5f);
            var ps = smoke.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.startLifetime = 9f;
            main.startSpeed = 1.6f;
            main.startSize = new ParticleSystem.MinMaxCurve(3f, 6f);
            main.startColor = new Color(0.85f, 0.85f, 0.88f, 0.55f);
            main.maxParticles = 80;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var em = ps.emission;
            em.rateOverTime = 5;
            var sh = ps.shape;
            sh.shapeType = ParticleSystemShapeType.Cone;
            sh.angle = 12;
            sh.radius = 0.8f;
            sh.rotation = new Vector3(-90, 0, 0);
            var vel = ps.velocityOverLifetime;
            vel.enabled = true;
            vel.x = new ParticleSystem.MinMaxCurve(0.9f);
            vel.y = new ParticleSystem.MinMaxCurve(0f);
            vel.z = new ParticleSystem.MinMaxCurve(0f);
            var size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1, AnimationCurve.Linear(0, 0.6f, 1, 2.2f));
            var col = ps.colorOverLifetime;
            col.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
                new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(0.6f, 0.15f), new GradientAlphaKey(0, 1) });
            col.color = grad;
            var r = smoke.GetComponent<ParticleSystemRenderer>();
            var sp = Shader.Find("Sprites/Default");
            r.sharedMaterial = new Material(sp) { mainTexture = SoftDot() };
        }

        static Texture2D softDot;
        static Texture2D SoftDot()
        {
            if (softDot) return softDot;
            const int s = 64;
            softDot = new Texture2D(s, s, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < s; y++)
                for (int x = 0; x < s; x++)
                {
                    float dx = (x - s / 2f) / (s / 2f), dy = (y - s / 2f) / (s / 2f);
                    float a = Mathf.Clamp01(1 - Mathf.Sqrt(dx * dx + dy * dy));
                    a = a * a;
                    softDot.SetPixel(x, y, new Color(1, 1, 1, a));
                }
            softDot.Apply();
            return softDot;
        }

        void Lake(Transform t)
        {
            var lake = Cyl(t, new Vector3(34, -1.05f, 40), new Vector3(42, 0.05f, 22), Mat(Hex("#4f8fbf"), 0.9f));
            lake.transform.localRotation = Quaternion.Euler(0, -20, 0);
            lake.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var shore = Cyl(t, new Vector3(34, -1.08f, 40), new Vector3(46, 0.05f, 26), Mat("#cdbb86", 0.05f));
            shore.transform.localRotation = Quaternion.Euler(0, -20, 0);
            // botecito
            var boat = new GameObject("bote").transform;
            boat.SetParent(t, false);
            boat.localPosition = new Vector3(28, -0.85f, 38);
            Box(boat, Vector3.zero, new Vector3(1.0f, 0.35f, 2.6f), Mat("#c0392b"));
            Box(boat, new Vector3(0, 0.18f, 0), new Vector3(1.05f, 0.05f, 2.65f), Mat("#f5f5f5"));
        }

        void Trees(Transform t)
        {
            var spots = new List<Vector3>();
            for (int k = 0; k < 140; k++)
            {
                float a = R(0, Mathf.PI * 2);
                float d = R(18, 85);
                var p = new Vector3(Mathf.Cos(a) * d, 0, Mathf.Sin(a) * d);
                if (p.z < -10 && Mathf.Abs(p.x) < 22) continue; // deja libre la vista de la cámara
                if ((p - new Vector3(34, 0, 40)).magnitude < 24) continue; // lago
                spots.Add(p);
            }
            foreach (var p in spots)
            {
                float h = Mathf.PerlinNoise(p.x * 0.025f + 10, p.z * 0.025f + 3) - 0.5f;
                var basePos = new Vector3(p.x, h * 5f * Mathf.Clamp01((p.magnitude - 16) / 25) - 1.2f, p.z);
                float kind = (float)rnd.NextDouble();
                if (kind < 0.35f) Araucaria(t, basePos, R(0.8f, 1.3f));
                else if (kind < 0.7f) Poplar(t, basePos, R(0.8f, 1.2f));
                else Bush(t, basePos, R(0.7f, 1.4f));
            }
        }

        void Araucaria(Transform t, Vector3 p, float s)
        {
            Cyl(t, p + Vector3.up * 3.2f * s, new Vector3(0.35f, 3.2f, 0.35f) * s, Mat("#6b4b33"));
            var leaf = Mat("#2f5d3a");
            // copa en forma de paraguas
            for (int k = 0; k < 3; k++)
            {
                var y = 5.6f + k * 0.55f;
                var r = 3.2f - k * 0.8f;
                var disc = Ball(t, p + Vector3.up * y * s, new Vector3(r, 0.55f, r) * s, leaf);
            }
        }

        void Poplar(Transform t, Vector3 p, float s)
        {
            Cyl(t, p + Vector3.up * 0.8f * s, new Vector3(0.25f, 0.8f, 0.25f) * s, Mat("#7a5a3b"));
            Caps(t, p + Vector3.up * 3.6f * s, new Vector3(1.3f, 3f, 1.3f) * s, Mat(rnd.NextDouble() < 0.5 ? "#5f8f3a" : "#77a243"));
        }

        void Bush(Transform t, Vector3 p, float s)
        {
            Ball(t, p + Vector3.up * 0.5f * s, new Vector3(2.2f, 1.4f, 2f) * s, Mat("#56803a"));
        }

        void Fence(Transform t)
        {
            // cerco de palos alrededor de la mesa
            var wood = Mat("#7a5a3b");
            for (int k = 0; k < 44; k++)
            {
                float a = k / 44f * Mathf.PI * 2;
                var p = new Vector3(Mathf.Cos(a) * 15.5f, -1.2f, Mathf.Sin(a) * 15.5f);
                if (p.z < -9 && Mathf.Abs(p.x) < 9) continue;
                Cyl(t, p + Vector3.up * 0.55f, new Vector3(0.14f, 0.55f, 0.14f), wood);
                float a2 = (k + 1) / 44f * Mathf.PI * 2;
                var p2 = new Vector3(Mathf.Cos(a2) * 15.5f, -1.2f, Mathf.Sin(a2) * 15.5f);
                if (p2.z < -9 && Mathf.Abs(p2.x) < 9) continue;
                var mid = (p + p2) / 2 + Vector3.up * 0.75f;
                var rail = Box(t, mid, new Vector3(0.08f, 0.08f, (p2 - p).magnitude), wood);
                rail.transform.localRotation = Quaternion.LookRotation(p2 - p);
            }
        }

        void Clouds(Transform t)
        {
            var white = Mat(new Color(1, 1, 1), 0.0f, new Color(0.35f, 0.35f, 0.38f));
            for (int k = 0; k < 14; k++)
            {
                var c = new GameObject("nube").transform;
                c.SetParent(t, false);
                float a = R(0, Mathf.PI * 2);
                float d = R(40, 110);
                c.localPosition = new Vector3(Mathf.Cos(a) * d, R(26, 40), Mathf.Sin(a) * d);
                int puffs = rnd.Next(3, 6);
                for (int p = 0; p < puffs; p++)
                {
                    var s = R(4, 8);
                    var b = Ball(c, new Vector3(p * 3.2f - puffs * 1.6f, R(-0.6f, 0.8f), R(-1.5f, 1.5f)), new Vector3(s * 1.3f, s * 0.7f, s), white);
                    b.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                }
                clouds.Add(c);
            }
        }

        void Update()
        {
            foreach (var c in clouds)
            {
                c.localPosition += new Vector3(Time.deltaTime * 0.6f, 0, 0);
                if (c.localPosition.x > 130) c.localPosition -= new Vector3(260, 0, 0);
            }
        }
    }
}
