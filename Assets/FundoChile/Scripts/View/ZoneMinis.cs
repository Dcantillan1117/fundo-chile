// Maquetas en miniatura de cada zona, junto a cada propiedad sobre el paño del tablero.
// Ejes locales: Y hacia arriba, +Z apunta hacia la casilla. Ocupan cerca de 0,62 x 0,46.
using UnityEngine;
using static FundoChile.View.Kit;

namespace FundoChile.View
{
    public static class ZoneMinis
    {
        public static void Build(Transform root, string group, int seed)
        {
            var rnd = new System.Random(seed * 7919 + 17);
            float R(float a, float b) => a + (float)rnd.NextDouble() * (b - a);
            switch (group)
            {
                case "ng": NorteGrande(root, R); break;
                case "nc": NorteChico(root, R); break;
                case "vc": ValleCentral(root, R); break;
                case "sur": Sur(root, R); break;
                case "pat": Patagonia(root, R); break;
                case "cn": CostaNorte(root, R); break;
                case "cc": CostaCentral(root, R); break;
                case "stgo": Santiago(root, R); break;
            }
        }

        delegate float Rand(float a, float b);

        static Material M(string hex, float gloss = 0.15f) => Mat(hex, gloss);

        // Desierto: duna, cactus candelabro y piedras.
        static void NorteGrande(Transform t, Rand R)
        {
            Ball(t, Vector3.zero, new Vector3(0.62f, 0.09f, 0.46f), M("#d9b77a"));
            Ball(t, new Vector3(0.14f, 0.02f, -0.1f), new Vector3(0.3f, 0.1f, 0.22f), M("#e3c48a"));
            Cactus(t, new Vector3(-0.12f, 0.03f, 0.02f), 1f, M("#5f8f3a"));
            Cactus(t, new Vector3(0.16f, 0.05f, 0.1f), 0.6f, M("#6b9a42"));
            Ball(t, new Vector3(0.05f, 0.04f, 0.15f), new Vector3(0.1f, 0.06f, 0.08f), M("#8a6a4a"));
            Ball(t, new Vector3(0.22f, 0.03f, -0.14f), new Vector3(0.07f, 0.04f, 0.06f), M("#7a5c40"));
        }

        static void Cactus(Transform t, Vector3 p, float s, Material m)
        {
            Caps(t, p + new Vector3(0, 0.13f, 0) * s, new Vector3(0.07f, 0.13f, 0.07f) * s, m);
            Caps(t, p + new Vector3(0.06f, 0.15f, 0) * s, new Vector3(0.04f, 0.06f, 0.04f) * s, m);
            Caps(t, p + new Vector3(-0.06f, 0.19f, 0) * s, new Vector3(0.04f, 0.06f, 0.04f) * s, m);
            Box(t, p + new Vector3(0.035f, 0.1f, 0) * s, new Vector3(0.05f, 0.03f, 0.03f) * s, m);
            Box(t, p + new Vector3(-0.035f, 0.14f, 0) * s, new Vector3(0.05f, 0.03f, 0.03f) * s, m);
        }

        // Cerros del Norte Chico con un observatorio astronómico.
        static void NorteChico(Transform t, Rand R)
        {
            Ball(t, Vector3.zero, new Vector3(0.62f, 0.16f, 0.46f), M("#c9a15a"));
            var dome = new Vector3(0.06f, 0.07f, -0.02f);
            Cyl(t, dome + new Vector3(0, 0.05f, 0), new Vector3(0.17f, 0.05f, 0.17f), M("#e9edf2", 0.4f));
            Ball(t, dome + new Vector3(0, 0.1f, 0), new Vector3(0.17f, 0.17f, 0.17f), M("#ffffff", 0.7f));
            var slit = Box(t, dome + new Vector3(0, 0.15f, -0.02f), new Vector3(0.035f, 0.05f, 0.14f), M("#2b3445"));
            slit.transform.localRotation = Quaternion.Euler(-30, 0, 0);
            Cyl(t, new Vector3(-0.15f, 0.08f, 0.08f), new Vector3(0.08f, 0.03f, 0.08f), M("#e9edf2", 0.4f));
            Ball(t, new Vector3(-0.15f, 0.11f, 0.08f), new Vector3(0.08f, 0.08f, 0.08f), M("#ffffff", 0.7f));
            Cactus(t, new Vector3(0.2f, 0.03f, 0.1f), 0.55f, M("#6ea043"));
        }

