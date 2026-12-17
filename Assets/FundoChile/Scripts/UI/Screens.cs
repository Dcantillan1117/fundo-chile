// Pantallas del juego: inicio, sala de espera y partida, más los avisos.
using System.Collections;
using System.Linq;
using FundoChile.App;
using FundoChile.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static FundoChile.UI.UIKit;

namespace FundoChile.UI
{
    public class Screens : MonoBehaviour
    {
        GameApp app;
        Canvas main, top;
        RectTransform homeRoot, lobbyRoot, toastRoot, busyRoot, optionsRoot;
        TextMeshProUGUI toastText;
        float toastUntil;
        public Hud Hud { get; private set; }
        public bool RevealBusy => Hud != null && Hud.RevealBusy;

        TMP_InputField nameField, codeField;
        int botCount = 3;
        TextMeshProUGUI botCountText;
        string lobbyKey;

        public void Init(GameApp a)
        {
            app = a;
            main = MakeCanvas("Interfaz", 10);
            top = MakeCanvas("Avisos", 50);

            homeRoot = Stretch(Rect("Inicio", main.transform));
            BuildHome();
            lobbyRoot = Stretch(Rect("Sala", main.transform));
            lobbyRoot.gameObject.SetActive(false);

            var hudRoot = Stretch(Rect("Partida", main.transform));
            Hud = hudRoot.gameObject.AddComponent<Hud>();
            Hud.Init(app, this, hudRoot);
            hudRoot.gameObject.SetActive(false);

            optionsRoot = Stretch(Rect("opciones", top.transform)); // debajo de los avisos, para ver el de Aplicar
            BuildToast();
            Show();
            // "A Osito & Seon Production", encima de todo; al terminar la cámara baja desde el cielo y entra el menú
            Intro.Show(app.Cam, homeRoot);
        }

        // Elige la pantalla según el estado de la sala.
        public void Show()
        {
            var s = app.State;
            var me = app.Me;
            bool home = app.Room == null || s == null || me == null;
            bool lobby = !home && s.status == "lobby";
            bool game = !home && !lobby;
            homeRoot.gameObject.SetActive(home);
            lobbyRoot.gameObject.SetActive(lobby);
            Hud.gameObject.SetActive(game);
            app.Cam.idleOrbit = !game;
            if (app.Music != null) app.Music.EnMenu = !game; // la música suena en el inicio y la sala de espera
            if (lobby) RefreshLobby();
            if (game) Hud.Refresh();
        }

