// Fichas 3D de los jugadores, armadas con piezas simples, como figuras de madera pintada de un juego de mesa.
// Todas siguen las mismas reglas: una peana del color del jugador con un aro dorado, la figura encima de unos
// 0,6 de alto, colores de la paleta (Paleta.Ficha...) y el mismo acabado mate; solo el vidrio y la lava brillan.
using FundoChile.UI;
using UnityEngine;
using static FundoChile.View.Kit;

namespace FundoChile.View
{
    public static class TokenFactory
    {
        const float Matte = 0.25f, Shiny = 0.7f;

        static Material M(Color c) => Mat(c, Matte);

        public static GameObject Build(string tokenId, Color playerColor, Transform parent)
        {
            var root = new GameObject("ficha");
            root.transform.SetParent(parent, false);
            var t = root.transform;

            // peana: disco del color del jugador con el canto en dos escalones y un aro dorado arriba
            Cyl(t, new Vector3(0, 0.02f, 0), new Vector3(0.48f, 0.02f, 0.48f), Mat(playerColor, 0.4f));
            Cyl(t, new Vector3(0, 0.05f, 0), new Vector3(0.44f, 0.012f, 0.44f), Mat(playerColor, 0.4f));
            Cyl(t, new Vector3(0, 0.064f, 0), new Vector3(0.36f, 0.004f, 0.36f), Mat(Paleta.FichaAro, 0.6f));
            var fig = new GameObject("figura").transform;
            fig.SetParent(t, false);
            fig.localPosition = new Vector3(0, 0.066f, 0);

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
            var stone = M(Paleta.FichaPiedra);
            var dark = M(Paleta.FichaPiedraOscura);
            Box(f, new Vector3(0, 0.12f, 0), new Vector3(0.26f, 0.24f, 0.2f), stone);          // cuerpo
            Box(f, new Vector3(0, 0.38f, 0.01f), new Vector3(0.2f, 0.32f, 0.2f), stone);       // cabeza
            Box(f, new Vector3(0, 0.47f, -0.09f), new Vector3(0.21f, 0.05f, 0.06f), dark);     // ceja
            Box(f, new Vector3(0, 0.37f, -0.12f), new Vector3(0.06f, 0.14f, 0.06f), stone);    // nariz
            Box(f, new Vector3(0, 0.27f, -0.105f), new Vector3(0.12f, 0.025f, 0.02f), dark);   // boca
            Box(f, new Vector3(-0.115f, 0.36f, 0.01f), new Vector3(0.03f, 0.16f, 0.06f), stone); // orejas largas
            Box(f, new Vector3(0.115f, 0.36f, 0.01f), new Vector3(0.03f, 0.16f, 0.06f), stone);
            Cyl(f, new Vector3(0, 0.575f, 0.01f), new Vector3(0.17f, 0.035f, 0.17f), M(Paleta.FichaPukao)); // pukao
        }

        static void Penguin(Transform f)
        {
            var black = M(Paleta.FichaNegro);
            var white = M(Paleta.FichaBlanco);
            var orange = M(Paleta.FichaNaranjo);
            Caps(f, new Vector3(0, 0.25f, 0), new Vector3(0.24f, 0.25f, 0.22f), black);
            Ball(f, new Vector3(0, 0.22f, -0.06f), new Vector3(0.17f, 0.3f, 0.12f), white);
            Ball(f, new Vector3(0, 0.5f, 0), new Vector3(0.17f, 0.17f, 0.17f), black);
            ConeObj(f, new Vector3(0, 0.49f, -0.08f), new Vector3(0.05f, 0.08f, 0.05f), orange).transform.localRotation = Quaternion.Euler(-90, 0, 0);
            Ball(f, new Vector3(-0.04f, 0.53f, -0.07f), Vector3.one * 0.035f, white);
            Ball(f, new Vector3(0.04f, 0.53f, -0.07f), Vector3.one * 0.035f, white);
            Box(f, new Vector3(-0.13f, 0.27f, 0), new Vector3(0.03f, 0.2f, 0.1f), black).transform.localRotation = Quaternion.Euler(0, 0, -12); // aletas
            Box(f, new Vector3(0.13f, 0.27f, 0), new Vector3(0.03f, 0.2f, 0.1f), black).transform.localRotation = Quaternion.Euler(0, 0, 12);
            Box(f, new Vector3(-0.06f, 0.01f, -0.05f), new Vector3(0.07f, 0.02f, 0.09f), orange);
            Box(f, new Vector3(0.06f, 0.01f, -0.05f), new Vector3(0.07f, 0.02f, 0.09f), orange);
        }

