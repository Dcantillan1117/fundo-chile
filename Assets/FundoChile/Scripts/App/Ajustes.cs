// Opciones del jugador que se guardan entre partidas (PlayerPrefs): modo de pantalla, resolución y volumen.
// La primera vez el juego parte sin bordes y a la resolución del monitor.
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace FundoChile.App
{
    public static class Ajustes
    {
        const string KModo = "fc:pantalla-modo", KAncho = "fc:pantalla-ancho", KAlto = "fc:pantalla-alto";
        const string KSonidos = "fc:vol-sonidos", KMusica = "fc:vol-musica";

        public enum Modo { Ventana, Completa, SinBordes }
        public static readonly string[] NombresModo = { "En ventana", "Pantalla completa", "Sin bordes" };

        // ---------- volumen (0 a 1) ----------
        // Cambia mientras se arrastra la barra; se guarda en disco al cerrar Opciones (y al salir del juego).
        // Dados, campanita de las ofertas y demás efectos.
        public static float Sonidos
        {
            get => PlayerPrefs.GetFloat(KSonidos, 0.8f);
            set { PlayerPrefs.SetFloat(KSonidos, Mathf.Clamp01(value)); }
        }

        // Música del menú.
        public static float Musica
        {
            get => PlayerPrefs.GetFloat(KMusica, 0.6f);
            set { PlayerPrefs.SetFloat(KMusica, Mathf.Clamp01(value)); }
        }

        // ---------- pantalla ----------
        public static Modo ModoPantalla => (Modo)Mathf.Clamp(PlayerPrefs.GetInt(KModo, (int)Modo.SinBordes), 0, 2);

        // La elegida por el jugador o, si nunca eligió, la del monitor.
        public static Vector2Int Resolucion => PlayerPrefs.HasKey(KAncho) && PlayerPrefs.HasKey(KAlto)
            ? new Vector2Int(PlayerPrefs.GetInt(KAncho), PlayerPrefs.GetInt(KAlto))
            : Monitor;

        // Resolución del escritorio del monitor donde está el juego.
        public static Vector2Int Monitor => new Vector2Int(Screen.currentResolution.width, Screen.currentResolution.height);

        // Las que acepta el monitor, de mayor a menor, sin repetir (Unity las trae también por frecuencia).
        public static List<Vector2Int> Resoluciones()
        {
            var list = Screen.resolutions
                .Select(r => new Vector2Int(r.width, r.height))
                .Where(r => r.x >= 1024 && r.y >= 600)
                .ToList();
            list.Add(Monitor);
            list.Add(Resolucion);
            return list.Distinct().OrderByDescending(r => r.x).ThenByDescending(r => r.y).ToList();
        }

        public static string Texto(Vector2Int r) => r.x + " × " + r.y;

        public static void GuardarPantalla(Modo modo, Vector2Int res)
        {
            PlayerPrefs.SetInt(KModo, (int)modo);
            PlayerPrefs.SetInt(KAncho, res.x);
            PlayerPrefs.SetInt(KAlto, res.y);
            PlayerPrefs.Save();
            Aplicar(modo, res);
        }

        // Al abrir el juego. No toca la pantalla en el editor de Unity ni cuando se abre con tamaño fijo por
        // línea de comandos (la vitrina y las pruebas usan -screen-width, -screen-height y -screen-fullscreen).
        public static void AplicarAlIniciar()
        {
            if (Application.isEditor || Application.isBatchMode) return;
            var args = Environment.GetCommandLineArgs();
            if (args.Any(a => a == "-screen-width" || a == "-screen-height" || a == "-screen-fullscreen")) return;
            Aplicar(ModoPantalla, Resolucion);
        }

        static void Aplicar(Modo modo, Vector2Int res)
        {
            var m = modo == Modo.Ventana ? FullScreenMode.Windowed
                  : modo == Modo.Completa ? FullScreenMode.ExclusiveFullScreen
                  : FullScreenMode.FullScreenWindow;
            Screen.SetResolution(res.x, res.y, m);
        }
    }
}
