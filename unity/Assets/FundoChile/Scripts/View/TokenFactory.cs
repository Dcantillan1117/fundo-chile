// Fichas 3D de los jugadores, armadas con piezas simples. Cada una va sobre una base del color del jugador.
using UnityEngine;
using static FundoChile.View.Kit;

namespace FundoChile.View
{
    public static class TokenFactory
    {
        public static GameObject Build(string tokenId, Color playerColor, Transform parent)
        {
            var root = new GameObject("ficha");
            root.transform.SetParent(parent, false);
            var t = root.transform;

            // base con el color del jugador (aro dorado arriba)
            Cyl(t, new Vector3(0, 0.03f, 0), new Vector3(0.46f, 0.03f, 0.46f), Mat(playerColor, 0.5f));
            Cyl(t, new Vector3(0, 0.065f, 0), new Vector3(0.38f, 0.008f, 0.38f), Mat(new Color(1f, 0.85f, 0.35f), 0.8f));
            var fig = new GameObject("figura").transform;
            fig.SetParent(t, false);
            fig.localPosition = new Vector3(0, 0.07f, 0);

            switch (Core.BoardData.TokenIndex(tokenId))
            {
                case 0: Moai(fig); break;
                case 1: Penguin(fig); break;
                case 2: Llama(fig); break;
                case 3: Empanada(fig); break;
                case 4: Aji(fig); break;
                case 5: Micro(fig); break;
                case 6: Horse(fig); break;
                case 7: Volcano(fig); break;
                case 8: Sailboat(fig); break;
                case 9: Guitar(fig); break;
                case 10: Grapes(fig); break;
                default: Condor(fig); break;
            }
            return root;
        }

        static void Moai(Transform f)
        {
            var stone = Mat("#7d7a74");
            var dark = Mat("#4f4c47");
            Box(f, new Vector3(0, 0.12f, 0), new Vector3(0.26f, 0.24f, 0.2f), stone);          // cuerpo
            Box(f, new Vector3(0, 0.38f, 0.01f), new Vector3(0.2f, 0.32f, 0.2f), stone);       // cabeza
            Box(f, new Vector3(0, 0.47f, -0.09f), new Vector3(0.21f, 0.05f, 0.06f), dark);     // ceja
            Box(f, new Vector3(0, 0.37f, -0.12f), new Vector3(0.06f, 0.14f, 0.06f), stone);    // nariz
            Box(f, new Vector3(0, 0.56f, 0.01f), new Vector3(0.16f, 0.06f, 0.16f), Mat("#9c4a2c")); // pukao
        }

        static void Penguin(Transform f)
        {
            var black = Mat("#1c1f26", 0.5f);
            Caps(f, new Vector3(0, 0.25f, 0), new Vector3(0.24f, 0.25f, 0.22f), black);
            Ball(f, new Vector3(0, 0.22f, -0.06f), new Vector3(0.17f, 0.3f, 0.12f), Mat("#f4f4f2"));
            Ball(f, new Vector3(0, 0.48f, 0), new Vector3(0.17f, 0.17f, 0.17f), black);
            ConeObj(f, new Vector3(0, 0.47f, -0.08f), new Vector3(0.05f, 0.08f, 0.05f), Mat("#f39c12")).transform.localRotation = Quaternion.Euler(-90, 0, 0);
            Ball(f, new Vector3(-0.04f, 0.51f, -0.075f), Vector3.one * 0.03f, Mat("#ffffff"));
            Ball(f, new Vector3(0.04f, 0.51f, -0.075f), Vector3.one * 0.03f, Mat("#ffffff"));
            Box(f, new Vector3(-0.06f, 0.01f, -0.05f), new Vector3(0.07f, 0.02f, 0.09f), Mat("#f39c12"));
            Box(f, new Vector3(0.06f, 0.01f, -0.05f), new Vector3(0.07f, 0.02f, 0.09f), Mat("#f39c12"));
        }

        static void Llama(Transform f)
        {
            var wool = Mat("#e8d6b3");
            Caps(f, new Vector3(0, 0.2f, 0.02f), new Vector3(0.16f, 0.14f, 0.16f), wool).transform.localRotation = Quaternion.Euler(90, 0, 0);
            Cyl(f, new Vector3(0, 0.36f, -0.08f), new Vector3(0.08f, 0.13f, 0.08f), wool);
            Box(f, new Vector3(0, 0.5f, -0.11f), new Vector3(0.09f, 0.08f, 0.14f), wool);
            Box(f, new Vector3(-0.03f, 0.57f, -0.07f), new Vector3(0.025f, 0.07f, 0.025f), wool);
            Box(f, new Vector3(0.03f, 0.57f, -0.07f), new Vector3(0.025f, 0.07f, 0.025f), wool);
            var leg = Mat("#cdb892");
            foreach (var p in new[] { new Vector3(-0.06f, 0.06f, -0.1f), new Vector3(0.06f, 0.06f, -0.1f), new Vector3(-0.06f, 0.06f, 0.12f), new Vector3(0.06f, 0.06f, 0.12f) })
                Box(f, p, new Vector3(0.04f, 0.12f, 0.04f), leg);
            Box(f, new Vector3(0, 0.27f, 0.02f), new Vector3(0.17f, 0.04f, 0.2f), Mat("#c0392b")); // manta
        }

