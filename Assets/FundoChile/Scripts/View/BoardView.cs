// Tablero 3D: casillas, mazos al centro, banderas de dueño, casas, fichas animadas y dados.
using System;
using System.Collections.Generic;
using System.Linq;
using FundoChile.Core;
using TMPro;
using FundoChile.UI;
using UnityEngine;
using static FundoChile.Core.BoardData;
using static FundoChile.View.Kit;

namespace FundoChile.View
{
    public class BoardView : MonoBehaviour
    {
        public const float CORNER = 1.55f;
        public const float TOTAL = CORNER * 2 + 9; // 12.1
        public const float TOP = 0.06f;           // altura de la superficie de las casillas

        public event Action<int> SquareClicked;

        readonly Transform[] tiles = new Transform[40];
        readonly GameObject[] flags = new GameObject[40];
        readonly GameObject[] mortgageMarks = new GameObject[40];
        readonly TextMeshPro[] priceTexts = new TextMeshPro[40];
        readonly Dictionary<int, GameObject> buildings = new Dictionary<int, GameObject>();
        readonly Dictionary<int, string> buildingKey = new Dictionary<int, string>();
        readonly Dictionary<string, Piece> pieces = new Dictionary<string, Piece>();
        Transform piecesRoot, buildingsRoot;
        GameObject landedMark;
        Transform deckFortuna, deckCosas;
        DiceView dice;
        GameObject jailBars;

        GameState state;
        int lastLanded = -1;

        public Vector3 DeckPos(string deck) => (deck == "fortuna" ? deckFortuna : deckCosas).position + Vector3.up * 0.3f;
        public Vector3 ControlsAnchor => transform.TransformPoint(new Vector3(0, TOP, -1.55f));
        public bool Moving { get; private set; }

        class Piece
        {
            public GameObject go;
            public string token, color;
            public int disp = -1;
            public int pathId;
            public readonly List<PathStop> queue = new List<PathStop>();
            public float holdUntil, jumpAt;
            public Vector3 from, to;
            public float hopT = 1;
            public bool active;
        }

        // ---------- geometría ----------
        public static (int row, int col) GridPos(int i)
        {
            if (i <= 10) return (11, 11 - i);
            if (i <= 20) return (11 - (i - 10), 1);
            if (i <= 30) return (1, 1 + (i - 20));
            return (1 + (i - 30), 11);
        }

        static float AxisCenter(int n)
        {
            if (n == 1) return CORNER / 2;
            if (n == 11) return TOTAL - CORNER / 2;
            return CORNER + (n - 2) + 0.5f;
        }

        static float AxisSize(int n) => n == 1 || n == 11 ? CORNER : 1f;

        public static Vector3 Center(int i)
        {
            var (row, col) = GridPos(i);
            return new Vector3(AxisCenter(col) - TOTAL / 2, TOP, TOTAL / 2 - AxisCenter(row));
        }

        public Vector3 SquareWorld(int i) => transform.TransformPoint(Center(i));

        static string Side(int i)
        {
            if (i % 10 == 0) return "corner";
            if (i < 10) return "bottom";
            if (i < 20) return "left";
            if (i < 30) return "top";
            return "right";
        }

        // Hacia el centro del tablero desde cada lado.
        static Vector3 Inner(int i)
        {
            switch (Side(i))
            {
                case "bottom": return Vector3.forward;
                case "top": return Vector3.back;
                case "left": return Vector3.right;
                case "right": return Vector3.left;
                default: return -Center(i).normalized;
            }
        }

        // ---------- construcción ----------
        public void Build()
        {
            var t = transform;
            // marco de madera y fondo del tablero
            Box(t, new Vector3(0, -0.2f, 0), new Vector3(TOTAL + 0.7f, 0.4f, TOTAL + 0.7f), Mat(Paleta.MesaMadera, 0.35f));
            Box(t, new Vector3(0, -0.01f, 0), new Vector3(TOTAL + 0.1f, 0.06f, TOTAL + 0.1f), Mat(Paleta.MarcoTablero));
            // centro
            var felt = Box(t, new Vector3(0, 0.02f, 0), new Vector3(9f - 0.06f, 0.04f, 9f - 0.06f), Mat(Paleta.Pano));
            felt.name = "centro";
            BuildCenter(t);

            for (int i = 0; i < 40; i++) BuildTile(i);

            piecesRoot = new GameObject("fichas").transform;
            piecesRoot.SetParent(t, false);
            buildingsRoot = new GameObject("construcciones").transform;
            buildingsRoot.SetParent(t, false);

            landedMark = new GameObject("marca");
            landedMark.transform.SetParent(t, false);
            var ring = Cyl(landedMark.transform, Vector3.zero, new Vector3(0.95f, 0.004f, 0.95f), Mat(new Color(1f, 0.85f, 0.3f), 0.2f, new Color(0.9f, 0.6f, 0.1f)));
            ring.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            landedMark.SetActive(false);

            var diceGo = new GameObject("dados");
            diceGo.transform.SetParent(t, false);
            diceGo.transform.localPosition = new Vector3(0, TOP, 0.55f);
            dice = diceGo.AddComponent<DiceView>();
            dice.Build();
        }

