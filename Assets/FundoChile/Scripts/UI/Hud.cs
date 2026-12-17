// Interfaz de la partida: barra superior, panel lateral, botones al centro del tablero,
// tarjetas que se levantan, aviso de arriendo, subasta y ventanas.
using System.Collections.Generic;
using System.Linq;
using FundoChile.App;
using FundoChile.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static FundoChile.Core.BoardData;
using static FundoChile.UI.UIKit;

namespace FundoChile.UI
{
    public class Hud : MonoBehaviour
    {
        GameApp app;
        Screens screens;
        RectTransform root;

        // barra superior
        TextMeshProUGUI roomText, moneyText;
        Image moneyDot;

        // panel lateral
        RectTransform panelContent, turnBox, tradeBox, playersBox, handBox, actionsRow;
        RectTransform logContent;
        ScrollRect logScroll;
        TMP_InputField chatField;
        TextMeshProUGUI autoText;
        Image autoBar;
        int logCount = -1;

        // centro del tablero
        RectTransform centerRoot;
        Button centerButton;
        string centerMode;

        // overlays
        RectTransform revealRoot, auctionRoot, modalRoot, winnerRoot, buyRoot;
        TextMeshProUGUI auctionTimer, auctionBid, auctionLeader, auctionNote;
        Image auctionBar;
        TMP_InputField bidField;
        string auctionKey, buyKey;

        // ocupado mientras hay una tarjeta, un aviso o el cartel de turno en pantalla, o uno por aparecer
        public bool RevealBusy => revealUntil > Time.unscaledTime || bannerPending;
        float revealUntil;
        string bannerKey;
        bool bannerPending;
        string shownCardKey, shownRentKey;

        // al salir de una partida: olvida tarjetas, avisos y carteles para que la próxima parta limpia
        public void ResetGame()
        {
            shownCardKey = shownRentKey = bannerKey = auctionKey = buyKey = offerKey = null;
            bannerPending = false;
            revealUntil = 0;
            Clear(revealRoot);
            CloseModal();
        }