        // Viñedo: hileras de parras, racimos y una barrica.
        static void ValleCentral(Transform t, Rand R)
        {
            Box(t, new Vector3(0, 0.015f, 0), new Vector3(0.62f, 0.03f, 0.46f), M("#7a5230"));
            var leaf = M("#4c8c2b");
            var leaf2 = M("#5f9e36");
            var grape = M("#5b2a6e", 0.4f);
            for (int r = 0; r < 3; r++)
            {
                float z = -0.14f + r * 0.13f;
                Box(t, new Vector3(-0.02f, 0.06f, z), new Vector3(0.5f, 0.005f, 0.005f), M("#5a4632"));
                for (int k = 0; k < 5; k++)
                {
                    float x = -0.24f + k * 0.11f;
                    Cyl(t, new Vector3(x, 0.05f, z), new Vector3(0.012f, 0.025f, 0.012f), M("#5a3d24"));
                    Ball(t, new Vector3(x, 0.085f, z), new Vector3(0.085f, 0.07f, 0.075f), (k + r) % 2 == 0 ? leaf : leaf2);
                    if ((k + r) % 3 == 0) Ball(t, new Vector3(x + 0.02f, 0.06f, z - 0.04f), new Vector3(0.03f, 0.035f, 0.03f), grape);
                }
            }
            var barrel = Cyl(t, new Vector3(0.26f, 0.07f, 0.17f), new Vector3(0.08f, 0.045f, 0.08f), M("#8a5a34", 0.3f));
            barrel.transform.localRotation = Quaternion.Euler(0, 0, 90);
        }

        // Bosque del sur: araucaria, lago y un volcán nevado.
        static void Sur(Transform t, Rand R)
        {
            Ball(t, Vector3.zero, new Vector3(0.62f, 0.08f, 0.46f), M("#4f8f45"));
            Cyl(t, new Vector3(0.12f, 0.035f, 0.08f), new Vector3(0.24f, 0.004f, 0.16f), M("#3f88c5", 0.6f));
            ConeObj(t, new Vector3(0.15f, 0.01f, -0.12f), new Vector3(0.22f, 0.24f, 0.22f), M("#5b5560"));
            ConeObj(t, new Vector3(0.15f, 0.15f, -0.12f), new Vector3(0.09f, 0.1f, 0.09f), M("#f5f7fb", 0.2f));
            Araucaria(t, new Vector3(-0.13f, 0.03f, 0.02f), 1f);
            Araucaria(t, new Vector3(-0.02f, 0.03f, 0.15f), 0.65f);
        }

        static void Araucaria(Transform t, Vector3 p, float s)
        {
            Cyl(t, p + new Vector3(0, 0.16f, 0) * s, new Vector3(0.028f, 0.16f, 0.028f) * s, M("#6b4a2e"));
            Ball(t, p + new Vector3(0, 0.33f, 0) * s, new Vector3(0.3f, 0.07f, 0.3f) * s, M("#1f5a32"));
            Ball(t, p + new Vector3(0, 0.27f, 0) * s, new Vector3(0.22f, 0.05f, 0.22f) * s, M("#24683a"));
            Ball(t, p + new Vector3(0, 0.37f, 0) * s, new Vector3(0.16f, 0.04f, 0.16f) * s, M("#2a7344"));
        }

        // Torres de granito, glaciar y lago turquesa.
        static void Patagonia(Transform t, Rand R)
        {
            Ball(t, Vector3.zero, new Vector3(0.62f, 0.07f, 0.46f), M("#a7b9a0"));
            Cyl(t, new Vector3(0.1f, 0.03f, 0.12f), new Vector3(0.26f, 0.004f, 0.14f), M("#3fb6c4", 0.6f));
            float[] xs = { -0.16f, -0.06f, 0.04f };
            float[] hs = { 0.32f, 0.4f, 0.3f };
            for (int k = 0; k < 3; k++)
            {
                var b = new Vector3(xs[k], 0.02f, -0.07f);
                ConeObj(t, b, new Vector3(0.11f, hs[k], 0.11f), M("#6d6a75"));
                ConeObj(t, b + Vector3.up * hs[k] * 0.62f, new Vector3(0.045f, hs[k] * 0.38f, 0.045f), M("#f4f6fa", 0.2f));
            }
            var ice = Box(t, new Vector3(0.2f, 0.05f, -0.06f), new Vector3(0.18f, 0.07f, 0.12f), M("#bfe3f5", 0.6f));
            ice.transform.localRotation = Quaternion.Euler(0, 20, 8);
            Ball(t, new Vector3(0.22f, 0.04f, 0.12f), new Vector3(0.06f, 0.04f, 0.06f), M("#e8f6fc", 0.6f));
        }

        // Playa con palmera, mar y quitasol.
        static void CostaNorte(Transform t, Rand R)
        {
            Ball(t, Vector3.zero, new Vector3(0.62f, 0.07f, 0.46f), M("#e9d29a"));
            Box(t, new Vector3(0, 0.012f, -0.17f), new Vector3(0.6f, 0.024f, 0.12f), M("#2f86c9", 0.6f));
            Box(t, new Vector3(0, 0.026f, -0.11f), new Vector3(0.56f, 0.006f, 0.02f), M("#ffffff", 0.3f));
            Palm(t, new Vector3(-0.15f, 0.03f, 0.05f), 1f);
            Palm(t, new Vector3(0.02f, 0.03f, 0.13f), 0.7f);
            var u = new Vector3(0.18f, 0.03f, 0.06f);
            Cyl(t, u + new Vector3(0, 0.08f, 0), new Vector3(0.008f, 0.08f, 0.008f), M("#e5e5e5"));
            ConeObj(t, u + new Vector3(0, 0.13f, 0), new Vector3(0.18f, 0.06f, 0.18f), M("#d52b1e"));
            Box(t, u + new Vector3(0.04f, 0.01f, 0.02f), new Vector3(0.1f, 0.01f, 0.05f), M("#ffffff"));
        }

