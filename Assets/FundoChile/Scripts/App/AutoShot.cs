// Modo de prueba automática (solo con argumentos): FundoChile.exe -fcshots <carpeta>
// Saca capturas del inicio, la sala y una partida contra la máquina, y cierra el juego.
using System;
using System.Collections;
using System.IO;
using FundoChile.Core;
using UnityEngine;

namespace FundoChile.App
{
    public class AutoShot : MonoBehaviour
    {
        string dir;
        int followShots;

        public static void MaybeStart(GameApp app)
        {
            var args = Environment.GetCommandLineArgs();
            int k = Array.IndexOf(args, "-fcshots");
            if (k < 0 || k + 1 >= args.Length) return;
            var a = app.gameObject.AddComponent<AutoShot>();
            a.dir = args[k + 1];
        }

        IEnumerator Start()
        {
            Directory.CreateDirectory(dir);
            var app = GameApp.I;
            FundoChile.View.BoardView.Trace = true;
            yield return new WaitForSeconds(0.45f);
            yield return Shot("0-intro-a");
            yield return new WaitForSeconds(1.2f);
            yield return Shot("0-intro-b");
            while (FundoChile.UI.Intro.Playing) yield return null;
            yield return new WaitForSeconds(1f);
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-fconline") >= 0)
            {
                app.CreateRoom("PruebaUnity");
                yield return new WaitForSeconds(8f);
                Debug.Log("[online] sala=" + app.Room + " estado=" + (app.State != null ? app.State.status + " jugadores=" + app.State.players.Count : "null"));
                yield return Shot("online-sala");
                Application.Quit();
                yield break;
            }
            yield return Shot("1-inicio");
            app.PlayPractice("Jugadora con un nombre bien largo", 3);
            yield return new WaitForSeconds(1.5f);
            yield return Shot("2-sala");
            app.Act("start");
            yield return new WaitForSeconds(1.5f);
            yield return Shot("3-partida");
            // cuadros seguidos con la cámara quieta, para revisar que nada parpadee
            yield return new WaitForSeconds(2.5f);
            for (int f = 0; f < 6; f++) yield return Shot("parpadeo-" + f);
            // juega solo unos turnos: compra todo lo que pueda
            StartCoroutine(WatchCard());
            float until = Time.time + 120;
            int n = 4;
            float next = Time.time + 8;
            while (Time.time < until)
            {
                var s = app.State;
                var me = app.Me;
                if (s != null && me != null && s.status == "playing" && s.Current?.id == me.id && !app.Board.Moving && !app.Screens.RevealBusy)
                {
                    if (s.phase == "roll")
                    {
                        app.Act("roll", null, true);
                        if (followShots < 1)
                        {
                            followShots++;
                            // secuencia completa de una jugada: dados, resultado, ficha avanzando
                            for (int f = 0; f < 16; f++)
                            {
                                yield return new WaitForSeconds(0.5f);
                                yield return Shot("jugada-" + f);
                                Debug.Log($"[jugada] {f} dados={app.Board.DiceRolling} moviendo={app.Board.Moving} pos={app.State.Get(app.MyId).pos} visible={app.Board.DisplayedPos(app.MyId)}");
                            }
                        }
                    }
                    else if (s.phase == "buy") app.Act(me.money >= BoardData.SQUARES[s.pending.square].Price ? "buy" : "pass", null, true);
                    else if (s.phase == "end" && me.money >= 0) app.Act("endTurn", null, true);
                }
                if (Time.time > next)
                {
                    next = Time.time + 9;
                    yield return Shot((n++) + "-juego");
                }
                yield return new WaitForSeconds(0.7f);
            }
            app.Cam.TopView();
            yield return new WaitForSeconds(2.5f);
            yield return Shot("aerea");
            app.Cam.ResetView();
            yield return new WaitForSeconds(1.5f);
            app.Screens.Hud.OpenSquare(39);
            yield return new WaitForSeconds(0.8f);
            yield return Shot((n++) + "-casilla");
            Application.Quit();
        }

        // la primera tarjeta de Fortuna / Cosas de Chile: cuadros seguidos para revisar el orden
        // (llega la ficha, se levanta la tarjeta, 2 s de lectura, la ficha sigue)
        IEnumerator WatchCard()
        {
            int b0 = FundoChile.UI.Hud.BannersShown;
            while (FundoChile.UI.Hud.BannersShown == b0) yield return null;
            yield return new WaitForSeconds(0.5f);
            yield return Shot("cartel-turno");
            int c0 = FundoChile.UI.Hud.CardsShown;
            while (FundoChile.UI.Hud.CardsShown == c0) yield return null;
            for (int f = 0; f < 10; f++)
            {
                yield return Shot("tarjeta-" + f);
                yield return new WaitForSeconds(0.45f);
            }
        }

        IEnumerator Shot(string name)
        {
            yield return new WaitForEndOfFrame();
            var tex = new Texture2D(Screen.width, Screen.height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, Screen.width, Screen.height), 0, 0);
            tex.Apply();
            File.WriteAllBytes(Path.Combine(dir, name + ".png"), tex.EncodeToPNG());
            Destroy(tex);
            yield return null;
        }
    }
}