        public void Init(GameApp a, Screens s, RectTransform r)
        {
            app = a;
            screens = s;
            root = r;
            BuildTopBar();
            BuildPanel();
            centerRoot = Rect("centro", root);
            centerRoot.sizeDelta = new Vector2(360, 70);
            centerRoot.anchorMin = centerRoot.anchorMax = Vector2.zero;
            buyRoot = Rect("compra", root);
            Place(buyRoot, new Vector2(0.37f, 0), new Vector2(0.5f, 0), new Vector2(0, 30), new Vector2(560, 260));
            auctionRoot = Rect("subasta", root);
            Place(auctionRoot, new Vector2(0.37f, 0), new Vector2(0.5f, 0), new Vector2(0, 26), new Vector2(720, 330));
            revealRoot = Stretch(Rect("tarjetas", root));
            winnerRoot = Rect("ganador", root);
            Place(winnerRoot, new Vector2(0.37f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(700, 200));
            modalRoot = Stretch(Rect("ventanas", root));
        }

        // ---------- barra superior ----------
        void BuildTopBar()
        {
            var bar = Panel(root, new Color(0.04f, 0.09f, 0.2f, 0.82f), "barra", null);
            bar.sprite = null;
            Place(bar.rectTransform, new Vector2(0, 1), new Vector2(0, 1), Vector2.zero, Vector2.zero);
            bar.rectTransform.anchorMax = new Vector2(1, 1);
            bar.rectTransform.sizeDelta = new Vector2(0, 66);
            HStack(bar, 16, 12, TextAnchor.MiddleLeft);
            bar.GetComponent<HorizontalLayoutGroup>().padding = new RectOffset(26, 26, 10, 10);

            var brand = Title(bar.transform, "<color=" + Paleta.Html(Paleta.Blanco) + ">FUNDO</color> <color=" + Paleta.Html(Paleta.RojoClaro) + ">CHILE</color>", 32, Color.white, TextAnchor.MiddleLeft, heavy: true);
            Size(brand, 46, 46, 230, 230);
            var pill = Panel(bar.transform, new Color(1, 1, 1, 0.12f), "sala", RoundSmall);
            Size(pill, 40, 40, 150, 150);
            roomText = Label(pill.transform, "", 20, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
            Stretch(roomText.rectTransform);

            var spacer = Rect("espacio", bar.transform);
            Size(spacer, 10, 10, 10, 10, 1);

            var v1 = Button(bar.transform, "Vista inicial", () => app.Cam.ResetView(), Style.Secondary, 17);
            Size(v1, 42, 42, 140, 140);
            var v2 = Button(bar.transform, "Vista aérea", () => app.Cam.TopView(), Style.Secondary, 17);
            Size(v2, 42, 42, 130, 130);
            Button follow = null;
            follow = Button(bar.transform, app.FollowPiece ? "Seguir ficha: sí" : "Seguir ficha: no", () =>
            {
                app.FollowPiece = !app.FollowPiece;
                SetButtonText(follow, app.FollowPiece ? "Seguir ficha: sí" : "Seguir ficha: no");
            }, Style.Secondary, 17);
            Size(follow, 42, 42, 170, 170);
            moneyDot = Dot(bar.transform, Color.white, 30);
            moneyText = Label(bar.transform, "", 30, Color.white, TextAnchor.MiddleLeft, FontStyle.Bold);
            Size(moneyText, 46, 46, 200, 200);
            var options = Button(bar.transform, "Opciones", screens.OpenOptions, Style.Secondary, 17);
            Size(options, 42, 42, 120, 120);
            var exit = Button(bar.transform, "Salir", () => Confirm("¿Salir de la partida? Puedes volver entrando con el mismo nombre y el mismo código.", app.Exit), Style.Ghost, 18);
            exit.GetComponentInChildren<TMP_Text>().color = Color.white;
            Size(exit, 42, 42, 90, 90);
        }

        // ---------- panel lateral ----------
        void BuildPanel()
        {
            var panel = Panel(root, new Color(0.04f, 0.09f, 0.2f, 0.55f), "panel", null);
            panel.rectTransform.anchorMin = new Vector2(1, 0);
            panel.rectTransform.anchorMax = new Vector2(1, 1);
            panel.rectTransform.pivot = new Vector2(1, 0.5f);
            panel.rectTransform.sizeDelta = new Vector2(480, -96);
            panel.rectTransform.anchoredPosition = new Vector2(-14, -33);
            VStack(panel, 10, 12);

            var top = Rect("arriba", panel.transform);
            VStack(top, 10, 0);
            Size(top, -1, -1, -1, -1, -1, 0);
            panelContent = top;

            turnBox = Section(top, "turno");
            tradeBox = Section(top, "intercambio");
            playersBox = Section(top, "jugadores");
            handBox = Section(top, "mano");
            actionsRow = Rect("acciones", top);
            HStack(actionsRow, 10, 0);
            Size(actionsRow, 50, 50);

            // registro y chat (ocupa lo que sobra)
            var log = PaperPanel(panel.transform, Alpha(Cream, 0.96f), "registro", null);
            Size(log, LogMinHeight, 200, -1, -1, -1, 1);
            VStack(log, 6, 10);
            logContent = Scroll(log.transform, out logScroll);
            Size(logScroll, 100, 100, -1, -1, -1, 1);
            var chatRow = Row(log.transform, 8, 44);
            chatField = Input(chatRow, "Escribe al chat…", 18, 200);
            Size(chatField, 44, 44, 200, 200, 1);
            chatField.onEndEdit.AddListener(_ => { if (UnityEngine.Input.GetKeyDown(KeyCode.Return) || UnityEngine.Input.GetKeyDown(KeyCode.KeypadEnter)) SendChat(); });
            var send = Button(chatRow, "Enviar", SendChat, Style.Blue, 17);
            Size(send, 44, 44, 90, 90);
        }

        const float LogMinHeight = 160; // registro + chat: lo mínimo para leer un par de líneas y escribir

        RectTransform Section(Transform parent, string name)
        {
            var img = PaperPanel(parent, Alpha(Cream, 0.96f), name, null);
            VStack(img, 8, 14);
            return img.rectTransform;
        }

        void SendChat()
        {
            var t = (chatField.text ?? "").Trim();
            if (t.Length == 0) return;
            app.Act("chat", a => a.text = t);
            chatField.text = "";
            chatField.ActivateInputField();
        }

        // ---------- refresco completo (cuando cambia el estado) ----------
        public void Refresh()
        {
            var s = app.State;
            var me = app.Me;
            if (s == null || me == null) return;
            roomText.text = app.IsPractice ? "Práctica" : "Sala " + s.code;
            moneyDot.color = Hex(me.color);
            moneyText.text = Fmt(me.money);
            moneyText.color = me.money < 0 ? Paleta.Deuda : Color.white;

            BuildTurnBox(s, me);
            BuildTradeBox(s, me);
            BuildPlayers(s, me);
            BuildHand(s, me);
            BuildActions(s, me);
            // la parte de arriba (turno, oferta, jugadores, mano) no se aplasta: si falta espacio, primero se achica
            // el registro hasta su mínimo, y solo lo que aún no quepa se le quita a la parte de arriba
            var firm = Size(panelContent);
            firm.minHeight = -1;
            LayoutRebuilder.ForceRebuildLayoutImmediate(panelContent);
            float room = ((RectTransform)panelContent.parent).rect.height - 24 - 10 - LogMinHeight;
            firm.minHeight = Mathf.Min(LayoutUtility.GetPreferredHeight(panelContent), Mathf.Max(0, room));
            BuildLog(s);
            BuildWinner(s);
            if (modalRefresh != null) modalRefresh();
        }

        void BuildTurnBox(GameState s, Player me)
        {
            Clear(turnBox);
            autoText = null;
            autoBar = null;
            var cur = s.Current;
            bool myTurn = cur != null && cur.id == me.id && s.status == "playing";
            turnBox.GetComponent<Image>().color = myTurn ? Paleta.TurnoFondo : Alpha(Cream, 0.96f);

            if (s.status == "ended")
            {
                var w = s.Get(s.winner);
                Label(turnBox, $"<b>{(w != null ? w.name : "¿?")}</b> ganó la partida y se quedó con el fundo.", 22, Ink).gameObject.AddComponent<LayoutElement>().preferredHeight = 60;
                var back = Button(turnBox, "Volver al inicio", app.Exit, Style.Primary, 20);
                Size(back, 50, 50);
                return;
            }
            if (me.bankrupt)
            {
                Label(turnBox, "Quedaste en quiebra. Puedes seguir mirando la partida.", 20, Ink).gameObject.AddComponent<LayoutElement>().preferredHeight = 50;
                return;
            }

            var head = Row(turnBox, 10, 34);
            Dot(head, Hex(cur.color), 24);
            var ht = Label(head, myTurn ? "<b>¡Es tu turno!</b>" : $"Turno de <b><color={cur.color}>{cur.name}</color></b>", 24);
            Size(ht, 34, 34, -1, -1, 1);

            if (me.money < 0)
                Note(turnBox, $"Debes {Fmt(-me.money)}. Hipoteca o vende casas (toca tus tarjetas o las casillas), o ríndete.", Paleta.AvisoFondo, RedDark);

            if (s.auction != null) Note(turnBox, "El juego sigue cuando termine la subasta.", Paper, Muted);

            bool moving = app.Board.Moving;
            if (moving) Note(turnBox, app.Board.DiceRolling ? "Rodando los dados…" : "La ficha va avanzando…", Paper, Muted);

            if (myTurn && !moving && s.auction == null && s.phase == "roll")
            {
                bool forced = Engine.MustTradeNow(s, me);
                if (forced)
                {
                    Note(turnBox, "<b>Ronda de negocios.</b> El banco no tiene más propiedades y no tienes ninguna zona completa: propón un intercambio antes de tirar.", Paleta.InfoFondo, Blue);
                    var b = Button(turnBox, "Proponer intercambio", () => OpenTrade(), Style.Blue, 20);
                    Size(b, 48, 48);
                }
                if (me.inJail)
                {
                    Note(turnBox, $"Estás en el calabozo (intento {me.jailTurns + 1} de 3).", Paper, Ink);
                    var row = Row(turnBox, 8, 46);
                    var pay = Button(row, $"Pagar fianza {Fmt(JAIL_FINE)}", () => app.Act("payJail"), Style.Secondary, 18);
                    pay.interactable = !forced;
                    Size(pay, 46, 46, 180, 200, 1);
                    if (me.jailCards.Count > 0)
                    {
                        var card = Button(row, "Usar tarjeta", () => app.Act("useJailCard"), Style.Secondary, 18);
                        card.interactable = !forced;
                        Size(card, 46, 46, 140, 160, 1);
                    }
                }
                if (!forced) Note(turnBox, "Tira los dados con el botón del centro del tablero.", Paper, Muted);
            }
            if (!myTurn && s.phase == "buy" && s.pending != null && !moving)
                Note(turnBox, $"{cur.name} está decidiendo si compra {SQUARES[s.pending.square].Name}.", Paper, Muted);

            // barra del fin automático
            var autoRow = Rect("auto", turnBox);
            VStack(autoRow, 4, 0);
            var barBg = Panel(autoRow, Paleta.BarraFondo, "barra", RoundSmall);
            Size(barBg, 10, 10);
            autoBar = Panel(barBg.transform, Gold, "relleno", RoundSmall);
            autoBar.rectTransform.anchorMin = Vector2.zero;
            autoBar.rectTransform.anchorMax = new Vector2(1, 1);
            autoBar.rectTransform.offsetMin = autoBar.rectTransform.offsetMax = Vector2.zero;
            autoText = Label(autoRow, "", 16, Muted);
            Size(autoText, 20, 20);
            autoRow.gameObject.SetActive(false);
        }

        void Note(Transform parent, string text, Color bg, Color fg)
        {
            var box = Panel(parent, bg, "nota", RoundSmall);
            VStack(box, 0, 10);
            Label(box.transform, text, 18, fg);
        }

        void BuildTradeBox(GameState s, Player me)
        {
            Clear(tradeBox);
            var t = s.trade;
            tradeBox.gameObject.SetActive(t != null);
            NotifyOffer(t, me);
            if (t == null) return;
            var from = s.Get(t.from);
            var to = s.Get(t.to);
            Title(tradeBox, t.round > 0 ? $"{from?.name} le contraoferta a {to?.name}" : $"{from?.name} le ofrece a {to?.name}", 22, Ink).gameObject.AddComponent<LayoutElement>().preferredHeight = 30;
            Label(tradeBox, "<color=" + Paleta.Html(Paleta.Apagado) + ">Entrega:</color> " + OfferText(t.give), 18).gameObject.AddComponent<LayoutElement>().minHeight = 26;
            Label(tradeBox, "<color=" + Paleta.Html(Paleta.Apagado) + ">Pide:</color> " + OfferText(t.get), 18).gameObject.AddComponent<LayoutElement>().minHeight = 26;
            if (me.id == t.to)
            {
                var row = Row(tradeBox, 8, 46);
                Size(Button(row, "Aceptar", () => app.Act("acceptTrade"), Style.Primary, 18), 46, 46, 100, 100, 1);
                var counter = Button(row, "Contraofertar", OpenCounter, Style.Blue, 18);
                counter.interactable = t.round < MAX_COUNTERS;
                Size(counter, 46, 46, 130, 130, 1);
                Size(Button(row, "Rechazar", () => app.Act("rejectTrade"), Style.Secondary, 18), 46, 46, 100, 100, 1);
            }
            else if (me.id == t.from)
            {
                Size(Button(tradeBox, "Retirar oferta", () => app.Act("rejectTrade"), Style.Ghost, 18), 40, 40);
            }
        }

        // Campanita cuando te llega una oferta o una contraoferta (una vez por oferta, no en cada refresco).
        string offerKey;
        AudioSource offerAudio;

        void NotifyOffer(Trade t, Player me)
        {
            if (t == null || t.to != me.id) { offerKey = null; return; }
            string key = $"{t.from}:{t.round}:{OfferText(t.give)}|{OfferText(t.get)}";
            if (key == offerKey) return;
            offerKey = key;
            if (offerAudio == null)
            {
                offerAudio = gameObject.AddComponent<AudioSource>();
                offerAudio.playOnAwake = false;
                offerAudio.spatialBlend = 0;
                offerAudio.clip = Resources.Load<AudioClip>("Sonidos/oferta"); // Resources/Sonidos/oferta.wav, 1 s
            }
            if (offerAudio.clip != null) offerAudio.PlayOneShot(offerAudio.clip, 0.6f * Ajustes.Sonidos);
        }

        static string OfferText(Offer o)
        {
            var parts = o.props.Select(i => SQUARES[i].Name).ToList();
            if (o.money > 0) parts.Add(Fmt(o.money));
            return string.Join(", ", parts);
        }

        void BuildPlayers(GameState s, Player me)
        {
            Clear(playersBox);
            bool host = s.hostId == me.id;
            for (int k = 0; k < s.players.Count; k++)
            {
                var p = s.players[k];
                bool current = k == s.turn && s.status == "playing";
                var row = Panel(playersBox, current ? Paleta.Seleccion : new Color(0, 0, 0, 0), "jugador", RoundSmall);
                HStack(row, 10, 6);
                Size(row, 50, 50);
                var dot = Dot(row.transform, Hex(p.color), 30);
                if (p.bankrupt) dot.color = Alpha(Hex(p.color), 0.3f);
                var info = Rect("info", row.transform);
                VStack(info, 0, 0);
                Size(info, 46, 46, 150, 150, 1);
                // primera línea: nombre y quién es; segunda: plata, ficha y estado (calabozo, tarjeta)
                string who = (p.id == me.id ? " <color=" + Paleta.Html(Paleta.Azul) + ">(tú)</color>" : "") + (Net.Bots.IsBot(p.id) ? " <color=" + Paleta.Html(Paleta.Apagado) + ">(máquina)</color>" : "");
                string status = (p.inJail ? "  ·  <color=" + Paleta.Html(Paleta.RojoOscuro) + ">calabozo</color>" : "") + (p.jailCards.Count > 0 ? "  ·  <color=" + Paleta.Html(Paleta.OroTostado) + ">tarjeta</color>" : "");
                string shown = p.name.Length > 14 ? p.name.Substring(0, 13).TrimEnd() + "…" : p.name;
                var nameLbl = Label(info, $"<b>{shown}</b>{who}", 19);
                OneLine(nameLbl, 24, 19);
                var mt = Label(info, p.bankrupt ? "En quiebra" : $"{Fmt(p.money)}  ·  {TokenName(p.token)}{status}", 17, p.money < 0 ? RedDark : Muted);
                OneLine(mt, 22, 17);
                var owned = Engine.PropsOf(s, p.id);
                if (owned.Count > 0)
                {
                    var pid = p.id;
                    var cb = Button(row.transform, owned.Count + " cartas", () => OpenCards(pid), Style.Secondary, 16);
                    Size(cb, 36, 36, 96, 96);
                }
                if (host && p.id != me.id && !p.bankrupt && s.status == "playing")
                {
                    var pid = p.id;
                    var pname = p.name;
                    var x = Button(row.transform, "X", () => Confirm($"¿Sacar a {pname} de la partida? Sus propiedades se subastan.", () => app.Act("bankrupt", a => a.target = pid)), Style.Ghost, 16);
                    Size(x, 36, 36, 36, 36);
                }
            }
        }

        // Deja el texto en una sola línea: si no cabe, achica la letra (y como último recurso lo corta)
        // en vez de pasar a una segunda línea encima de la de abajo.
        static void OneLine(TMP_Text t, float height, int size)
        {
            t.gameObject.AddComponent<LayoutElement>().preferredHeight = height;
            t.textWrappingMode = TextWrappingModes.NoWrap; // si no cabe en una línea, achica la letra
            t.overflowMode = TextOverflowModes.Ellipsis;
            t.enableAutoSizing = true;
            t.fontSizeMin = 13;
            t.fontSizeMax = size;
        }

        void BuildHand(GameState s, Player me)
        {
            Clear(handBox);
            var owned = Engine.PropsOf(s, me.id);
            handBox.gameObject.SetActive(owned.Count > 0);
            if (owned.Count == 0) return;
            Label(handBox, $"Tus propiedades ({owned.Count})", 18, Muted, TextAnchor.MiddleLeft, FontStyle.Bold).gameObject.AddComponent<LayoutElement>().preferredHeight = 22;
            var content = Scroll(handBox, out var sc, true);
            Size(sc, 150, 150);
            foreach (var i in owned)
            {
                int idx = i;
                DeedCard.Make(content, i, s.PropAt(i), () => OpenSquare(idx), 0.82f);
            }
        }

        void BuildActions(GameState s, Player me)
        {
            Clear(actionsRow);
            bool playing = s.status == "playing" && !me.bankrupt;
            actionsRow.gameObject.SetActive(playing);
            if (!playing) return;
            var trade = Button(actionsRow, "Proponer intercambio", () => OpenTrade(), Style.Blue, 18);
            trade.interactable = s.trade == null;
            Size(trade, 48, 48, 200, 200, 1);
            var quit = Button(actionsRow, "Rendirse", () => Confirm("¿Seguro que te declaras en quiebra? Quedarás fuera y tus propiedades se subastan.", () => app.Act("bankrupt")), Style.Danger, 18);
            Size(quit, 48, 48, 130, 130);
        }

        void BuildLog(GameState s)
        {
            if (s.log.Count == logCount && logContent.childCount > 0 && s.log.Count < 80) return;
            logCount = s.log.Count;
            Clear(logContent);
            foreach (var l in s.log.Skip(System.Math.Max(0, s.log.Count - 60)))
            {
                string text = l.k == "chat" ? $"<b><color={l.color ?? Paleta.Html(Paleta.Tinta)}>{l.by}:</color></b> {Plain(l.m)}" : Plain(l.m);
                var t = Label(logContent, text, 17, l.k == "turn" ? Blue : Ink, TextAnchor.MiddleLeft, l.k == "turn" ? FontStyle.Bold : FontStyle.Normal);
                t.richText = true;
            }
            Canvas.ForceUpdateCanvases();
            logScroll.verticalNormalizedPosition = 0;
        }

        void BuildWinner(GameState s)
        {
            Clear(winnerRoot);
            if (s.status != "ended") return;
            var w = s.Get(s.winner);
            var bg = PaperPanel(winnerRoot, Paleta.GanadorFondo, "fondo", null, true);
            Stretch(bg.rectTransform);
            var t = Label(winnerRoot, $"<b>{(w != null ? w.name : "¿?")}</b>\nganó la partida y se queda con el fundo", 38, Ink, TextAnchor.MiddleCenter);
            Stretch(t.rectTransform, 20, 20, 20, 20);
        }

        // ---------- cada cuadro ----------
        void Update()
        {
            var s = app.State;
            var me = app.Me;
            if (s == null || me == null) return;
            UpdateCenter(s, me);
            UpdateAuto();
            UpdateBuy(s, me);
            UpdateAuction(s, me);
            UpdateReveal(s);
            UpdateTurnBanner(s, me);
            // el panel muestra "la ficha va avanzando": refresca cuando cambia
            int phase = app.Board.DiceRolling ? 2 : app.Board.Moving ? 1 : 0;
            if (phase != lastPhase)
            {
                lastPhase = phase;
                BuildTurnBox(s, me);
            }
        }

        int lastPhase;

        void UpdateCenter(GameState s, Player me)
        {
            var cur = s.Current;
            string mode = null;
            if (s.status == "playing" && cur != null && cur.id == me.id && !me.bankrupt && !app.Board.Moving && s.auction == null && !RevealBusy)
            {
                if (s.phase == "roll") mode = Engine.MustTradeNow(s, me) ? "forced" : me.inJail ? "jail" : s.doubles > 0 ? "again" : "roll";
                else if (s.phase == "end") mode = "end";
            }
            if (mode != centerMode)
            {
                centerMode = mode;
                Clear(centerRoot);
                centerButton = null;
                if (mode != null)
                {
                    string label = mode == "forced" ? "Primero propón un intercambio" : mode == "jail" ? "Tirar buscando dobles" : mode == "again" ? "Tirar otra vez (dobles)" : mode == "roll" ? "Tirar dados" : "Terminar turno";
                    centerButton = Button(centerRoot, label, () =>
                    {
                        if (centerMode == "end") app.Act("endTurn");
                        else if (centerMode != "forced") app.Act("roll");
                    }, mode == "end" ? Style.Blue : Style.Primary, 28);
                    Stretch((RectTransform)centerButton.transform);
                    centerButton.interactable = mode != "forced" && !(mode == "end" && me.money < 0);
                    centerRoot.gameObject.AddComponent<PopUI>();
                }
            }
            // sigue al tablero en pantalla
            var cam = Camera.main;
            if (cam != null)
            {
                var sp = cam.WorldToScreenPoint(app.Board.ControlsAnchor);
                var canvas = (RectTransform)root.parent;
                RectTransformUtility.ScreenPointToLocalPointInRectangle(canvas, sp, null, out var local);
                centerRoot.anchorMin = centerRoot.anchorMax = new Vector2(0.5f, 0.5f);
                centerRoot.anchoredPosition = local;
            }
            if (centerButton != null && centerMode == "end")
            {
                long left = app.AutoEndLeft();
                SetButtonText(centerButton, left >= 0 ? $"Terminar turno  ({(left + 999) / 1000})" : "Terminar turno");
            }
        }

        void UpdateAuto()
        {
            if (autoBar == null) return;
            long left = app.AutoEndLeft();
            var row = autoBar.transform.parent.parent.gameObject;
            row.SetActive(left >= 0);
            if (left < 0) return;
            autoBar.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(left / (float)AUTO_END_MS), 1);
            autoText.text = $"El turno termina solo en {(left + 999) / 1000} s";
        }

        // ---------- compra ----------
        void UpdateBuy(GameState s, Player me)
        {
            var cur = s.Current;
            bool show = s.status == "playing" && cur != null && cur.id == me.id && s.phase == "buy" && s.pending != null && !app.Board.Moving && !RevealBusy;
            string key = show ? s.rollId + ":" + s.pending.square + ":" + me.money : null;
            if (key == buyKey) return;
            buyKey = key;
            Clear(buyRoot);
            if (!show) return;
            int i = s.pending.square;
            var sq = SQUARES[i];
            var bg = PaperPanel(buyRoot, Alpha(Cream, 0.98f), "fondo", null, true);
            Stretch(bg.rectTransform);
            HStack(bg, 20, 20, TextAnchor.MiddleLeft);
            DeedCard.Make(bg.transform, i, null, null, 1.35f);
            var side = Rect("lado", bg.transform);
            VStack(side, 10, 0, true, TextAnchor.MiddleLeft);
            Size(side, 200, 200, 280, 280, 1);
            Label(side, $"<b>{sq.Name}</b> está a la venta por <b>{Fmt(sq.Price)}</b>.", 22).gameObject.AddComponent<LayoutElement>().preferredHeight = 60;
            Label(side, $"Tienes {Fmt(me.money)}.", 19, Muted).gameObject.AddComponent<LayoutElement>().preferredHeight = 26;
            var b = Button(side, "Comprar", () => app.Act("buy"), Style.Primary, 22);
            b.interactable = me.money >= sq.Price;
            Size(b, 54, 54);
            Size(Button(side, "No comprar", () => app.Act("pass"), Style.Secondary, 20), 48, 48);
            buyRoot.gameObject.AddComponent<PopUI>();
        }

        // ---------- subasta ----------
        void UpdateAuction(GameState s, Player me)
        {
            var au = s.auction;
            string key = au == null ? null : $"{au.square}:{au.bid}:{au.bidder}:{string.Join(",", au.passed)}:{me.money}:{au.seller}";
            if (key != auctionKey)
            {
                auctionKey = key;
                Clear(auctionRoot);
                auctionTimer = null;
                if (au != null) BuildAuction(s, me, au);
            }
            if (au != null && auctionTimer != null)
            {
                long left = System.Math.Max(0, au.endsAt - app.Backend.Now());
                auctionTimer.text = $"{(left + 999) / 1000} s";
                auctionBar.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(left / (float)AUCTION_MS), 1);
            }
        }