        static void Palm(Transform t, Vector3 p, float s)
        {
            var trunk = M("#8d6e4b");
            for (int k = 0; k < 4; k++)
                Cyl(t, p + new Vector3(0.012f * k, 0.03f + k * 0.055f, 0) * s, new Vector3(0.03f, 0.03f, 0.03f) * s, trunk);
            var top = p + new Vector3(0.04f, 0.24f, 0) * s;
            var leaf = M("#3f8f3a");
            for (int k = 0; k < 6; k++)
            {
                var fr = Ball(t, top + Quaternion.Euler(0, k * 60, 0) * new Vector3(0.07f, -0.015f, 0) * s, new Vector3(0.16f, 0.02f, 0.05f) * s, leaf);
                fr.transform.localRotation = Quaternion.Euler(0, k * 60, -18);
            }
        }

        // Cerro con casitas de colores, como en los cerros de Valparaíso.
        static void CostaCentral(Transform t, Rand R)
        {
            Ball(t, Vector3.zero, new Vector3(0.62f, 0.26f, 0.46f), M("#6a9a4a"));
            Box(t, new Vector3(0, 0.012f, 0.19f), new Vector3(0.6f, 0.024f, 0.08f), M("#2f86c9", 0.6f));
            string[] colors = { "#e74c3c", "#f1c40f", "#3498db", "#9b59b6", "#2ecc71", "#e67e22", "#ff7aa8", "#1abc9c" };
            Vector2[] spots = { new Vector2(-0.2f, 0.06f), new Vector2(-0.1f, 0.1f), new Vector2(0f, 0.08f), new Vector2(0.11f, 0.09f), new Vector2(0.2f, 0.05f),
                                new Vector2(-0.12f, -0.05f), new Vector2(0.0f, -0.04f), new Vector2(0.12f, -0.06f), new Vector2(-0.03f, -0.13f) };
            for (int k = 0; k < spots.Length; k++)
            {
                var s = spots[k];
                float e = 1 - Mathf.Pow(s.x / 0.31f, 2) - Mathf.Pow(s.y / 0.23f, 2);
                float y = 0.13f * Mathf.Sqrt(Mathf.Max(0, e));
                var c = colors[(k * 3 + (int)R(0, 8)) % colors.Length];
                Box(t, new Vector3(s.x, y + 0.03f, s.y), new Vector3(0.075f, 0.07f, 0.07f), M(c));
                RoofObj(t, new Vector3(s.x, y + 0.065f, s.y), new Vector3(0.08f, 0.035f, 0.075f), M("#8b3a2b"));
            }
        }

        // Rascacielos de Santiago con el cerro detrás.
        static void Santiago(Transform t, Rand R)
        {
            Box(t, new Vector3(0, 0.01f, 0), new Vector3(0.62f, 0.02f, 0.46f), M("#9aa3ad"));
            Ball(t, new Vector3(-0.18f, 0.0f, -0.13f), new Vector3(0.28f, 0.22f, 0.2f), M("#6f8f4a"));
            var glass = M("#8fb3d1", 0.85f);
            Box(t, new Vector3(-0.04f, 0.27f, 0.0f), new Vector3(0.1f, 0.5f, 0.1f), glass);
            ConeObj(t, new Vector3(-0.04f, 0.52f, 0.0f), new Vector3(0.1f, 0.07f, 0.1f), M("#c7d6e4", 0.8f));
            Box(t, new Vector3(0.1f, 0.13f, 0.08f), new Vector3(0.11f, 0.22f, 0.11f), M("#c7d2de", 0.6f));
            Box(t, new Vector3(0.17f, 0.17f, -0.09f), new Vector3(0.09f, 0.3f, 0.1f), M("#b0bccb", 0.6f));
            Box(t, new Vector3(-0.19f, 0.08f, 0.12f), new Vector3(0.1f, 0.14f, 0.09f), M("#d8dee6", 0.5f));
            Box(t, new Vector3(0.0f, 0.06f, 0.16f), new Vector3(0.08f, 0.1f, 0.08f), M("#a9b7c6", 0.5f));
            Ball(t, new Vector3(0.24f, 0.05f, 0.15f), new Vector3(0.07f, 0.08f, 0.07f), M("#4f8f45"));
        }
    }
}