        // ---------- inicio ----------
        void BuildHome()
        {
            var shade = Panel(homeRoot, new Color(0.03f, 0.08f, 0.18f, 0.35f), "sombra", null);
            shade.sprite = null;
            Stretch(shade.rectTransform);

            var card = PaperPanel(homeRoot, Alpha(Cream, 0.97f), "tarjeta", null, true);
            Place(card.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(110, 0), new Vector2(600, 0));
            VStack(card, 14, 36);
            Fit(card);

            var title = Title(card.transform, "<color=" + Paleta.Html(Paleta.Azul) + ">FUNDO</color> <color=" + Paleta.Html(Paleta.Rojo) + ">CHILE</color>", 64, Ink, TextAnchor.MiddleLeft, heavy: true);
            Size(title, 90, 90);
            var sub = Label(card.transform, "Compra, arrienda y construye de Arica a Punta Arenas.\nJuega online con tus amigos usando un código de sala.", 21, Muted);
            Size(sub, 60, 60);

            Label(card.transform, "Tu nombre", 18, Muted, TextAnchor.LowerLeft, FontStyle.Bold).gameObject.AddComponent<LayoutElement>().preferredHeight = 24;
            nameField = Input(card.transform, "Cómo te llamas", 24, 16);
            nameField.text = PlayerPrefs.GetString("fc:name", "");
            Size(nameField, 54, 54);
            nameError = FieldErrorLabel(card.transform);
            nameField.onValueChanged.AddListener(_ => ClearFieldError(nameField, nameError));

            var create = Button(card.transform, "Crear sala online", () =>
            {
                if (!CheckName(out var n)) return;
                if (!app.OnlineAvailable) { Toast("Falta configurar Firebase para jugar online (mira el README)."); return; }
                app.CreateRoom(n);
            }, Style.Primary, 24);
            Size(create, 60, 60);

            var orRow = Label(card.transform, "o únete a la sala de un amigo", 18, Muted, TextAnchor.MiddleCenter);
            Size(orRow, 26, 26);
            var joinRow = Row(card.transform, 10, 56);
            codeField = Input(joinRow, "CÓDIGO", 26, 4);
            codeField.characterValidation = TMP_InputField.CharacterValidation.Alphanumeric;
            codeField.onValueChanged.AddListener(v => { var up = v.ToUpperInvariant(); if (up != v) codeField.text = up; });
            Size(codeField, 56, 56, 160, 200, 1);
            var join = Button(joinRow, "Unirse", () =>
            {
                bool okName = CheckName(out var n), okCode = CheckCode(focus: okName);
                if (!okName || !okCode) return;
                app.JoinRoom(codeField.text, n);
            }, Style.Blue, 22);
            Size(join, 56, 56, 160, 180);
            codeError = FieldErrorLabel(card.transform);
            codeField.onValueChanged.AddListener(_ => ClearFieldError(codeField, codeError));

            var sep = Panel(card.transform, Line, "linea", null);
            sep.sprite = null;
            Size(sep, 2, 2);

            var botRow = Row(card.transform, 10, 56);
            var minus = Button(botRow, "-", () => SetBots(botCount - 1), Style.Secondary, 28);
            Size(minus, 56, 56, 56, 56);
            botCountText = Label(botRow, "", 20, Ink, TextAnchor.MiddleCenter, FontStyle.Bold);
            Size(botCountText, 56, 56, 150, 150);
            var plus = Button(botRow, "+", () => SetBots(botCount + 1), Style.Secondary, 28);
            Size(plus, 56, 56, 56, 56);
            var practice = Button(botRow, "Jugar contra la máquina", () =>
            {
                if (!CheckName(out var n)) return;
                app.PlayPractice(n, botCount);
            }, Style.Gold, 20);
            Size(practice, 56, 56, 200, 260, 1);
            SetBots(botCount);

            if (!app.OnlineAvailable)
            {
                var mode = Label(card.transform, "Sin configuración de Firebase: solo puedes jugar contra la máquina. Mira el README para jugar online.", 16, Muted, TextAnchor.MiddleLeft, FontStyle.Italic);
                Size(mode, 40, 40);
            }

            OptionsButton(homeRoot);

            var help = Label(homeRoot, "Clic derecho + arrastrar: girar la cámara  ·  Rueda: acercar  ·  Espacio: vista inicial", 18, Alpha(Color.white, 0.85f), TextAnchor.LowerRight);
            Place(help.rectTransform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-30, 24), new Vector2(1000, 30));
        }