        static void Llama(Transform f)
        {
            var wool = M(Paleta.FichaLana);
            var shade = M(Paleta.FichaLanaSombra);
            Caps(f, new Vector3(0, 0.22f, 0.03f), new Vector3(0.21f, 0.16f, 0.2f), wool).transform.localRotation = Quaternion.Euler(90, 0, 0);
            Cyl(f, new Vector3(0, 0.38f, -0.08f), new Vector3(0.085f, 0.13f, 0.085f), wool);
            Box(f, new Vector3(0, 0.53f, -0.11f), new Vector3(0.09f, 0.08f, 0.15f), wool);
            Box(f, new Vector3(0, 0.515f, -0.19f), new Vector3(0.06f, 0.05f, 0.03f), shade);  // hocico
            Box(f, new Vector3(-0.03f, 0.6f, -0.07f), new Vector3(0.025f, 0.07f, 0.025f), shade);
            Box(f, new Vector3(0.03f, 0.6f, -0.07f), new Vector3(0.025f, 0.07f, 0.025f), shade);
            foreach (var p in new[] { new Vector3(-0.06f, 0.06f, -0.1f), new Vector3(0.06f, 0.06f, -0.1f), new Vector3(-0.06f, 0.06f, 0.12f), new Vector3(0.06f, 0.06f, 0.12f) })
                Box(f, p, new Vector3(0.04f, 0.12f, 0.04f), shade);
            Box(f, new Vector3(0, 0.31f, 0.03f), new Vector3(0.22f, 0.04f, 0.2f), M(Paleta.Rojo));   // manta
            Box(f, new Vector3(0, 0.31f, 0.03f), new Vector3(0.225f, 0.012f, 0.205f), M(Paleta.FichaAmarillo)); // franja de la manta
        }

        static void Empanada(Transform f)
        {
            // de pie sobre un platito, para que se vea del mismo alto que las demás
            Cyl(f, new Vector3(0, 0.015f, 0), new Vector3(0.36f, 0.015f, 0.36f), M(Paleta.FichaBlanco));
            var dough = M(Paleta.FichaMasa);
            var crimp = M(Paleta.FichaMasaTostada);
            var e = Ball(f, new Vector3(0, 0.2f, 0), new Vector3(0.44f, 0.34f, 0.2f), dough);
            e.transform.localRotation = Quaternion.Euler(0, 0, 0);
            // repulgue: una fila de pellizcos siguiendo el borde de arriba
            for (int i = 0; i < 9; i++)
            {
                float a = Mathf.Lerp(-70, 70, i / 8f) * Mathf.Deg2Rad;
                Ball(f, new Vector3(Mathf.Sin(a) * 0.2f, 0.2f + Mathf.Cos(a) * 0.155f, 0), new Vector3(0.065f, 0.055f, 0.07f), crimp);
            }
        }

        static void Aji(Transform f)
        {
            var red = Mat(Paleta.Rojo, 0.55f); // el ají se ve brillante, como de verdad
            var green = M(Paleta.FichaVerde);
            var body = Caps(f, new Vector3(0, 0.27f, 0), new Vector3(0.15f, 0.23f, 0.15f), red);
            body.transform.localRotation = Quaternion.Euler(0, 0, 18);
            ConeObj(f, new Vector3(0.05f, 0.07f, 0), new Vector3(0.11f, 0.13f, 0.11f), red).transform.localRotation = Quaternion.Euler(0, 0, 160);
            Cyl(f, new Vector3(-0.065f, 0.53f, 0), new Vector3(0.07f, 0.03f, 0.07f), green);
            Cyl(f, new Vector3(-0.08f, 0.6f, 0), new Vector3(0.022f, 0.05f, 0.022f), green).transform.localRotation = Quaternion.Euler(0, 0, 15);
        }