        void BuildAuction(GameState s, Player me, Auction au)
        {
            var sq = SQUARES[au.square];
            var seller = au.seller != null ? s.Get(au.seller) : null;
            var bidder = au.bidder != null ? s.Get(au.bidder) : null;
            bool isSeller = au.seller == me.id;
            bool passed = au.passed.Contains(me.id);
            bool canBid = !me.bankrupt && !isSeller && !passed;

            var bg = PaperPanel(auctionRoot, Alpha(Cream, 0.98f), "fondo", null, true);
            Stretch(bg.rectTransform);
            VStack(bg, 10, 0);
            var head = Panel(bg.transform, Paleta.RojoOscuro, "titulo", RoundSmall);
            Size(head, 50, 50);
            var ht = Title(head.transform, (seller != null ? $"Remate de hipoteca de {seller.name}" : "Subasta por quiebra") + (au.queue.Count > 0 ? $"   ·   quedan {au.queue.Count} más" : ""), 24, Color.white, TextAnchor.MiddleLeft);
            Stretch(ht.rectTransform, 18, 0, 18, 0);

            var body = Rect("cuerpo", bg.transform);
            HStack(body, 18, 0);
            body.GetComponent<HorizontalLayoutGroup>().padding = new RectOffset(18, 18, 0, 0);
            Size(body, 150, 150);
            DeedCard.Make(body, au.square, null, null, 0.95f);
            var info = Rect("info", body);
            VStack(info, 4, 0, true, TextAnchor.MiddleLeft);
            Size(info, 150, 150, 300, 300, 1);
            Label(info, $"Valor base {Fmt(sq.Price)}  ·  parte en {Fmt(au.min)}", 17, Muted).gameObject.AddComponent<LayoutElement>().preferredHeight = 22;
            auctionBid = Label(info, bidder != null ? Fmt(au.bid) : "Sin ofertas", 40, Blue, TextAnchor.MiddleLeft, FontStyle.Bold);
            auctionBid.gameObject.AddComponent<LayoutElement>().preferredHeight = 48;
            auctionLeader = Label(info, bidder != null ? $"Va ganando <b><color={bidder.color}>{bidder.name}</color></b>{(bidder.id == me.id ? " (tú)" : "")}" : "", 19);
            auctionLeader.gameObject.AddComponent<LayoutElement>().preferredHeight = 24;
            var barBg = Panel(info, Paleta.BarraFondo, "barra", RoundSmall);
            Size(barBg, 10, 10);
            auctionBar = Panel(barBg.transform, Red, "relleno", RoundSmall);
            auctionBar.rectTransform.anchorMin = Vector2.zero;
            auctionBar.rectTransform.anchorMax = Vector2.one;
            auctionBar.rectTransform.offsetMin = auctionBar.rectTransform.offsetMax = Vector2.zero;
            auctionTimer = Label(info, "", 17, Muted);
            auctionTimer.gameObject.AddComponent<LayoutElement>().preferredHeight = 20;

            var waiting = s.players.Where(p => !p.bankrupt && p.id != au.seller && p.id != au.bidder && !au.passed.Contains(p.id)).Select(p => p.name).ToList();
            string note = (seller != null ? $"El 50% de lo que se pague se lo lleva {(isSeller ? "tú" : seller.name)}. " : "")
                + (isSeller ? "No puedes ofrecer por tu propia propiedad. " : "")
                + (passed ? "Pasaste en esta subasta. " : "")
                + (waiting.Count > 0 ? "Faltan por decidir: " + string.Join(", ", waiting) + "." : "");
            var noteBox = Rect("nota", bg.transform);
            HStack(noteBox, 0, 0);
            noteBox.GetComponent<HorizontalLayoutGroup>().padding = new RectOffset(18, 18, 0, 0);
            auctionNote = Label(noteBox, note, 17, Ink);
            Size(auctionNote, 24, 24, -1, -1, 1);

            if (canBid)
            {
                var row = Rect("ofertas", bg.transform);
                HStack(row, 8, 0);
                row.GetComponent<HorizontalLayoutGroup>().padding = new RectOffset(18, 18, 0, 14);
                Size(row, 62, 62);
                int b0 = bidder != null ? au.bid : au.min;
                int[] opts = bidder != null ? new[] { b0 + 10, b0 + 50, b0 + 100 } : new[] { b0, b0 + 50, b0 + 100 };
                foreach (var v in opts)
                {
                    int val = v;
                    var b = Button(row, Fmt(v), () => app.Act("bid", a => a.amount = val), Style.Primary, 18);
                    b.interactable = me.money >= v;
                    Size(b, 48, 48, 110, 110);
                }
                bidField = Input(row, "Otra", 18, 9);
                bidField.contentType = TMP_InputField.ContentType.IntegerNumber;
                Size(bidField, 48, 48, 100, 110);
                Size(Button(row, "Ofrecer", () =>
                {
                    long pesos;
                    long.TryParse(bidField.text, out pesos);
                    int lucas = (int)(pesos >= 1000 ? pesos / 1000 : pesos); // acepta pesos o lucas
                    app.Act("bid", a => a.amount = lucas);
                }, Style.Secondary, 17), 48, 48, 90, 90);
                if (au.bidder != me.id)
                    Size(Button(row, "Pasar", () => app.Act("auctionPass"), Style.Secondary, 18), 48, 48, 90, 90);
            }
            auctionRoot.gameObject.AddComponent<PopUI>();
        }

