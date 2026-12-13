// Casas y edificio que se construyen sobre la franja de una propiedad.
// Casa: casita chilena de muros verdes (el mismo verde de "2 casas" en las tarjetas), techo de tejas,
// puerta de madera, una ventana iluminada y chimenea. Edificio: bloque rojo de cuatro pisos con zócalo y
// cornisa claros, ventanas iluminadas por los cuatro lados y la puerta abajo.
// El frente (puerta) mira hacia -Z: quien lo arma lo gira para que mire hacia afuera del tablero.
using FundoChile.UI;
using UnityEngine;
using static FundoChile.View.Kit;

namespace FundoChile.View
{
    public static class BuildingFactory
    {
        public const float HouseSpacing = 0.21f; // distancia entre casas vecinas en la misma franja

        // Arma 1 a 4 casas en fila (a lo largo de X) o, con 5, el edificio. Todo cuelga de parent.
        public static void Make(Transform parent, int houses)
        {
            if (houses >= 5)
            {
                Building(parent);
                return;
            }
            for (int h = 0; h < houses; h++)
            {
                var hs = new GameObject("casa").transform;
                hs.SetParent(parent, false);
                hs.localPosition = new Vector3((h - (houses - 1) / 2f) * HouseSpacing, 0, 0);
                House(hs);
            }
        }

        static Material Glow => Mat(Paleta.VentanaEdificio, 0.2f, Paleta.VentanaEdificio * 0.45f);

        static void House(Transform t)
        {
            var walls = Mat(Paleta.VerdeCasas, 0.3f);
            Box(t, new Vector3(0, 0.065f, 0), new Vector3(0.15f, 0.13f, 0.14f), walls);
            RoofObj(t, new Vector3(0, 0.13f, 0), new Vector3(0.19f, 0.09f, 0.18f), Mat(Paleta.TechoCasa, 0.3f));
            Box(t, new Vector3(0.045f, 0.2f, 0.035f), new Vector3(0.025f, 0.06f, 0.025f), Mat(Paleta.Cornisa, 0.3f)); // chimenea
            Box(t, new Vector3(-0.03f, 0.035f, -0.071f), new Vector3(0.036f, 0.07f, 0.004f), Mat(Paleta.PuertaCasa, 0.3f));
            Box(t, new Vector3(0.035f, 0.075f, -0.071f), new Vector3(0.034f, 0.032f, 0.004f), Glow);
        }

        static void Building(Transform t)
        {
            const float w = 0.34f, d = 0.24f, h = 0.5f;
            var trim = Mat(Paleta.Cornisa, 0.3f);
            Box(t, new Vector3(0, h / 2, 0), new Vector3(w, h, d), Mat(Paleta.Edificio, 0.35f));
            Box(t, new Vector3(0, 0.02f, 0), new Vector3(w + 0.02f, 0.04f, d + 0.02f), trim);         // zócalo
            Box(t, new Vector3(0, h + 0.015f, 0), new Vector3(w + 0.04f, 0.03f, d + 0.04f), trim);   // cornisa
            Box(t, new Vector3(0, h + 0.045f, 0.02f), new Vector3(0.12f, 0.03f, 0.1f), Mat(Paleta.RojoProfundo, 0.3f)); // sala de máquinas

            // cuatro pisos de ventanas: tres al frente y atrás, dos a cada lado
            var glow = Glow;
            for (int floor = 0; floor < 4; floor++)
            {
                float y = 0.1f + floor * 0.105f;
                if (floor > 0)
                    for (int k = -1; k <= 1; k++)
                    {
                        Box(t, new Vector3(k * 0.1f, y, -d / 2 - 0.002f), new Vector3(0.055f, 0.06f, 0.004f), glow);
                        Box(t, new Vector3(k * 0.1f, y, d / 2 + 0.002f), new Vector3(0.055f, 0.06f, 0.004f), glow);
                    }
                foreach (var z in new[] { -0.05f, 0.05f })
                {
                    Box(t, new Vector3(-w / 2 - 0.002f, y, z), new Vector3(0.004f, 0.06f, 0.05f), glow);
                    Box(t, new Vector3(w / 2 + 0.002f, y, z), new Vector3(0.004f, 0.06f, 0.05f), glow);
                }
            }
            // planta baja: puerta al centro y dos vitrinas
            Box(t, new Vector3(0, 0.08f, -d / 2 - 0.003f), new Vector3(0.06f, 0.09f, 0.006f), Mat(Paleta.PuertaCasa, 0.3f));
            Box(t, new Vector3(-0.1f, 0.1f, -d / 2 - 0.002f), new Vector3(0.06f, 0.06f, 0.004f), glow);
            Box(t, new Vector3(0.1f, 0.1f, -d / 2 - 0.002f), new Vector3(0.06f, 0.06f, 0.004f), glow);
        }
    }
}