        static void Micro(Transform f)
        {
            var glass = Mat(Paleta.FichaVidrio, Shiny);
            var white = M(Paleta.FichaBlanco);
            Box(f, new Vector3(0, 0.2f, 0), new Vector3(0.24f, 0.26f, 0.44f), M(Paleta.FichaAmarillo));
            Box(f, new Vector3(0, 0.27f, 0.02f), new Vector3(0.245f, 0.08f, 0.36f), glass);   // ventanas
            Box(f, new Vector3(0, 0.25f, -0.221f), new Vector3(0.19f, 0.1f, 0.01f), glass);   // parabrisas
            Box(f, new Vector3(0, 0.34f, 0), new Vector3(0.24f, 0.02f, 0.44f), white);         // techo
            Box(f, new Vector3(0, 0.37f, -0.12f), new Vector3(0.16f, 0.05f, 0.03f), M(Paleta.FichaNegro)); // letrero del recorrido
            Box(f, new Vector3(-0.08f, 0.12f, -0.222f), new Vector3(0.04f, 0.03f, 0.01f), white); // focos
            Box(f, new Vector3(0.08f, 0.12f, -0.222f), new Vector3(0.04f, 0.03f, 0.01f), white);
            var wheel = M(Paleta.FichaNegro);
            foreach (var z in new[] { -0.14f, 0.14f })
                foreach (var x in new[] { -0.12f, 0.12f })
                    Cyl(f, new Vector3(x, 0.06f, z), new Vector3(0.09f, 0.02f, 0.09f), wheel).transform.localRotation = Quaternion.Euler(0, 0, 90);
        }

        static void Horse(Transform f)
        {
            // caballo chileno, como el caballo del ajedrez: pedestal, cuello y cabeza
            var brown = M(Paleta.FichaCafe);
            var mane = M(Paleta.FichaMaderaOscura);
            Cyl(f, new Vector3(0, 0.06f, 0), new Vector3(0.28f, 0.06f, 0.28f), brown);
            Box(f, new Vector3(0, 0.26f, 0.02f), new Vector3(0.15f, 0.28f, 0.17f), brown).transform.localRotation = Quaternion.Euler(-12, 0, 0);
            Box(f, new Vector3(0, 0.45f, -0.06f), new Vector3(0.13f, 0.13f, 0.26f), brown).transform.localRotation = Quaternion.Euler(25, 0, 0);
            Box(f, new Vector3(0, 0.44f, 0.07f), new Vector3(0.045f, 0.24f, 0.07f), mane).transform.localRotation = Quaternion.Euler(-10, 0, 0); // crin
            Box(f, new Vector3(-0.035f, 0.55f, 0.03f), new Vector3(0.03f, 0.08f, 0.03f), brown);
            Box(f, new Vector3(0.035f, 0.55f, 0.03f), new Vector3(0.03f, 0.08f, 0.03f), brown);
            Ball(f, new Vector3(-0.066f, 0.47f, -0.07f), Vector3.one * 0.025f, M(Paleta.FichaNegro)); // ojos
            Ball(f, new Vector3(0.066f, 0.47f, -0.07f), Vector3.one * 0.025f, M(Paleta.FichaNegro));
            // rienda roja en el hocico
            Box(f, new Vector3(0, 0.43f, -0.13f), new Vector3(0.135f, 0.025f, 0.03f), M(Paleta.Rojo)).transform.localRotation = Quaternion.Euler(25, 0, 0);
        }

        static void Volcano(Transform f)
        {
            ConeObj(f, Vector3.zero, new Vector3(0.46f, 0.44f, 0.46f), M(Paleta.FichaRoca));
            ConeObj(f, new Vector3(0, 0.29f, 0), new Vector3(0.18f, 0.15f, 0.18f), M(Paleta.FichaBlanco));
            Ball(f, new Vector3(0, 0.45f, 0), new Vector3(0.12f, 0.06f, 0.12f), Mat(Paleta.FichaLava, 0.2f, Paleta.FichaLava));
            Ball(f, new Vector3(0.03f, 0.56f, 0), new Vector3(0.12f, 0.1f, 0.12f), M(Paleta.FichaHumo));
            Ball(f, new Vector3(-0.02f, 0.65f, 0.01f), new Vector3(0.09f, 0.08f, 0.09f), M(Color.Lerp(Paleta.FichaHumo, Paleta.FichaBlanco, 0.4f)));
        }

        static void Sailboat(Transform f)
        {
            var white = M(Paleta.FichaBlanco);
            // el casco va sobre una ola, así no flota en la peana
            Box(f, new Vector3(0, 0.02f, 0), new Vector3(0.2f, 0.04f, 0.46f), M(Paleta.IconoGota));
            Box(f, new Vector3(0, 0.09f, 0), new Vector3(0.14f, 0.1f, 0.42f), M(Paleta.FichaCafe));
            Box(f, new Vector3(0, 0.14f, 0), new Vector3(0.15f, 0.02f, 0.43f), white);
            Cyl(f, new Vector3(0, 0.37f, 0.02f), new Vector3(0.022f, 0.24f, 0.022f), M(Paleta.FichaMaderaOscura));
            Box(f, new Vector3(0, 0.38f, -0.06f), new Vector3(0.01f, 0.36f, 0.16f), white);           // vela mayor
            Box(f, new Vector3(0, 0.3f, 0.1f), new Vector3(0.01f, 0.22f, 0.1f), white);              // foque
            Box(f, new Vector3(0, 0.62f, 0.02f), new Vector3(0.01f, 0.05f, 0.09f), M(Paleta.Rojo));  // bandera
        }