        // ---------- tarjeta de Fortuna / Cosas de Chile y aviso de arriendo ----------
        void UpdateReveal(GameState s)
        {
            var board = app.Board;
            var card = s.lastCard != null && s.lastCard.rollId == s.rollId ? s.lastCard : null;
            if (card != null)
            {
                string key = $"{s.code}:{s.rollId}:{card.from}:{card.text}";
                // la tarjeta se levanta recién cuando la ficha aterriza en la casilla de Fortuna / Cosas de Chile
                bool ready = board.Arrived(card.playerId, card.from) || (!board.Moving && board.DisplayedPos(card.playerId) != card.from);
                if (key != shownCardKey && ready)
                {
                    shownCardKey = key;
                    // se levanta, se lee 2 s y se va justo cuando la ficha retoma el viaje
                    ShowCard(card.deck, card.deck == "fortuna" ? "Fortuna" : "Cosas de Chile", Plain(card.text), card.player, null,
                        FundoChile.View.BoardView.CardHoldSeconds + 0.5f);
                }
            }
            var rent = s.lastRent != null && s.lastRent.rollId == s.rollId ? s.lastRent : null;
            if (rent != null)
            {
                string key = $"{s.code}:{s.rollId}:{rent.square}";
                bool ready = !board.Moving && board.DisplayedPos(rent.payerId) == rent.square && Time.unscaledTime >= revealUntil - 0.2f;
                if (key != shownRentKey && ready)
                {
                    shownRentKey = key;
                    var payer = s.Get(rent.payerId);
                    var owner = s.Get(rent.ownerId);
                    ShowCard("rent", "Arriendo pagado",
                        $"<b><color={payer?.color}>{payer?.name}</color></b> le paga a <b><color={owner?.color}>{owner?.name}</color></b>",
                        "por " + SQUARES[rent.square].Name, Fmt(rent.amount), 3.2f);
                }
            }
        }