        void BuildCenter(Transform t)
        {
            var title = Title3D(t, "FUNDO <color=" + Paleta.Html(Paleta.Rojo) + ">CHILE</color>", new Vector3(0.1f, 0.045f, 2.85f), 0.8f, Paleta.Azul, -6);
            title.richText = true;
            Text3D(t, "el juego de propiedades de norte a sur", new Vector3(0.1f, 0.045f, 2.1f), 0.22f, Paleta.TierraTexto, TextAnchor.MiddleCenter, FontStyle.Italic, -6);

            deckFortuna = BuildDeck(t, new Vector3(-2.35f, 0, 0.55f), -8, Paleta.Rojo, Paleta.RojoOscuro, "pregunta", "Fortuna");
            deckCosas = BuildDeck(t, new Vector3(2.35f, 0, 0.55f), 8, Paleta.Azul, Paleta.AzulOscuro, "estrella", "Cosas de Chile");

            BuildFlag(t, new Vector3(0, 0.042f, -3.6f), 1.35f);
        }

        // Bandera de Chile impresa sobre el paño, con las proporciones oficiales: largo y alto 3:2,
        // franja blanca y roja de igual alto, cuadro azul tan alto como la franja blanca (un tercio
        // del largo) y estrella blanca de cinco puntas al centro del cuadro, con diámetro igual a la
        // mitad del lado del cuadro.
        void BuildFlag(Transform t, Vector3 pos, float length)
        {
            float h = length * 2f / 3f, band = h / 2f, side = band;
            var flag = new GameObject("bandera").transform;
            flag.SetParent(t, false);
            flag.localPosition = pos;
            float x0 = -length / 2f, rim = 0.018f;
            // borde fino para que la franja blanca no se pierda contra el paño crema
            Box(flag, new Vector3(0, 0, 0), new Vector3(length + rim * 2, 0.004f, h + rim * 2), Mat(Paleta.MarcoTablero));
            Box(flag, new Vector3(0, 0.002f, band / 2f), new Vector3(length, 0.004f, band), Mat(Paleta.BlancoBandera));
            Box(flag, new Vector3(0, 0.002f, -band / 2f), new Vector3(length, 0.004f, band), Mat(Paleta.Rojo));
            var canton = new Vector3(x0 + side / 2f, 0, band / 2f);
            Box(flag, canton + new Vector3(0, 0.004f, 0), new Vector3(side, 0.004f, side), Mat(Paleta.AzulBandera));
            var starObj = MeshObj("estrella", flag, Star, Mat(Paleta.BlancoBandera), canton + new Vector3(0, 0.0082f, 0), Vector3.one * (side / 2f));
            starObj.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        // El dorso de cada mazo lleva el mismo ícono de sus casillas y de la carta en pantalla, en un sello blanco.
        Transform BuildDeck(Transform t, Vector3 pos, float yaw, Color top, Color edge, string icon, string label)
        {
            var d = new GameObject("mazo " + label).transform;
            d.SetParent(t, false);
            d.localPosition = pos;
            d.localRotation = Quaternion.Euler(0, yaw, 0);
            var rnd = new System.Random(label.GetHashCode());
            for (int k = 0; k < 9; k++)
            {
                var c = Box(d, new Vector3(0, 0.05f + k * 0.032f, 0), new Vector3(1.6f, 0.028f, 1.1f), k % 2 == 0 ? Mat(Paleta.CartaMazo) : Mat(edge));
                c.transform.localRotation = Quaternion.Euler(0, (float)(rnd.NextDouble() * 6 - 3), 0);
            }
            float h = 0.05f + 9 * 0.032f;
            Box(d, new Vector3(0, h, 0), new Vector3(1.6f, 0.02f, 1.1f), Mat(top, 0.4f));
            Box(d, new Vector3(0, h + 0.012f, 0), new Vector3(1.42f, 0.006f, 0.92f), Mat(edge, 0.4f));
            Cyl(d, new Vector3(0, h + 0.017f, 0.1f), new Vector3(0.56f, 0.002f, 0.56f), Mat(Color.white));
            TileIcons.Place(d, icon, new Vector3(0, h + 0.0195f, 0.1f), 0.53f);
            Title3D(d, label, new Vector3(0, h + 0.02f, -0.3f), 0.17f, Color.white, 0, false);
            var col = d.gameObject.AddComponent<BoxCollider>();
            col.center = new Vector3(0, h / 2, 0);
            col.size = new Vector3(1.6f, h, 1.1f);
            return d;
        }

        void BuildTile(int i)
        {
            var sq = SQUARES[i];
            var (row, col) = GridPos(i);
            float w = AxisSize(col), d = AxisSize(row);
            var c = Center(i);
            var tile = new GameObject("casilla " + i).transform;
            tile.SetParent(transform, false);
            tile.localPosition = new Vector3(c.x, 0, c.z);
            tiles[i] = tile;

            // todas las casillas del mismo papel: el color de la zona va solo en la franja y el tipo, en el ícono
            var body = Box(tile, new Vector3(0, 0.03f, 0), new Vector3(w - 0.04f, 0.06f, d - 0.04f), Mat(Paleta.Casilla), true);
            body.name = "casilla";
            var click = body.AddComponent<SquareClick>();
            click.Index = i;
            click.Board = this;

            var inner = Inner(i);
            string side = Side(i);
            float depth = side == "left" || side == "right" ? w : d; // largo hacia el centro
            float along = side == "left" || side == "right" ? d : w;

            if (sq.Type == "property")
            {
                var bandPos = inner * (depth / 2 - 0.17f) + Vector3.up * 0.075f;
                var bandSize = side == "left" || side == "right" ? new Vector3(0.3f, 0.03f, along - 0.06f) : new Vector3(along - 0.06f, 0.03f, 0.3f);
                Box(tile, bandPos, bandSize, Mat(GROUPS[sq.Group].Color, 0.3f));
            }

            if (side == "corner") BuildCorner(tile, i);
            else LayTileContent(tile, i, sq, w, d, inner);

            // bandera del dueño (se muestra cuando alguien la compra)
            if (sq.Buyable)
            {
                var f = new GameObject("bandera").transform;
                f.SetParent(tile, false);
                f.localPosition = -inner * (depth / 2 - 0.12f) + Perp(inner) * (along / 2 - 0.12f) + Vector3.up * TOP;
                Cyl(f, new Vector3(0, 0.17f, 0), new Vector3(0.02f, 0.17f, 0.02f), Mat(Paleta.Asta, 0.8f));
                var cloth = Box(f, new Vector3(0.09f, 0.29f, 0), new Vector3(0.16f, 0.1f, 0.01f), Mat(Paleta.Blanco));
                cloth.name = "tela";
                flags[i] = f.gameObject;
                f.gameObject.SetActive(false);

                var mm = Text3D(tile, "HIPOTECADA", Vector3.up * 0.1f, 0.13f, Paleta.SelloHipoteca, TextAnchor.MiddleCenter, FontStyle.Bold, side == "left" || side == "right" ? -12 : -12);
                mortgageMarks[i] = mm.gameObject;
                mm.gameObject.SetActive(false);
            }
        }

        static Vector3 Perp(Vector3 inner) => new Vector3(inner.z, 0, -inner.x);

        // Contenido de una casilla común. Todo se lee con el tablero de frente (texto sin girar): la franja
        // de la zona va en el borde que mira al centro y en el resto se apilan, centrados, el nombre, el ícono
        // y el precio. Las alturas se miden del texto real, así un nombre en dos líneas nunca pisa el ícono.
        const float NameSize = 0.14f, NameMinSize = 0.105f, PriceSize = 0.115f;

        void LayTileContent(Transform tile, int i, SquareInfo sq, float w, float d, Vector3 inner)
        {
            const float margin = 0.07f, bandReach = 0.36f, y = 0.065f, gap = 0.06f;
            float xMin = -w / 2 + margin, xMax = w / 2 - margin, zMin = -d / 2 + margin, zMax = d / 2 - margin;
            if (sq.Type == "property")
            {
                // la franja ocupa desde el borde de adentro hasta bandReach (ver BuildTile)
                if (inner.z > 0.5f) zMax = d / 2 - bandReach;
                else if (inner.z < -0.5f) zMin = -d / 2 + bandReach;
                else if (inner.x > 0.5f) xMax = w / 2 - bandReach;
                else xMin = -w / 2 + bandReach;
            }
            float width = xMax - xMin, height = zMax - zMin;
            float cx = (xMin + xMax) / 2, cz = (zMin + zMax) / 2;

            // nombre en Fredoka; si una sola palabra no cabe en el ancho, se achica en vez de cortarse
            var name = Title3D(tile, sq.Name, Vector3.zero, NameSize, Paleta.Tinta, 0, false);
            float longest = sq.Name.Split(' ').Max(word => name.GetPreferredValues(word).x);
            if (longest > width) name.fontSize = Mathf.Max(NameMinSize, NameSize * width / longest) * 10f;
            name.textWrappingMode = TextWrappingModes.Normal;
            float nameH = name.GetPreferredValues(sq.Name, width, 0).y;
            name.rectTransform.sizeDelta = new Vector2(width, nameH);

            string sub = sq.Price > 0 ? Fmt(sq.Price) : sq.Type == "tax" ? "Paga " + Fmt(sq.Amount) : null;
            TextMeshPro price = sub != null ? Text3D(tile, sub, Vector3.zero, PriceSize, Paleta.TextoPrecio, TextAnchor.MiddleCenter, FontStyle.Bold) : null;
            float priceH = price != null ? price.GetPreferredValues(sub).y : 0;

            // ícono del tipo de casilla, como una calcomanía impresa: lo más grande que quepa
            string icon = TileIcons.For(sq);
            float iconSize = 0;
            if (icon != null) iconSize = Mathf.Clamp(height - nameH - (price != null ? priceH + gap : 0) - gap, 0.28f, 0.46f);

            // sin ícono, el nombre y el precio quedan más separados
            float priceGap = icon != null ? gap : gap * 2.5f;
            float total = nameH + (icon != null ? gap + iconSize : 0) + (price != null ? priceGap + priceH : 0);
            float z = cz + total / 2;
            name.transform.localPosition = new Vector3(cx, y, z - nameH / 2);
            z -= nameH;
            if (icon != null)
            {
                z -= gap;
                TileIcons.Place(tile, icon, new Vector3(cx, 0.0625f, z - iconSize / 2), iconSize);
                z -= iconSize;
            }
            if (price != null)
            {
                z -= priceGap;
                price.transform.localPosition = new Vector3(cx, y, z - priceH / 2);
                priceTexts[i] = price;
            }
        }

        void BuildCorner(Transform tile, int i)
        {
            var dark = Paleta.Tinta;
            switch (i)
            {
                case 0:
                    Title3D(tile, "SALIDA", new Vector3(0, 0.065f, 0.25f), 0.3f, Paleta.Rojo, 45);
                    Text3D(tile, "cobra $200.000", new Vector3(0.05f, 0.065f, -0.05f), 0.12f, dark, TextAnchor.MiddleCenter, FontStyle.Normal, 45);
                    var arrow = MeshObj("flecha", tile, Pyramid, Mat(Paleta.Rojo, 0.4f), new Vector3(-0.35f, 0.06f, -0.45f), new Vector3(0.35f, 0.08f, 0.35f));
                    arrow.transform.localRotation = Quaternion.Euler(0, 0, 0);
                    Box(tile, new Vector3(0.1f, 0.08f, -0.45f), new Vector3(0.6f, 0.04f, 0.14f), Mat(Paleta.Rojo, 0.4f));
                    break;
                case 10:
                    // celda del calabozo en la esquina interior
                    var cell = new GameObject("celda").transform;
                    cell.SetParent(tile, false);
                    cell.localPosition = new Vector3(0.22f, TOP, 0.22f);
                    Box(cell, new Vector3(0, 0.005f, 0), new Vector3(1.0f, 0.01f, 1.0f), Mat(Paleta.CeldaCalabozo));
                    jailBars = new GameObject("barrotes");
                    jailBars.transform.SetParent(cell, false);
                    for (int k = 0; k < 6; k++)
                    {
                        float x = -0.45f + k * 0.18f;
                        Cyl(jailBars.transform, new Vector3(x, 0.22f, -0.48f), new Vector3(0.025f, 0.22f, 0.025f), Mat(Paleta.Barrotes, 0.7f));
                        Cyl(jailBars.transform, new Vector3(0.48f, 0.22f, x), new Vector3(0.025f, 0.22f, 0.025f), Mat(Paleta.Barrotes, 0.7f));
                    }
                    Title3D(tile, "CALABOZO", new Vector3(0.22f, 0.075f, 0.22f), 0.15f, dark, 45);
                    Text3D(tile, "solo de visita", new Vector3(-0.5f, 0.065f, -0.2f), 0.1f, dark, TextAnchor.MiddleCenter, FontStyle.Italic, 90);
                    break;
                case 20:
                    Title3D(tile, "FERIADO\nLARGO", new Vector3(0, 0.065f, -0.2f), 0.2f, Paleta.Feriado, -45);
                    // quitasol
                    Cyl(tile, new Vector3(0.3f, 0.28f, 0.32f), new Vector3(0.03f, 0.22f, 0.03f), Mat(Paleta.QuitasolPalo));
                    ConeObj(tile, new Vector3(0.3f, 0.45f, 0.32f), new Vector3(0.62f, 0.18f, 0.62f), Mat(Paleta.Oro, 0.3f));
                    Box(tile, new Vector3(-0.25f, 0.08f, 0.35f), new Vector3(0.45f, 0.03f, 0.22f), Mat(Paleta.Toalla));
                    break;
                case 30:
                    Title3D(tile, "CONTROL DE\nCARABINEROS", new Vector3(0, 0.065f, 0.15f), 0.15f, Paleta.Carabineros, 45);
                    Text3D(tile, "vas al calabozo", new Vector3(0.05f, 0.065f, -0.2f), 0.11f, dark, TextAnchor.MiddleCenter, FontStyle.Italic, 45);
                    // conos de tránsito
                    foreach (var p in new[] { new Vector3(-0.45f, 0.06f, -0.45f), new Vector3(0.45f, 0.06f, 0.45f) })
                    {
                        ConeObj(tile, p, new Vector3(0.16f, 0.26f, 0.16f), Mat(Paleta.Cono, 0.4f));
                        Box(tile, p + Vector3.up * 0.01f, new Vector3(0.2f, 0.02f, 0.2f), Mat(Paleta.ConoBase));
                    }
                    break;
            }
        }

        // Pequeños detalles del paisaje de cada zona.
        public void OnSquareClicked(int i) => SquareClicked?.Invoke(i);

        // ---------- estado ----------
        public void SetState(GameState s)
        {
            state = s;
            if (s == null)
            {
                // se salió de la partida: la próxima parte de cero (sin fichas en sus casillas viejas)
                foreach (var pc in pieces.Values) Destroy(pc.go);
                pieces.Clear();
                dice.ResetRoll();
                Moving = false;
                return;
            }
            for (int i = 0; i < 40; i++)
            {
                if (flags[i] == null) continue;
                var pr = s.PropAt(i);
                var owner = pr != null ? s.Get(pr.owner) : null;
                flags[i].SetActive(owner != null);
                if (owner != null) flags[i].transform.Find("tela").GetComponent<Renderer>().sharedMaterial = Mat(owner.color, 0.3f);
                mortgageMarks[i].SetActive(pr != null && pr.mortgaged);
                if (priceTexts[i] != null) priceTexts[i].gameObject.SetActive(pr == null);
            }
            // primero los dados: así las fichas leen el fin de esta tirada y no el de la anterior
            dice.Show(s.dice, s.rollId);
            SyncBuildings(s);
            SyncPieces(s);
            if (jailBars) jailBars.SetActive(true);
            // al tiro, no en el próximo paso: si no, por un instante parece que nada se mueve
            // y la tarjeta o la ventana de compra aparecen antes de tiempo
            RefreshMoving();
        }

        void SyncBuildings(GameState s)
        {
            var seen = new HashSet<int>();
            foreach (var kv in s.props)
            {
                int i = kv.Key;
                if (SQUARES[i].Type != "property" || kv.Value.houses == 0) continue;
                seen.Add(i);
                string key = kv.Value.houses.ToString();
                if (buildingKey.TryGetValue(i, out var k) && k == key) continue;
                if (buildings.TryGetValue(i, out var old)) Destroy(old);
                buildings[i] = MakeBuildings(i, kv.Value.houses);
                buildingKey[i] = key;
            }
            foreach (var i in buildings.Keys.ToList())
            {
                if (seen.Contains(i)) continue;
                Destroy(buildings[i]);
                buildings.Remove(i);
                buildingKey.Remove(i);
            }
        }

        GameObject MakeBuildings(int i, int houses)
        {
            var root = new GameObject("casas " + i).transform;
            root.SetParent(buildingsRoot, false);
            var inner = Inner(i);
            var (row, col) = GridPos(i);
            float depth = Side(i) == "left" || Side(i) == "right" ? AxisSize(col) : AxisSize(row);
            root.localPosition = Center(i) + inner * (depth / 2 - 0.17f) + Vector3.up * 0.03f;
            root.localRotation = Quaternion.LookRotation(inner);
            if (houses == 5)
            {
                Box(root, new Vector3(0, 0.22f, 0), new Vector3(0.36f, 0.4f, 0.24f), Mat(Paleta.Edificio, 0.4f));
                Box(root, new Vector3(0, 0.44f, 0), new Vector3(0.4f, 0.05f, 0.28f), Mat(Paleta.RojoProfundo));
                for (int y = 0; y < 3; y++)
                    Box(root, new Vector3(0, 0.1f + y * 0.11f, -0.121f), new Vector3(0.28f, 0.04f, 0.005f), Mat(Paleta.VentanaEdificio, 0.2f, new Color(0.4f, 0.3f, 0.1f)));
            }
            else
            {
                for (int h = 0; h < houses; h++)
                {
                    float off = (h - (houses - 1) / 2f) * 0.21f;
                    var hs = new GameObject("casa").transform;
                    hs.SetParent(root, false);
                    hs.localPosition = new Vector3(off, 0, 0);
                    Box(hs, new Vector3(0, 0.07f, 0), new Vector3(0.15f, 0.14f, 0.15f), Mat(Paleta.VerdeCasas, 0.3f));
                    RoofObj(hs, new Vector3(0, 0.14f, 0), new Vector3(0.18f, 0.1f, 0.18f), Mat(Paleta.TechoCasa, 0.3f));
                }
            }
            root.gameObject.AddComponent<PopIn>();
            return root.gameObject;
        }

        void SyncPieces(GameState s)
        {
            foreach (var p in s.players)
            {
                if (!pieces.TryGetValue(p.id, out var pc))
                {
                    // ¿se reconectó con otro id? reutiliza la ficha del mismo token
                    var existing = pieces.FirstOrDefault(kv => kv.Value.token == p.token && s.Get(kv.Key) == null);
                    if (existing.Value != null)
                    {
                        pc = existing.Value;
                        pieces.Remove(existing.Key);
                        pieces[p.id] = pc;
                    }
                }
                if (pc == null || pc.token != p.token || pc.color != p.color)
                {
                    if (pc != null) Destroy(pc.go);
                    var go = TokenFactory.Build(p.token, Hex(p.color), piecesRoot);
                    go.name = "ficha " + p.name;
                    int disp = pc != null ? pc.disp : p.pos;
                    pc = new Piece { go = go, token = p.token, color = p.color, disp = disp, pathId = s.path != null ? s.path.id : 0 };
                    pieces[p.id] = pc;
                    go.transform.localPosition = Center(disp);
                }
                pc.go.SetActive(!p.bankrupt);
                if (s.path != null && s.path.player == p.id && s.path.id != pc.pathId)
                {
                    pc.pathId = s.path.id;
                    pc.queue.Clear();
                    pc.queue.AddRange(s.path.stops.Select(x => new PathStop { pos = x.pos, card = x.card, jump = x.jump }));
                    pc.holdUntil = dice.BusyUntil; // la ficha parte cuando los dados se detienen
                }
            }
            foreach (var id in pieces.Keys.ToList())
            {
                if (s.Get(id) != null) continue;
                Destroy(pieces[id].go);
                pieces.Remove(id);
            }
        }

        // Posición de la ficha que va avanzando (la del jugador de turno si hay varias).
        public bool MovingPiecePos(out Vector3 world)
        {
            world = default;
            if (state == null) return false;
            var cur = state.Current;
            Piece best = null;
            foreach (var p in state.players)
            {
                if (p.bankrupt || !pieces.TryGetValue(p.id, out var pc)) continue;
                bool moving = pc.disp != p.pos || pc.queue.Count > 0 || pc.hopT < 1;
                if (!moving) continue;
                if (best == null || (cur != null && p.id == cur.id)) best = pc;
            }
            if (best == null) return false;
            world = best.go.transform.position;
            return true;
        }

        // la tarjeta tarda CardLiftSeconds en levantarse y darse vuelta; después quedan CardReadSeconds para leerla
        // antes de que la ficha siga (si la tarjeta la mueve)
        public const float CardLiftSeconds = 1.1f;
        public const float CardHoldSeconds = CARD_HOLD_MS / 1000f; // levantar + 2 s de lectura (mismo valor que usa el motor)

        public bool DiceRolling => dice != null && dice.Rolling;
        public Vector3 DiceCenter => dice.Center;

        public int DisplayedPos(string playerId) => pieces.TryGetValue(playerId, out var p) ? p.disp : -1;

        // true cuando la ficha ya aterrizó (salto terminado) en esa casilla
        public bool Arrived(string playerId, int pos) => pieces.TryGetValue(playerId, out var p) && p.disp == pos && p.hopT >= 1;

        float stepTimer;

        void Update()
        {
            if (state == null) return;
            stepTimer += Time.deltaTime;
            float stepS = STEP_MS / 1000f;
            if (stepTimer >= stepS)
            {
                stepTimer -= stepS;
                if (stepTimer > stepS) stepTimer = 0;
                StepAll();
            }
            UpdatePieceTransforms();
            RefreshMoving();

            int landed = state.lastLanded ?? -1;
            bool show = landed >= 0 && !Moving && state.status == "playing";
            landedMark.SetActive(show);
            if (show)
            {
                landedMark.transform.localPosition = Center(landed) + Vector3.up * 0.003f;
                float s = 1 + Mathf.Sin(Time.time * 4) * 0.05f;
                var (row, col) = GridPos(landed);
                landedMark.transform.localScale = new Vector3(AxisSize(col) * s, 1, AxisSize(row) * s);
            }
            lastLanded = landed;
        }

        // Sigue las paradas de la jugada casilla por casilla.
        void StepAll()
        {
            float now = Time.time;
            foreach (var p in state.players)
            {
                if (!pieces.TryGetValue(p.id, out var pc)) continue;
                if (p.bankrupt)
                {
                    pc.disp = p.pos;
                    pc.queue.Clear();
                    continue;
                }
                // por partes: mientras los dados están en el aire (o mostrando el resultado) ninguna ficha se mueve
                // y cada salto termina de aterrizar antes de que parta el siguiente
                if (dice.Rolling || now < pc.holdUntil || pc.hopT < 1) continue;
                PathStop stop = pc.queue.Count > 0 ? pc.queue[0] : null;
                int target = stop != null ? stop.pos : p.pos;
                if (pc.disp == target)
                {
                    if (stop != null)
                    {
                        pc.queue.RemoveAt(0);
                        // espera a que la tarjeta se levante, se lea y se cierre antes de seguir viajando
                        if (stop.card && pc.queue.Count > 0) pc.holdUntil = now + CardHoldSeconds;
                    }
                    continue;
                }
                bool jump = stop != null ? stop.jump : p.inJail && p.pos == JAIL_POS;
                if (jump)
                {
                    if (pc.jumpAt == 0) pc.jumpAt = now + JUMP_MS / 1000f;
                    else if (now >= pc.jumpAt)
                    {
                        pc.jumpAt = 0;
                        MovePiece(pc, target, true);
                    }
                    continue;
                }
                int fwd = ((target - pc.disp) % 40 + 40) % 40;
                int next;
                if (fwd >= 37) next = (pc.disp + 39) % 40;
                else next = (pc.disp + (fwd > 12 ? 2 : 1)) % 40;
                if (fwd == 1 || (fwd > 12 && fwd == 2)) next = target;
                MovePiece(pc, next, false);
            }
            RefreshMoving();
        }

        // "en movimiento" incluye los dados y el último salto en el aire: nada aparece hasta que la ficha aterriza
        void RefreshMoving()
        {
            Moving = dice.Rolling || state.players.Any(p => !p.bankrupt && pieces.TryGetValue(p.id, out var pc) && (pc.disp != p.pos || pc.queue.Count > 0 || pc.hopT < 1));
        }

        // registro de la secuencia (solo lo activa la prueba automática)
        public static bool Trace;
        public static void Log(string what) { if (Trace) Debug.Log($"[flujo] {Time.time:0.00} {what}"); }

        void MovePiece(Piece pc, int to, bool jump)
        {
            Log($"ficha {pc.go.name} {pc.disp}->{to}{(jump ? " (salto)" : "")}");
            pc.from = pc.go.transform.localPosition;
            pc.disp = to;
            pc.hopT = 0;
            pc.active = jump;
        }

        void UpdatePieceTransforms()
        {
            // reparte las fichas que comparten casilla
            var groups = new Dictionary<int, List<string>>();
            foreach (var p in state.players)
            {
                if (p.bankrupt || !pieces.ContainsKey(p.id)) continue;
                int d = pieces[p.id].disp;
                if (!groups.TryGetValue(d, out var l)) groups[d] = l = new List<string>();
                l.Add(p.id);
            }
            var cur = state.Current;
            foreach (var p in state.players)
            {
                if (!pieces.TryGetValue(p.id, out var pc) || p.bankrupt) continue;
                var g = groups[pc.disp];
                int k = g.IndexOf(p.id);
                var target = Center(pc.disp);
                if (pc.disp == JAIL_POS && p.inJail) target += new Vector3(0.22f, 0, 0.22f);
                else if (pc.disp == JAIL_POS) target += new Vector3(-0.45f, 0, -0.45f);
                if (g.Count > 1)
                {
                    float a = k / (float)g.Count * Mathf.PI * 2 + 0.6f;
                    target += new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * 0.24f;
                }
                var t = pc.go.transform;
                if (pc.hopT < 1)
                {
                    float dur = pc.active ? 0.55f : STEP_MS / 1000f * 0.95f;
                    pc.hopT = Mathf.Min(1, pc.hopT + Time.deltaTime / dur);
                    var pos = Vector3.Lerp(pc.from, target, Smooth(pc.hopT));
                    pos.y += Mathf.Sin(pc.hopT * Mathf.PI) * (pc.active ? 1.2f : 0.28f);
                    t.localPosition = pos;
                }
                else t.localPosition = Vector3.Lerp(t.localPosition, target, 1 - Mathf.Exp(-Time.deltaTime * 12));
                bool isCur = cur != null && cur.id == p.id && state.status == "playing";
                float bob = isCur && !Moving ? (Mathf.Sin(Time.time * 3) * 0.5f + 0.5f) * 0.08f : 0;
                var fig = t.Find("figura");
                if (fig) fig.localPosition = new Vector3(0, 0.07f + bob, 0);
                float scale = isCur ? 1.12f : 1f;
                t.localScale = Vector3.Lerp(t.localScale, Vector3.one * scale * 1.15f, Time.deltaTime * 6);
                // mira hacia donde avanza
                if (pc.hopT < 1)
                {
                    var dir = target - pc.from;
                    dir.y = 0;
                    if (dir.sqrMagnitude > 0.001f) t.localRotation = Quaternion.Slerp(t.localRotation, Quaternion.LookRotation(-dir), Time.deltaTime * 10);
                }
                else t.localRotation = Quaternion.Slerp(t.localRotation, Quaternion.identity, Time.deltaTime * 4);
            }
        }

        static float Smooth(float x) => x * x * (3 - 2 * x);
    }

    public class SquareClick : MonoBehaviour
    {
        public int Index;
        public BoardView Board;
    }

    // Aparece con un pequeño rebote (casas nuevas).
    public class PopIn : MonoBehaviour
    {
        float t;
        Vector3 target;

        void Awake()
        {
            target = transform.localScale;
            transform.localScale = Vector3.zero;
        }

        void Update()
        {
            t += Time.deltaTime * 3f;
            float s = t >= 1 ? 1 : 1 + Mathf.Sin(t * Mathf.PI) * 0.3f * (1 - t);
            transform.localScale = target * Mathf.Min(1, t) * s;
            if (t >= 1)
            {
                transform.localScale = target;
                Destroy(this);
            }
        }
    }
}