        static void Guitar(Transform f)
        {
            var wood = M(Paleta.FichaMadera);
            var dark = M(Paleta.FichaMaderaOscura);
            Ball(f, new Vector3(0, 0.15f, 0), new Vector3(0.27f, 0.27f, 0.08f), wood);
            Ball(f, new Vector3(0, 0.31f, 0), new Vector3(0.2f, 0.2f, 0.08f), wood);
            Cyl(f, new Vector3(0, 0.22f, -0.042f), new Vector3(0.075f, 0.003f, 0.075f), M(Paleta.FichaNegro)).transform.localRotation = Quaternion.Euler(90, 0, 0);
            Box(f, new Vector3(0, 0.1f, -0.042f), new Vector3(0.09f, 0.02f, 0.01f), dark);           // puente
            Box(f, new Vector3(0, 0.5f, 0), new Vector3(0.045f, 0.28f, 0.03f), dark);
            Box(f, new Vector3(0, 0.67f, 0), new Vector3(0.075f, 0.08f, 0.035f), dark);
            // cinta roja amarrada al clavijero, como en las guitarras de fonda
            Box(f, new Vector3(0.05f, 0.6f, 0), new Vector3(0.03f, 0.12f, 0.01f), M(Paleta.Rojo)).transform.localRotation = Quaternion.Euler(0, 0, -15);
            Box(f, new Vector3(0.085f, 0.6f, 0), new Vector3(0.03f, 0.1f, 0.01f), M(Paleta.Rojo)).transform.localRotation = Quaternion.Euler(0, 0, -35);
        }

        static void Grapes(Transform f)
        {
            var grape = Mat(Paleta.FichaUva, 0.5f);
            int[] rows = { 1, 2, 3, 4 };
            float y = 0.08f;
            foreach (var n in rows)
            {
                for (int i = 0; i < n; i++)
                {
                    float x = (i - (n - 1) / 2f) * 0.09f;
                    Ball(f, new Vector3(x, y, (i % 2) * 0.03f - 0.015f), Vector3.one * 0.105f, grape);
                }
                y += 0.085f;
            }
            Cyl(f, new Vector3(0, 0.45f, 0), new Vector3(0.028f, 0.06f, 0.028f), M(Paleta.FichaMaderaOscura));
            Box(f, new Vector3(0.08f, 0.48f, 0), new Vector3(0.15f, 0.012f, 0.1f), M(Paleta.FichaVerde)).transform.localRotation = Quaternion.Euler(0, 20, 15);
        }

        static void Condor(Transform f)
        {
            var black = M(Paleta.FichaNegro);
            var white = M(Paleta.FichaBlanco);
            Ball(f, new Vector3(0, 0.05f, 0), new Vector3(0.24f, 0.14f, 0.2f), M(Paleta.FichaRoca)); // roca donde se posa
            Caps(f, new Vector3(0, 0.3f, 0), new Vector3(0.16f, 0.2f, 0.16f), black);
            // alas abiertas, con la punta blanca como el cóndor de verdad
            foreach (var s in new[] { -1f, 1f })
            {
                var wing = Box(f, new Vector3(0.18f * s, 0.36f, 0.02f), new Vector3(0.26f, 0.03f, 0.15f), black);
                wing.transform.localRotation = Quaternion.Euler(0, 0, 22 * s);
                var tip = Box(f, new Vector3(0.3f * s, 0.41f, 0.02f), new Vector3(0.06f, 0.032f, 0.15f), white);
                tip.transform.localRotation = Quaternion.Euler(0, 0, 22 * s);
            }
            Cyl(f, new Vector3(0, 0.45f, 0), new Vector3(0.12f, 0.025f, 0.12f), white); // collar blanco
            Ball(f, new Vector3(0, 0.52f, -0.02f), Vector3.one * 0.095f, M(Paleta.FichaPielCondor));
            ConeObj(f, new Vector3(0, 0.52f, -0.065f), new Vector3(0.032f, 0.065f, 0.032f), M(Paleta.FichaLana)).transform.localRotation = Quaternion.Euler(-100, 0, 0);
        }
    }
}
