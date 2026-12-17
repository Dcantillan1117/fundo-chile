// Modo de prueba (solo con argumentos): FundoChile.exe -fcvitrina <carpeta>
// Abre una partida de práctica y saca una captura de cada ventana y carta del juego, sin esperar a que
// salgan jugando: casillas, intercambio, confirmación, oferta recibida, subasta, Fortuna y Cosas de Chile.
// Sirve para revisar el diseño de todo de una vez. Las propiedades, la oferta y la subasta que se ven son
// de mentira: solo se ponen en la pantalla, la partida no cambia.
// Para capturas grandes: -screen-width 1920 -screen-height 1080 -screen-fullscreen 0
using System;
using System.Collections;
using System.IO;
using System.Linq;
using FundoChile.Core;
using UnityEngine;

namespace FundoChile.App
{
    public class Vitrina : MonoBehaviour
    {
        string dir;

        public static void MaybeStart(GameApp app)
        {
            var args = Environment.GetCommandLineArgs();
            int k = Array.IndexOf(args, "-fcvitrina");
            if (k < 0 || k + 1 >= args.Length) return;
            app.gameObject.AddComponent<Vitrina>().dir = args[k + 1];
        }

        IEnumerator Start()
        {
            Directory.CreateDirectory(dir);
            var app = GameApp.I;
            while (FundoChile.UI.Intro.Playing) yield return null;
            yield return new WaitForSeconds(1f);
            yield return Shot("01-inicio");
            app.Screens.OpenOptions(); yield return Pause(); yield return Shot("01b-opciones");
            app.Screens.CloseOptions();
            app.PlayPractice("Prueba", 3);
            yield return new WaitForSeconds(1.5f);
            yield return Shot("02-sala");
            app.Act("start");

            // espera a que sea el turno de uno, con los dados por tirar y nada moviéndose
            float giveUp = Time.time + 90;
            while (Time.time < giveUp)
            {
                var st = app.State;
                if (st != null && st.status == "playing" && st.Current?.id == app.MyId && st.phase == "roll"
                    && !app.Board.Moving && !app.Screens.RevealBusy) break;
                yield return new WaitForSeconds(0.3f);
            }
            yield return new WaitForSeconds(2f);
            var s = app.State;
            var hud = app.Screens.Hud;
            var bots = s.players.Where(p => p.id != app.MyId).ToList();

            // propiedades de mentira para ver la mano, una hipotecada y una con casas
            s.props[1] = new Prop { owner = app.MyId, houses = 2 };
            s.props[3] = new Prop { owner = app.MyId, mortgaged = true, laps = 1 };
            s.props[5] = new Prop { owner = app.MyId };
            s.props[39] = new Prop { owner = bots[0].id, houses = 5 };
            s.props[37] = new Prop { owner = bots[0].id };
            hud.Refresh();
            yield return new WaitForSeconds(0.6f);
            yield return Shot("03-partida");
            app.Cam.TopView();
            yield return new WaitForSeconds(2.5f);
            yield return Shot("03b-tablero-aereo");
            app.Cam.ResetView();
            yield return new WaitForSeconds(2f);

            // los íconos de las casillas, uno por archivo, para revisarlos de cerca
            foreach (var icon in new[] { "ancla", "ampolleta", "gota", "pregunta", "estrella", "auto", "monedas" })
                File.WriteAllBytes(Path.Combine(dir, "icono-" + icon + ".png"), FundoChile.View.TileIcons.Texture(icon).EncodeToPNG());

            yield return Pieces(app);

            hud.OpenSquare(1); yield return Pause(); yield return Shot("04-casilla-propiedad");
            hud.OpenSquare(5); yield return Pause(); yield return Shot("05-casilla-puerto");
            hud.OpenSquare(12); yield return Pause(); yield return Shot("06-casilla-servicio");
            hud.OpenSquare(4); yield return Pause(); yield return Shot("07-casilla-impuesto");
            hud.OpenTrade(); yield return Pause(); yield return Shot("08-intercambio");
            hud.Confirm("¿Quieres rendirte? Tus propiedades vuelven al banco.", () => { });
            yield return Pause(); yield return Shot("09-confirmar");
            hud.CloseModal();

            s.trade = new Trade { from = bots[0].id, to = app.MyId };
            s.trade.give.money = 150;
            s.trade.give.props.Add(37);
            s.trade.get.props.Add(1);
            hud.Refresh();
            yield return Pause(); yield return Shot("10-oferta-recibida");
            s.trade = null;
            hud.Refresh();

            s.auction = new Auction { square = 6, seller = bots[1].id, min = 50, bid = 80, bidder = bots[2].id, endsAt = app.Backend.Now() + 15000 };
            s.auction.passed.Add(bots[0].id);
            yield return new WaitForSeconds(1f);
            yield return Shot("11-subasta");
            s.auction = null;
            yield return new WaitForSeconds(0.5f);

            hud.ShowCard("fortuna", "Fortuna", "Ganaste el concurso de cueca del colegio. Cobra el premio.", "Le salió a Prueba", "$50.000", 6);
            yield return new WaitForSeconds(0.45f);
            yield return Shot("12a-carta-dorso"); // todavía en vuelo, mostrando el dorso
            yield return new WaitForSeconds(1.15f);
            yield return Shot("12-carta-fortuna");
            yield return new WaitForSeconds(5f);
            hud.ShowCard("cosas", "Cosas de Chile", "Se cortó la luz en todo el barrio por el temporal. Paga la reparación de tus casas: $25.000 por casa.", "Le salió a Prueba", null, 6);
            yield return new WaitForSeconds(1.6f);
            yield return Shot("13-carta-cosas");
            yield return new WaitForSeconds(1f);
            Application.Quit();
        }