        static void Empanada(Transform f)
        {
            var dough = Mat("#d9a14e", 0.35f);
            var e = Ball(f, new Vector3(0, 0.1f, 0), new Vector3(0.42f, 0.2f, 0.26f), dough);
            for (int i = 0; i < 7; i++)
            {
                float x = -0.18f + i * 0.06f;
                Ball(f, new Vector3(x, 0.17f - Mathf.Abs(x) * 0.25f, -0.1f), new Vector3(0.06f, 0.05f, 0.05f), Mat("#b9792f"));
            }
            e.transform.localRotation = Quaternion.Euler(0, 0, 0);
        }

        static void Aji(Transform f)
        {
            var red = Mat("#d0201a", 0.7f);
            var body = Caps(f, new Vector3(0, 0.25f, 0), new Vector3(0.14f, 0.22f, 0.14f), red);
            body.transform.localRotation = Quaternion.Euler(0, 0, 18);
            ConeObj(f, new Vector3(0.05f, 0.06f, 0), new Vector3(0.1f, 0.12f, 0.1f), red).transform.localRotation = Quaternion.Euler(0, 0, 160);
            Cyl(f, new Vector3(-0.06f, 0.5f, 0), new Vector3(0.05f, 0.05f, 0.05f), Mat("#2e7d32"));
            Cyl(f, new Vector3(-0.08f, 0.57f, 0), new Vector3(0.02f, 0.05f, 0.02f), Mat("#2e7d32"));
        }

        static void Micro(Transform f)
        {
            Box(f, new Vector3(0, 0.17f, 0), new Vector3(0.24f, 0.22f, 0.44f), Mat("#f2c419", 0.5f));
            Box(f, new Vector3(0, 0.25f, 0), new Vector3(0.245f, 0.07f, 0.4f), Mat("#2b3a4a", 0.8f)); // ventanas
            Box(f, new Vector3(0, 0.22f, -0.221f), new Vector3(0.18f, 0.09f, 0.01f), Mat("#2b3a4a", 0.8f));
            Box(f, new Vector3(0, 0.29f, 0), new Vector3(0.24f, 0.02f, 0.44f), Mat("#ffffff"));
            var wheel = Mat("#1b1b1b");
            foreach (var z in new[] { -0.14f, 0.14f })
                foreach (var x in new[] { -0.12f, 0.12f })
                    Cyl(f, new Vector3(x, 0.05f, z), new Vector3(0.08f, 0.02f, 0.08f), wheel).transform.localRotation = Quaternion.Euler(0, 0, 90);
        }

        static void Horse(Transform f)
        {
            var brown = Mat("#7a4a26", 0.4f);
            Cyl(f, new Vector3(0, 0.06f, 0), new Vector3(0.26f, 0.06f, 0.26f), brown);
            Box(f, new Vector3(0, 0.24f, 0.02f), new Vector3(0.14f, 0.26f, 0.16f), brown).transform.localRotation = Quaternion.Euler(-12, 0, 0);
            Box(f, new Vector3(0, 0.42f, -0.06f), new Vector3(0.12f, 0.12f, 0.24f), brown).transform.localRotation = Quaternion.Euler(25, 0, 0);
            Box(f, new Vector3(0, 0.42f, 0.06f), new Vector3(0.04f, 0.2f, 0.06f), Mat("#2b1a0e")); // crin
            Box(f, new Vector3(-0.035f, 0.51f, 0.03f), new Vector3(0.03f, 0.07f, 0.03f), brown);
            Box(f, new Vector3(0.035f, 0.51f, 0.03f), new Vector3(0.03f, 0.07f, 0.03f), brown);
        }