        // ---------- cartel "Turno de ..." ----------
        // Aparece cuando cambia el turno, pero solo después de que terminó todo lo de la jugada anterior
        // (ficha detenida, tarjetas y avisos cerrados). Mientras se ve, nadie puede tirar los dados.
        void UpdateTurnBanner(GameState s, Player me)
        {
            var cur = s.Current;
            if (s.status != "playing" || cur == null) { bannerPending = false; return; }
            string key = s.code + ":" + s.turn + ":" + cur.id;
            if (key == bannerKey) { bannerPending = false; return; }
            bannerPending = true;
            if (app.Board.Moving || revealUntil > Time.unscaledTime) return;
            bannerKey = key;
            bannerPending = false;
            bool mine = cur.id == me.id;
            var rt = Rect("cartel turno", revealRoot);
            rt.anchorMin = new Vector2(0, 0.5f);
            rt.anchorMax = new Vector2(1, 0.5f);
            rt.sizeDelta = new Vector2(0, 120);
            rt.anchoredPosition = new Vector2(0, 60);
            var bg = Panel(rt, new Color(0.04f, 0.09f, 0.19f, 0.82f), "fondo", null);
            bg.sprite = null;
            bg.raycastTarget = false;
            Stretch(bg.rectTransform);
            var stripe = Panel(rt, Hex(cur.color), "color", null);
            stripe.sprite = null;
            stripe.rectTransform.anchorMin = new Vector2(0, 0);
            stripe.rectTransform.anchorMax = new Vector2(1, 0);
            stripe.rectTransform.pivot = new Vector2(0.5f, 0);
            stripe.rectTransform.sizeDelta = new Vector2(0, 6);
            var row = Rect("fila", rt);
            Stretch(row);
            HStack(row, 18, 0);
            var hl = row.GetComponent<HorizontalLayoutGroup>();
            hl.childAlignment = TextAnchor.MiddleCenter;
            var icon = new GameObject("ficha", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            icon.transform.SetParent(row, false);
            icon.sprite = FundoChile.View.TokenIcons.Get(cur.token);
            icon.preserveAspect = true;
            Size(icon, 92, 92, 92, 92);
            var txt = Label(row, mine ? "<b>¡Es tu turno!</b>" : $"Turno de <b><color={cur.color}>{cur.name}</color></b>", 46, Color.white, TextAnchor.MiddleLeft);
            txt.textWrappingMode = TextWrappingModes.NoWrap;
            Size(txt, 92, 92, txt.preferredWidth + 10, txt.preferredWidth + 10);
            rt.gameObject.AddComponent<TurnBanner>().Setup(BannerSeconds);
            FundoChile.View.BoardView.Log("cartel: turno de " + cur.name);
            BannersShown++;
            revealUntil = Time.unscaledTime + BannerSeconds;
        }

        const float BannerSeconds = 1.6f;
        public static int CardsShown, BannersShown; // para la prueba automática

        internal void ShowCard(string deck, string title, string text, string footer, string big, float seconds)
        {
            Clear(revealRoot);
            var cam = Camera.main;
            Vector2 from = Vector2.zero;
            if (deck != "rent" && cam != null)
            {
                var sp = cam.WorldToScreenPoint(app.Board.DeckPos(deck));
                RectTransformUtility.ScreenPointToLocalPointInRectangle(revealRoot, sp, null, out from);
            }
            var cardRt = Rect("tarjeta", revealRoot);
            cardRt.anchorMin = cardRt.anchorMax = new Vector2(0.5f, 0.5f);
            cardRt.sizeDelta = new Vector2(560, 340);
            Color accent = deck == "fortuna" ? Red : deck == "cosas" ? Blue : Paleta.VerdeArriendo;
            // el mismo ícono de las casillas de cada mazo; el arriendo no tiene mazo ni ícono
            string icon = deck == "fortuna" ? "pregunta" : deck == "cosas" ? "estrella" : null;

            // dorso: filete blanco y, al centro, el ícono del mazo en un sello blanco con el nombre debajo
            var back = Panel(cardRt, accent, "dorso", null, true);
            Stretch(back.rectTransform);
            FrameLine(back.transform, Alpha(Color.white, 0.6f), 14);
            if (icon != null)
            {
                var seal = Panel(back.transform, Color.white, "sello", Circle);
                seal.type = Image.Type.Simple; // círculo entero, sin estirar las esquinas
                Place(seal.rectTransform, new Vector2(0.5f, 0.56f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(176, 176));
                Icon(seal.transform, icon, 164);
                var name = Title(back.transform, title.ToUpperInvariant(), 26, Color.white, TextAnchor.MiddleCenter, heavy: true);
                Place(name.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 30), new Vector2(480, 40));
            }
            else
            {
                var bt = Title(back.transform, "$", 160, Color.white, TextAnchor.MiddleCenter, heavy: true);
                Stretch(bt.rectTransform);
            }

            // frente: papel con un filete del color del mazo y la franja con el ícono y el título
            var front = PaperPanel(cardRt, Paleta.Crema, "frente", null, true);
            Stretch(front.rectTransform);
            FrameLine(front.transform, Alpha(accent, 0.5f), 10);
            var band = Panel(front.transform, accent, "franja", null);
            band.rectTransform.anchorMin = new Vector2(0, 1);
            band.rectTransform.anchorMax = new Vector2(1, 1);
            band.rectTransform.pivot = new Vector2(0.5f, 1);
            band.rectTransform.sizeDelta = new Vector2(0, 64);
            band.rectTransform.anchoredPosition = Vector2.zero;
            var tt = Title(band.transform, title, 32, Color.white, TextAnchor.MiddleCenter);
            Stretch(tt.rectTransform);
            if (icon != null)
            {
                var ring = Panel(band.transform, Color.white, "sello", Circle);
                ring.type = Image.Type.Simple;
                Place(ring.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(14, 0), new Vector2(46, 46));
                Icon(ring.transform, icon, 42);
            }
            var body = Rect("cuerpo", front.transform);
            Stretch(body, 30, 76, 30, 20);
            VStack(body, 10, 0, true, TextAnchor.MiddleCenter);
            // cada texto toma el alto que necesita (una, dos o tres líneas) y el grupo queda centrado
            if (big != null) Label(body, big, 60, RedDark, TextAnchor.MiddleCenter, FontStyle.Bold).gameObject.AddComponent<LayoutElement>().preferredHeight = 70;
            var bodyText = Label(body, text, big != null ? 26 : 28, Ink, TextAnchor.MiddleCenter);
            bodyText.enableAutoSizing = true; // un texto muy largo se achica antes que salirse de la carta
            bodyText.fontSizeMin = 18;
            bodyText.fontSizeMax = bodyText.fontSize;
            bodyText.gameObject.AddComponent<LayoutElement>().flexibleHeight = 1;
            if (footer != null) Label(body, footer, 20, Muted, TextAnchor.MiddleCenter, FontStyle.Italic).gameObject.AddComponent<LayoutElement>().preferredHeight = 28;

            var anim = cardRt.gameObject.AddComponent<CardFlip>();
            anim.Setup(from, back.gameObject, front.gameObject, seconds);
            FundoChile.View.BoardView.Log($"tarjeta {title}: {text}");
            if (deck != "rent") CardsShown++;
            revealUntil = Time.unscaledTime + seconds;
        }

        // ---------- ventanas ----------
        System.Action modalRefresh;

        public void CloseModal()
        {
            modalRefresh = null;
            Clear(modalRoot);
        }

        RectTransform ModalFrame(string title, float width, float height)
        {
            CloseModal();
            var shade = Panel(modalRoot, new Color(0.02f, 0.06f, 0.14f, 0.6f), "sombra", null);
            shade.sprite = null;
            Stretch(shade.rectTransform);
            var close = shade.gameObject.AddComponent<Button>();
            close.transition = Selectable.Transition.None;
            close.onClick.AddListener(CloseModal);
            var win = PaperPanel(modalRoot, Paleta.Crema, "ventana", null, true);
            Place(win.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(width, height));
            VStack(win, 12, 24);
            var head = Row(win.transform, 10, 40);
            var t = Title(head, title, 30, Ink, TextAnchor.MiddleLeft);
            Size(t, 40, 40, 200, 200, 1);
            Size(Button(head, "Cerrar", CloseModal, Style.Secondary, 18), 40, 40, 100, 100);
            win.gameObject.AddComponent<PopUI>();
            return win.rectTransform;
        }

        public void OpenSquare(int i)
        {
            void Build()
            {
                var s = app.State;
                var me = app.Me;
                if (s == null || me == null) return;
                var win = ModalFrame(SQUARES[i].Name, 640, FundoChile.View.PlacePhotos.Has(SQUARES[i].Name) ? 830 : 660);
                modalRefresh = Build;
                SquareInfoView.Build(win, s, me, i, app);
                Fit(win); // la ventana toma el alto de lo que muestra
            }
            Build();
        }

        void OpenCards(string playerId)
        {
            var s = app.State;
            var p = s.Get(playerId);
            if (p == null) return;
            var win = ModalFrame("Propiedades de " + p.name, 900, 600);
            var content = Scroll(win, out var sc);
            Size(sc, 450, 450, -1, -1, -1, 1);
            Object.DestroyImmediate(content.GetComponent<VerticalLayoutGroup>());
            var gl = content.gameObject.AddComponent<GridLayoutGroup>();
            gl.cellSize = new Vector2(132, 178);
            gl.spacing = new Vector2(12, 12);
            foreach (var i in Engine.PropsOf(s, playerId))
            {
                int idx = i;
                DeedCard.Make(content, i, s.PropAt(i), () => OpenSquare(idx), 1.05f);
            }
        }

        public void OpenTrade()
        {
            var s = app.State;
            if (s.trade != null) { screens.Toast("Ya hay un intercambio pendiente."); return; }
            var win = ModalFrame("Proponer intercambio", 1100, 760);
            TradeView.Build(win, app, this);
        }

        // Responder la oferta recibida con otra: parte de la misma oferta al revés, para cambiar lo que haga falta.
        public void OpenCounter()
        {
            var s = app.State;
            var me = app.Me;
            if (s?.trade == null || me == null || s.trade.to != me.id) return;
            var win = ModalFrame("Contraofertar", 1100, 760);
            TradeView.Build(win, app, this, s.trade);
        }

        public void Confirm(string question, System.Action yes)
        {
            var win = ModalFrame("¿Seguro?", 620, 280);
            Label(win, question, 22).gameObject.AddComponent<LayoutElement>().preferredHeight = 90;
            var row = Row(win, 12, 54);
            Size(Button(row, "Sí", () => { CloseModal(); yes(); }, Style.Primary, 22), 54, 54, 200, 200, 1);
            Size(Button(row, "Cancelar", CloseModal, Style.Secondary, 22), 54, 54, 200, 200, 1);
        }
    }

