// Ventana de Opciones: pantalla (modo y resolución) y sonido (efectos y música).
// Se abre desde el menú de inicio, la sala de espera y la barra de la partida, y se guarda en App/Ajustes.cs.
// La pantalla cambia al apretar Aplicar; el volumen cambia mientras se mueve la barra.
using FundoChile.App;
using UnityEngine;
using UnityEngine.UI;
using static FundoChile.UI.UIKit;

namespace FundoChile.UI
{
    public static class Opciones
    {
        static AudioSource preview;
        static AudioClip chime;
        static float nextPreview;

        public static bool Abierta(RectTransform root) => root.childCount > 0;

        public static void Cerrar(RectTransform root)
        {
            Clear(root);
            PlayerPrefs.Save();
        }

        public static void Abrir(RectTransform root, Screens screens)
        {
            Clear(root);
            var shade = Panel(root, new Color(0.02f, 0.06f, 0.14f, 0.6f), "sombra", null);
            shade.sprite = null;
            Stretch(shade.rectTransform);
            var outside = shade.gameObject.AddComponent<Button>();
            outside.transition = Selectable.Transition.None;
            outside.onClick.AddListener(() => Cerrar(root));

            var win = PaperPanel(root, Paleta.Crema, "ventana", null, true);
            Place(win.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(640, 0));
            VStack(win, 12, 24);
            Fit(win);
            win.gameObject.AddComponent<PopUI>();

            var head = Row(win.transform, 10, 40);
            Size(Title(head, "Opciones", 30, Ink, TextAnchor.MiddleLeft), 40, 40, 200, 200, 1);
            Size(Button(head, "Cerrar", () => Cerrar(root), Style.Secondary, 18), 40, 40, 100, 100);

            // ---------- pantalla ----------
            Heading(win.transform, "Pantalla");
            int modo = (int)Ajustes.ModoPantalla;
            var lista = Ajustes.Resoluciones();
            int res = Mathf.Max(0, lista.IndexOf(Ajustes.Resolucion));
            int modoGuardado = modo, resGuardada = res;

            TMPro.TextMeshProUGUI modoText = null, resText = null;
            Button apply = null;
            void Refresh()
            {
                modoText.text = Ajustes.NombresModo[modo];
                resText.text = Ajustes.Texto(lista[res]) + (lista[res] == Ajustes.Monitor ? "  (monitor)" : "");
                apply.interactable = modo != modoGuardado || res != resGuardada;
            }

            modoText = Selector(Field(win.transform, "Modo"), () => { modo = (modo + 2) % 3; Refresh(); }, () => { modo = (modo + 1) % 3; Refresh(); });
            // la lista va de mayor a menor: la flecha izquierda baja la resolución y la derecha la sube
            resText = Selector(Field(win.transform, "Resolución"), () => { res = Mathf.Min(res + 1, lista.Count - 1); Refresh(); }, () => { res = Mathf.Max(res - 1, 0); Refresh(); });

            var note = Label(win.transform, "Sin bordes ocupa todo el monitor sin cambiarle la resolución. Pantalla completa la cambia, y En ventana se puede mover y achicar.", 16, Muted);
            Size(note, 44, 44);

            var applyRow = Row(win.transform, 10, 50);
            apply = Button(applyRow, "Aplicar", () =>
            {
                Ajustes.GuardarPantalla((Ajustes.Modo)modo, lista[res]);
                modoGuardado = modo;
                resGuardada = res;
                Refresh();
                screens.Toast(Application.isEditor
                    ? "Guardado. En el editor de Unity la pantalla no cambia: pruébalo en el juego compilado."
                    : "Pantalla: " + Ajustes.NombresModo[modo] + ", " + Ajustes.Texto(lista[res]) + ".");
            }, Style.Primary, 20);
            Size(apply, 50, 50, 200, 200);
            Refresh();

            var sep = Panel(win.transform, Line, "linea", null);
            sep.sprite = null;
            Size(sep, 2, 2);

            // ---------- sonido ----------
            Heading(win.transform, "Sonido");
            Volume(win.transform, "Sonidos", Ajustes.Sonidos, v => { Ajustes.Sonidos = v; Preview(screens, v); });
            Volume(win.transform, "Música", Ajustes.Musica, v => Ajustes.Musica = v);
        }

        static void Heading(Transform parent, string text)
        {
            Size(Label(parent, text, 20, Ink, TextAnchor.MiddleLeft, FontStyle.Bold), 30, 30);
        }

        // Fila con el nombre a la izquierda; devuelve dónde va el control.
        static Transform Field(Transform parent, string name)
        {
            var row = Row(parent, 12, 44);
            Size(Label(row, name, 18, Muted, TextAnchor.MiddleLeft, FontStyle.Bold), 44, 44, 130, 130);
            var slot = Rect("control", row);
            HStack(slot, 0, 0, TextAnchor.MiddleLeft, true);
            Size(slot, 44, 44, 200, 300, 1);
            return slot;
        }

        static void Volume(Transform parent, string name, float value, System.Action<float> set)
        {
            var row = Row(parent, 12, 44);
            Size(Label(row, name, 18, Muted, TextAnchor.MiddleLeft, FontStyle.Bold), 44, 44, 130, 130);
            TMPro.TextMeshProUGUI pct = null;
            var s = UIKit.Slider(row, value, v => { set(v); pct.text = Percent(v); });
            Size(s, 44, 44, 200, 300, 1);
            pct = Label(row, Percent(value), 18, Ink, TextAnchor.MiddleRight, FontStyle.Bold);
            Size(pct, 44, 44, 64, 64);
        }

        static string Percent(float v) => Mathf.RoundToInt(v * 100) + " %";

        // Al mover la barra de Sonidos suena la campanita al nuevo volumen (no más de 3 veces por segundo).
        static void Preview(Screens screens, float v)
        {
            if (Time.unscaledTime < nextPreview) return;
            nextPreview = Time.unscaledTime + 0.35f;
            if (preview == null)
            {
                preview = screens.gameObject.AddComponent<AudioSource>();
                preview.playOnAwake = false;
                preview.spatialBlend = 0;
                chime = Resources.Load<AudioClip>("Sonidos/oferta");
            }
            if (chime != null) preview.PlayOneShot(chime, 0.6f * v);
        }
    }
}