        static void Volcano(Transform f)
        {
            ConeObj(f, Vector3.zero, new Vector3(0.44f, 0.42f, 0.44f), Mat("#5d4a3f"));
            ConeObj(f, new Vector3(0, 0.28f, 0), new Vector3(0.17f, 0.14f, 0.17f), Mat("#f2f4f7"));
            Ball(f, new Vector3(0, 0.44f, 0), new Vector3(0.12f, 0.06f, 0.12f), Mat(new Color(1f, 0.35f, 0.1f), 0.2f, new Color(1f, 0.3f, 0f)));
            Ball(f, new Vector3(0.03f, 0.56f, 0), new Vector3(0.12f, 0.1f, 0.12f), Mat("#9aa0a6"));
            Ball(f, new Vector3(-0.02f, 0.65f, 0.01f), new Vector3(0.09f, 0.08f, 0.09f), Mat("#c3c7cc"));
        }

        static void Sailboat(Transform f)
        {
            Box(f, new Vector3(0, 0.07f, 0), new Vector3(0.14f, 0.1f, 0.42f), Mat("#7b4a2b", 0.4f));
            Box(f, new Vector3(0, 0.12f, 0), new Vector3(0.15f, 0.02f, 0.43f), Mat("#ffffff"));
            Cyl(f, new Vector3(0, 0.35f, 0.02f), new Vector3(0.02f, 0.24f, 0.02f), Mat("#5b3a22"));
            var sail = Box(f, new Vector3(0, 0.36f, -0.06f), new Vector3(0.01f, 0.36f, 0.16f), Mat("#f7f7f2"));
            Box(f, new Vector3(0, 0.6f, 0.02f), new Vector3(0.01f, 0.05f, 0.09f), Mat("#d52b1e")); // bandera
            sail.transform.localRotation = Quaternion.Euler(0, 0, 0);
        }

        static void Guitar(Transform f)
        {
            var wood = Mat("#c8833b", 0.6f);
            Ball(f, new Vector3(0, 0.14f, 0), new Vector3(0.26f, 0.26f, 0.08f), wood);
            Ball(f, new Vector3(0, 0.3f, 0), new Vector3(0.2f, 0.2f, 0.08f), wood);
            Cyl(f, new Vector3(0, 0.2f, -0.042f), new Vector3(0.07f, 0.003f, 0.07f), Mat("#2b1a0e")).transform.localRotation = Quaternion.Euler(90, 0, 0);
            Box(f, new Vector3(0, 0.5f, 0), new Vector3(0.045f, 0.28f, 0.03f), Mat("#5b3a22"));
            Box(f, new Vector3(0, 0.66f, 0), new Vector3(0.07f, 0.07f, 0.035f), Mat("#3b2414"));
        }

        static void Grapes(Transform f)
        {
            var grape = Mat("#6a1b9a", 0.8f);
            int[] rows = { 1, 2, 3, 4 };
            float y = 0.07f;
            foreach (var n in rows)
            {
                for (int i = 0; i < n; i++)
                {
                    float x = (i - (n - 1) / 2f) * 0.085f;
                    Ball(f, new Vector3(x, y, (i % 2) * 0.03f - 0.015f), Vector3.one * 0.1f, grape);
                }
                y += 0.08f;
            }
            Cyl(f, new Vector3(0, 0.42f, 0), new Vector3(0.025f, 0.05f, 0.025f), Mat("#5b3a22"));
            Box(f, new Vector3(0.07f, 0.44f, 0), new Vector3(0.13f, 0.01f, 0.09f), Mat("#558b2f")).transform.localRotation = Quaternion.Euler(0, 20, 15);
        }

        static void Condor(Transform f)
        {
            var black = Mat("#15171c", 0.5f);
            Caps(f, new Vector3(0, 0.28f, 0), new Vector3(0.14f, 0.2f, 0.14f), black);
            Box(f, new Vector3(-0.17f, 0.34f, 0.02f), new Vector3(0.24f, 0.03f, 0.14f), black).transform.localRotation = Quaternion.Euler(0, 0, 22);
            Box(f, new Vector3(0.17f, 0.34f, 0.02f), new Vector3(0.24f, 0.03f, 0.14f), black).transform.localRotation = Quaternion.Euler(0, 0, -22);
            Cyl(f, new Vector3(0, 0.43f, 0), new Vector3(0.12f, 0.025f, 0.12f), Mat("#f4f4f2")); // collar blanco
            Ball(f, new Vector3(0, 0.5f, -0.02f), Vector3.one * 0.09f, Mat("#c6797a"));
            ConeObj(f, new Vector3(0, 0.5f, -0.06f), new Vector3(0.03f, 0.06f, 0.03f), Mat("#e8c79a")).transform.localRotation = Quaternion.Euler(-100, 0, 0);
            Cyl(f, new Vector3(0, 0.04f, 0), new Vector3(0.06f, 0.04f, 0.06f), Mat("#7a6a55"));
        }
    }
}