    // Aparece con un pequeño salto.
    public class PopUI : MonoBehaviour
    {
        float t;
        void OnEnable() { t = 0; transform.localScale = Vector3.one * 0.85f; }
        void Update()
        {
            t += Time.unscaledDeltaTime * 5;
            float e = 1 - Mathf.Pow(1 - Mathf.Clamp01(t), 3);
            transform.localScale = Vector3.one * Mathf.LerpUnclamped(0.85f, 1f, e + Mathf.Sin(Mathf.Clamp01(t) * Mathf.PI) * 0.06f);
            if (t >= 1) { transform.localScale = Vector3.one; Destroy(this); }
        }
    }

    // La tarjeta sale del mazo, se da vuelta en el aire y queda al frente; después se va.
    // El cartel entra deslizándose, se queda y sale hacia el otro lado.
    public class TurnBanner : MonoBehaviour
    {
        float t, life;
        RectTransform rt;
        CanvasGroup cg;

        public void Setup(float seconds)
        {
            life = seconds;
            rt = (RectTransform)transform;
            cg = gameObject.AddComponent<CanvasGroup>();
            cg.blocksRaycasts = false;
            Apply();
        }

        void Update()
        {
            t += Mathf.Min(Time.unscaledDeltaTime, 1f / 30f);
            Apply();
            if (t >= life) Destroy(gameObject);
        }