        // Botón Opciones arriba a la derecha (inicio y sala de espera; en la partida va en la barra de arriba).
        void OptionsButton(RectTransform parent)
        {
            var b = Button(parent, "Opciones", OpenOptions, Style.Secondary, 18);
            Place((RectTransform)b.transform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-30, -24), new Vector2(150, 48));
        }

        public void OpenOptions() => Opciones.Abrir(optionsRoot, this);
        public void CloseOptions() => Opciones.Cerrar(optionsRoot);

        void SetBots(int n)
        {
            botCount = Mathf.Clamp(n, 1, 5);
            botCountText.text = botCount == 1 ? "1 rival" : botCount + " rivales";
        }

        bool CheckName(out string n, bool focus = true)
        {
            n = (nameField.text ?? "").Trim();
            if (n.Length == 0)
            {
                ShowFieldError(nameField, nameError, "Escribe tu nombre para jugar", focus);
                return false;
            }
            PlayerPrefs.SetString("fc:name", n);
            PlayerPrefs.Save();
            return true;
        }

        bool CheckCode(bool focus = true)
        {
            if ((codeField.text ?? "").Trim().Length == 4) return true;
            ShowFieldError(codeField, codeError, "El código de la sala tiene 4 letras", focus);
            return false;
        }

        // ---------- errores en los campos ----------
        // En vez de un aviso arriba, el campo se marca en rojo, muestra el error justo debajo,
        // se sacude un poco y queda listo para escribir. Se limpia apenas se escribe algo.
        TextMeshProUGUI nameError, codeError;
        Coroutine shaking;
        RectTransform shakingRect;
        Vector2 shakingBase;

        TextMeshProUGUI FieldErrorLabel(Transform parent)
        {
            var t = Label(parent, "", 16, RedDark, TextAnchor.UpperLeft, FontStyle.Bold, "error");
            Size(t, 20, 20);
            t.gameObject.SetActive(false);
            return t;
        }

        void ShowFieldError(TMP_InputField field, TextMeshProUGUI error, string message, bool focus = true)
        {
            if (field.TryGetComponent(out Outline ol))
            {
                ol.effectColor = Red;
                ol.effectDistance = new Vector2(2, -2);
            }
            if (field.targetGraphic is Image img) img.color = Paleta.ErrorCampo;
            error.text = message;
            error.gameObject.SetActive(true);
            if (!focus) return; // otro campo con error ya se lleva el foco y la sacudida
            field.Select();
            field.ActivateInputField();

            if (shaking != null) { StopCoroutine(shaking); shakingRect.anchoredPosition = shakingBase; }
            shaking = StartCoroutine(Shake((RectTransform)field.transform));
        }

        void ClearFieldError(TMP_InputField field, TextMeshProUGUI error)
        {
            if (!error.gameObject.activeSelf) return;
            if (field.TryGetComponent(out Outline ol))
            {
                ol.effectColor = Line;
                ol.effectDistance = new Vector2(1, -1);
            }
            if (field.targetGraphic is Image img) img.color = Color.white;
            error.gameObject.SetActive(false);
        }

        IEnumerator Shake(RectTransform r)
        {
            Canvas.ForceUpdateCanvases(); // que el layout ya haya acomodado el mensaje de error
            shakingRect = r;
            shakingBase = r.anchoredPosition;
            const float dur = 0.35f;
            for (float t = 0; t < dur; t += Time.unscaledDeltaTime)
            {
                float k = 1 - t / dur;
                r.anchoredPosition = shakingBase + new Vector2(Mathf.Sin(t * 55f) * 9f * k, 0);
                yield return null;
            }
            r.anchoredPosition = shakingBase;
            shaking = null;
        }

        // ---------- sala de espera ----------
        void RefreshLobby()
        {
            var s = app.State;
            var me = app.Me;
            string key = string.Join("|", s.players.Select(p => p.id + p.token + p.name)) + s.hostId;
            if (key == lobbyKey && lobbyRoot.childCount > 0) return;
            lobbyKey = key;
            Clear(lobbyRoot);

            var shade = Panel(lobbyRoot, new Color(0.03f, 0.08f, 0.18f, 0.3f), "sombra", null);
            shade.sprite = null;
            Stretch(shade.rectTransform);

            var card = PaperPanel(lobbyRoot, Alpha(Cream, 0.97f), "tarjeta", null, true);
            Place(card.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(110, 0), new Vector2(640, 0));
            VStack(card, 12, 34);
            Fit(card);

            bool practice = app.IsPractice;
            var head = Row(card.transform, 14, 70);
            var codeLbl = Title(head, practice ? "Práctica" : "Sala <b>" + s.code + "</b>", practice ? 46 : 52, Blue, TextAnchor.MiddleLeft);
            Size(codeLbl, 70, 70, 300, 340, 1);
            if (!practice)
            {
                var copy = Button(head, "Copiar código", () =>
                {
                    GUIUtility.systemCopyBuffer = s.code;
                    Toast("Código " + s.code + " copiado. Compártelo con tus amigos.");
                }, Style.Secondary, 18);
                Size(copy, 50, 50, 180, 180);
            }
            Label(card.transform, practice ? "Juegas contra la máquina. Elige tu ficha y comienza." : "Comparte el código: tus amigos lo escriben en \"Unirse\".", 18, Muted).gameObject.AddComponent<LayoutElement>().preferredHeight = 48;

            var myTok = string.IsNullOrEmpty(me.token) ? null : BoardData.TokenName(me.token);
            Label(card.transform, "Elige tu ficha" + (myTok != null ? "  <color=" + Paleta.Html(Paleta.Apagado) + ">· tienes " + myTok + "</color>" : ""), 20, Ink, TextAnchor.MiddleLeft, FontStyle.Bold).gameObject.AddComponent<LayoutElement>().preferredHeight = 28;
            var grid = Rect("fichas", card.transform);
            var gl = grid.gameObject.AddComponent<GridLayoutGroup>();
            gl.cellSize = new Vector2(88, 88);
            gl.spacing = new Vector2(8, 8);
            gl.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            gl.constraintCount = 6;
            Size(grid, 2 * 88 + 8, 2 * 88 + 8);
            foreach (var tk in BoardData.TOKEN_LIST)
            {
                var owner = s.players.FirstOrDefault(p => p.token == tk.Id);
                bool mine = owner != null && owner.id == me.id;
                var b = Button(grid, "", () => app.Act("chooseToken", a => a.token = tk.Id), mine ? Style.Blue : Style.Secondary, 18);
                b.interactable = owner == null || mine;
                var icon = new GameObject("imagen", typeof(RectTransform)).AddComponent<Image>();
                icon.transform.SetParent(b.transform, false);
                icon.sprite = FundoChile.View.TokenIcons.Get(tk.Id);
                icon.preserveAspect = true;
                icon.raycastTarget = false;
                icon.color = owner != null && !mine ? new Color(1, 1, 1, 0.35f) : Color.white;
                Stretch(icon.rectTransform, 4, 4, 4, 4);
                b.gameObject.AddComponent<Tooltip>().Text = tk.Name;
                if (owner != null && !mine)
                {
                    var dot = Dot(b.transform, Hex(owner.color), 16);
                    Place(dot.rectTransform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-6, -6), new Vector2(16, 16));
                }
            }

            Label(card.transform, $"Jugadores ({s.players.Count}/{BoardData.MAX_PLAYERS})", 20, Ink, TextAnchor.MiddleLeft, FontStyle.Bold).gameObject.AddComponent<LayoutElement>().preferredHeight = 30;
            foreach (var p in s.players)
            {
                var row = Panel(card.transform, Paper, "jugador", RoundSmall);
                HStack(row, 12, 10);
                Size(row, 50, 50);
                Dot(row.transform, Hex(p.color), 26);
                var pic = new GameObject("ficha", typeof(RectTransform)).AddComponent<Image>();
                pic.transform.SetParent(row.transform, false);
                pic.sprite = FundoChile.View.TokenIcons.Get(p.token);
                pic.preserveAspect = true;
                Size(pic, 40, 40, 40, 40);
                var nm = Label(row.transform, $"<b>{p.name}</b>  ·  {BoardData.TokenName(p.token)}" + (p.id == s.hostId ? "  <color=" + Paleta.Html(Paleta.OroTostado) + ">(anfitrión)</color>" : "") + (p.id == me.id ? "  <color=" + Paleta.Html(Paleta.Azul) + ">(tú)</color>" : ""), 20);
                Size(nm, 30, 30, -1, -1, 1);
            }

            var actions = Row(card.transform, 12, 60);
            if (s.hostId == me.id)
            {
                var start = Button(actions, s.players.Count < 2 ? "Esperando jugadores…" : "Comenzar partida", () => app.Act("start"), Style.Primary, 22);
                start.interactable = s.players.Count >= 2;
                Size(start, 60, 60, 300, 320, 1);
            }
            else
            {
                var wait = Label(actions, "Esperando a que el anfitrión comience…", 20, Muted, TextAnchor.MiddleLeft, FontStyle.Italic);
                Size(wait, 60, 60, 300, 320, 1);
            }
            var leave = Button(actions, "Salir", () =>
            {
                if (!app.IsPractice) app.Act("leave");
                app.Exit();
            }, Style.Ghost, 20);
            Size(leave, 60, 60, 120, 120);
            OptionsButton(lobbyRoot);
        }

        // ---------- avisos ----------
        void BuildToast()
        {
            toastRoot = Rect("aviso", top.transform);
            Place(toastRoot, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -24), new Vector2(760, 64));
            var bg = Panel(toastRoot, new Color(0.08f, 0.12f, 0.22f, 0.95f), "fondo", null, true);
            Stretch(bg.rectTransform);
            toastText = Label(toastRoot, "", 21, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
            Stretch(toastText.rectTransform, 20, 4, 20, 4);
            toastRoot.gameObject.SetActive(false);

            busyRoot = Rect("cargando", top.transform);
            Place(busyRoot, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(340, 70));
            var bb = Panel(busyRoot, new Color(0.08f, 0.12f, 0.22f, 0.92f), "fondo", null, true);
            Stretch(bb.rectTransform);
            var bt = Label(busyRoot, "Conectando…", 24, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
            Stretch(bt.rectTransform);
            busyRoot.gameObject.SetActive(false);
        }

        public void Toast(string msg)
        {
            toastText.text = msg;
            toastRoot.gameObject.SetActive(true);
            toastUntil = Time.unscaledTime + 3.8f;
        }

        public void Busy(bool on) => busyRoot.gameObject.SetActive(on);

        public void OpenSquare(int i) => Hud.OpenSquare(i);

        void Update()
        {
            if (toastRoot.gameObject.activeSelf && Time.unscaledTime > toastUntil) toastRoot.gameObject.SetActive(false);
            if (UnityEngine.Input.GetKeyDown(KeyCode.Escape) && Opciones.Abierta(optionsRoot)) Opciones.Cerrar(optionsRoot);
            if (UnityEngine.Input.GetKeyDown(KeyCode.Return) && homeRoot.gameObject.activeSelf && codeField.isFocused && CheckName(out var n) & CheckCode(focus: !string.IsNullOrWhiteSpace(nameField.text)))
                app.JoinRoom(codeField.text, n);
        }
    }
}