        static IEnumerator Pause() { yield return new WaitForSeconds(0.8f); }

        // Las 12 fichas en dos filas y, delante, 1 a 4 casas y el edificio, sobre el paño del centro, vistas de
        // cerca con una cámara propia y sin la interfaz encima. Después se borra todo.
        IEnumerator Pieces(GameApp app)
        {
            var board = app.Board.transform;
            var root = new GameObject("vitrina piezas").transform;
            root.SetParent(board, false);
            root.localPosition = new Vector3(0, 0.04f, -1.6f);
            for (int k = 0; k < BoardData.TOKENS.Length; k++)
            {
                int row = k / 6, col = k % 6;
                var color = FundoChile.View.Kit.Hex(BoardData.COLORS[k % BoardData.COLORS.Length]);
                var tok = FundoChile.View.TokenFactory.Build(BoardData.TOKENS[k], color, root);
                tok.transform.localPosition = new Vector3((col - 2.5f) * 0.72f + row * 0.36f, 0, 0.55f - row * 0.75f);
                tok.transform.localRotation = Quaternion.Euler(0, 20, 0); // de frente a la cámara (miran hacia -Z), un poco giradas
            }
            for (int n = 1; n <= 5; n++)
            {
                var b = new GameObject("casas " + n).transform;
                b.SetParent(root, false);
                b.localPosition = new Vector3(new[] { -2.6f, -1.75f, -0.65f, 0.65f, 2.1f }[n - 1], 0, -1.25f);
                FundoChile.View.BuildingFactory.Make(b, n);
            }

            var main = Camera.main;
            var cam = new GameObject("camara vitrina").AddComponent<Camera>();
            cam.CopyFrom(main);
            cam.depth = main.depth + 10;
            cam.usePhysicalProperties = false;
            cam.fieldOfView = 26;
            cam.transform.position = board.TransformPoint(new Vector3(0, 3.6f, -8.6f));
            cam.transform.LookAt(board.TransformPoint(new Vector3(0, 0.2f, -2.0f)));
            var canvases = FindObjectsByType<Canvas>(FindObjectsSortMode.None).Where(c => c.enabled && c.renderMode == RenderMode.ScreenSpaceOverlay).ToList();
            foreach (var c in canvases) c.enabled = false;
            yield return new WaitForSeconds(0.8f);
            yield return Shot("03c-fichas-y-casas");
            foreach (var c in canvases) c.enabled = true;
            Destroy(cam.gameObject);
            Destroy(root.gameObject);
            yield return new WaitForSeconds(0.5f);
        }

        IEnumerator Shot(string name)
        {
            yield return new WaitForEndOfFrame();
            var tex = new Texture2D(Screen.width, Screen.height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, Screen.width, Screen.height), 0, 0);
            tex.Apply();
            File.WriteAllBytes(Path.Combine(dir, name + ".png"), tex.EncodeToPNG());
            Destroy(tex);
            Debug.Log("[vitrina] " + name);
        }
    }
}