        void Apply()
        {
            const float io = 0.3f;
            float a = t < io ? t / io : t > life - io ? (life - t) / io : 1;
            a = Mathf.Clamp01(a);
            float e = 1 - Mathf.Pow(1 - a, 3);
            float dir = t < io ? -1 : 1;
            cg.alpha = e;
            var p = rt.anchoredPosition;
            rt.anchoredPosition = new Vector2(dir * (1 - e) * 220, p.y);
        }
    }

    public class CardFlip : MonoBehaviour
    {
        Vector2 from;
        GameObject back, front;
        float t, life;
        RectTransform rt;
        CanvasGroup cg;

        public void Setup(Vector2 fromPos, GameObject backFace, GameObject frontFace, float seconds)
        {
            from = fromPos;
            back = backFace;
            front = frontFace;
            life = seconds;
            rt = (RectTransform)transform;
            cg = gameObject.AddComponent<CanvasGroup>();
            cg.blocksRaycasts = false;
            front.SetActive(false);
            Apply();
        }

        void Update()
        {
            t += Time.unscaledDeltaTime;
            Apply();
            if (t >= life) Destroy(gameObject);
        }

        void Apply()
        {
            const float lift = 1.1f;
            float p = Mathf.Clamp01(t / lift);
            float e = 1 - Mathf.Pow(1 - p, 3);
            var pos = Vector2.Lerp(from, Vector2.zero, e) + Vector2.up * Mathf.Sin(p * Mathf.PI) * 120;
            rt.anchoredPosition = pos;
            float scale = Mathf.Lerp(0.3f, 1f, e);
            // giro: la mitad del tiempo se ve el dorso, luego el frente
            float flip = Mathf.Clamp01((p - 0.3f) / 0.5f);
            float sx = Mathf.Abs(Mathf.Cos(flip * Mathf.PI));
            bool showFront = flip >= 0.5f;
            back.SetActive(!showFront);
            front.SetActive(showFront);
            rt.localScale = new Vector3(scale * Mathf.Max(0.02f, sx), scale, 1);
            rt.localRotation = Quaternion.Euler(0, 0, Mathf.Lerp(-8, 0, e));
            cg.alpha = t > life - 0.4f ? Mathf.Clamp01((life - t) / 0.4f) : 1;
        }
    }
}
