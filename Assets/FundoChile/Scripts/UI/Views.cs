// Tarjetas de propiedad, ficha de una casilla e intercambios.
using System.Collections.Generic;
using System.Linq;
using FundoChile.App;
using FundoChile.Core;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using static FundoChile.Core.BoardData;
using static FundoChile.UI.UIKit;

namespace FundoChile.UI
{
    // Tarjeta de propiedad (título de dominio), como en los juegos de mesa.
    public static class DeedCard
    {
        // Ubica rt a lo ancho de la tarjeta (con 'side' de margen), a 'top' del borde de arriba y de alto 'height'.
        static void TopBox(RectTransform rt, float top, float height, float side)
        {
            rt.anchorMin = new Vector2(0, 1);
            rt.anchorMax = new Vector2(1, 1);
            rt.pivot = new Vector2(0.5f, 1);
            rt.sizeDelta = new Vector2(-side * 2, height);
            rt.anchoredPosition = new Vector2(0, -top);
        }

        public static Color ZoneColor(SquareInfo sq) => sq.Type == "property" ? Hex(GROUPS[sq.Group].Color) : sq.Type == "port" ? Paleta.PuertoTarjeta : Paleta.ServicioTarjeta;

        // Arriba la franja de la zona con el nombre; debajo la foto del lugar (o, si no hay foto, el ícono del
        // puerto o del servicio); luego el arriendo y abajo el precio. withPhoto = false cuando la foto grande
        // ya se ve al lado (ventana de la casilla).
        public static RectTransform Make(Transform parent, int i, Prop pr, UnityAction onClick, float scale = 1f, bool selected = false, bool withPhoto = true)
        {
            var sq = SQUARES[i];
            float w = 124 * scale, h = 166 * scale;
            var card = PaperPanel(parent, selected ? Paleta.Seleccion : Paleta.Crema, "tarjeta " + sq.Name, RoundSmall, true);
            var outline = card.gameObject.AddComponent<Outline>();
            outline.effectColor = selected ? Gold : Line;
            outline.effectDistance = selected ? new Vector2(3, -3) : new Vector2(1, -1);
            Size(card, h, h, w, w);
            card.rectTransform.sizeDelta = new Vector2(w, h);
            if (onClick != null)
            {
                var b = card.gameObject.AddComponent<Button>();
                var cb = b.colors;
                cb.highlightedColor = new Color(1, 0.97f, 0.88f);
                b.colors = cb;
                b.onClick.AddListener(onClick);
            }

            // alturas fijas (en fracción del alto): franja, foto, arriendo y precio, sin que nada se pise
            float pad = 5 * scale, gap = 3 * scale;
            var photo = withPhoto ? FundoChile.View.PlacePhotos.Get(sq.Name, out _) : null;
            string icon = FundoChile.View.TileIcons.For(sq);
            // con foto o ícono la franja es más baja; sin nada, la franja ocupa ese espacio como antes
            bool picture = photo != null || (withPhoto && icon != null);
            float headH = picture ? h * 0.25f : h * 0.44f, picH = picture ? h * 0.27f : 0, priceH = h * 0.18f;
            bool mortgaged = pr != null && pr.mortgaged;

            var head = Panel(card.transform, ZoneColor(sq), "cabeza", RoundSmall);
            TopBox(head.rectTransform, pad, headH, pad);
            string kind = sq.Type == "property" ? GROUPS[sq.Group].Name.ToUpperInvariant() : sq.Type == "port" ? "PUERTO" : "SERVICIO";
            var ht = Label(head.transform, $"<size={Mathf.RoundToInt(9 * scale)}>{kind}</size>\n<b>{sq.Name}</b>", Mathf.RoundToInt(14 * scale), Color.white, TextAnchor.MiddleCenter);
            Stretch(ht.rectTransform, 4, 1, 4, 1);
            ht.lineSpacing = -14;
            ht.enableAutoSizing = true; // un nombre largo en dos líneas se achica antes que salirse de la franja
            ht.fontSizeMin = Mathf.RoundToInt(9 * scale);
            ht.fontSizeMax = ht.fontSize;
            TextShadow(ht, new Color(0, 0, 0, 0.4f), new Vector2(1, -1));

            // foto del lugar (con las esquinas redondeadas) o, si no hay foto, el ícono del puerto o servicio
            float picTop = pad + headH + gap;
            if (photo != null)
            {
                var frame = Panel(card.transform, Paleta.Tinta, "marco foto", RoundSmall);
                TopBox(frame.rectTransform, picTop, picH, pad);
                frame.gameObject.AddComponent<Mask>().showMaskGraphic = true;
                var pic = PhotoFill(frame.transform, photo, w - pad * 2, picH);
                Stretch(pic.rectTransform);
            }
            else if (picture)
            {
                var ic = Icon(card.transform, icon, picH * 0.92f);
                ic.rectTransform.anchorMin = ic.rectTransform.anchorMax = new Vector2(0.5f, 1);
                ic.rectTransform.anchoredPosition = new Vector2(0, -picTop - picH / 2);
            }

            // arriendo (o, si está hipotecada, las vueltas que le quedan: no cobra arriendo)
            float bodyTop = picture ? picTop + picH : pad + headH, bodyH = h - bodyTop - priceH;
            if (mortgaged)
            {
                var laps = Panel(card.transform, (pr.laps ?? 0) >= MORTGAGE_LAPS - 1 ? Red : Paleta.RojoProfundo, "vueltas", RoundSmall);
                TopBox(laps.rectTransform, bodyTop + (bodyH - 20 * scale) / 2, 20 * scale, 6 * scale);
                var lt = Label(laps.transform, $"Vuelta {pr.laps ?? 0} de {MORTGAGE_LAPS}", Mathf.RoundToInt(11 * scale), Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
                Stretch(lt.rectTransform);
            }
            else
            {
                string line = sq.Type == "property" ? "Arriendo " + Fmt(PropertyRents(sq)[pr != null ? pr.houses : 0])
                    : sq.Type == "port" ? "Desde " + Fmt(PORT_RENT[1]) : "Según los dados";
                string houses = pr != null && pr.houses > 0 ? (pr.houses == 5 ? "\n<color=" + Paleta.Html(Paleta.Edificio) + ">Edificio</color>" : $"\n<color={Paleta.Html(Paleta.VerdeCasas)}>{pr.houses} casa{(pr.houses > 1 ? "s" : "")}</color>") : "";
                var body = Label(card.transform, line + houses, Mathf.RoundToInt(13 * scale), Paleta.TextoTarjeta, TextAnchor.MiddleCenter);
                TopBox(body.rectTransform, bodyTop, bodyH, 2 * scale);
                body.lineSpacing = -10;
                body.enableAutoSizing = true;
                body.fontSizeMin = Mathf.RoundToInt(10 * scale);
                body.fontSizeMax = body.fontSize;
            }
            var price = Label(card.transform, Fmt(sq.Price), Mathf.RoundToInt(15 * scale), Ink, TextAnchor.MiddleCenter, FontStyle.Bold);
            price.rectTransform.anchorMin = new Vector2(0, 0);
            price.rectTransform.anchorMax = new Vector2(1, 0);
            price.rectTransform.pivot = new Vector2(0.5f, 0);
            price.rectTransform.sizeDelta = new Vector2(0, priceH);
            price.rectTransform.anchoredPosition = Vector2.zero;

            if (mortgaged)
            {
                var stamp = Label(card.transform, "HIPOTECADA", Mathf.RoundToInt(17 * scale), Red, TextAnchor.MiddleCenter, FontStyle.Bold);
                Stretch(stamp.rectTransform);
                stamp.rectTransform.localRotation = Quaternion.Euler(0, 0, 18);
                // sello: se achica hasta caber dentro de la tarjeta aunque vaya inclinado
                if (Fuentes.TituloGrueso != null) stamp.font = Fuentes.TituloGrueso;
                stamp.textWrappingMode = TMPro.TextWrappingModes.NoWrap;
                stamp.margin = new Vector4(14 * scale, 0, 14 * scale, 0);
                stamp.enableAutoSizing = true;
                stamp.fontSizeMin = 6;
                stamp.fontSizeMax = stamp.fontSize;
            }
            return card.rectTransform;
        }
    }

    // Detalle de una casilla con los botones de construir, vender e hipotecar.
    public static class SquareInfoView
    {
        static readonly Dictionary<string, string> Descriptions = new Dictionary<string, string>
        {
            { "start", "Cada vez que pasas por aquí cobras tu sueldo de $200.000." },
            { "jail", "Si caes aquí solo estás de visita. Para salir del calabozo: saca dobles, paga la fianza o usa una tarjeta." },
            { "free", "No pasa nada. Aprovecha de descansar." },
            { "gotojail", "Te llevan directo al calabozo, sin pasar por la Salida." },
            { "card", "Saca una tarjeta y haz lo que dice." },
        };

        // Foto del lugar recortada para llenar el recuadro, con el crédito del autor encima.
        public static void Photo(Transform parent, Texture2D tex, string credit, float w, float h)
        {
            var frame = Panel(parent, Paleta.Tinta, "foto", RoundSmall);
            Size(frame, h, h, w, w);
            frame.gameObject.AddComponent<Mask>().showMaskGraphic = true;
            var img = new GameObject("imagen", typeof(RectTransform)).AddComponent<RawImage>();
            img.transform.SetParent(frame.transform, false);
            Stretch(img.rectTransform);
            img.texture = tex;
            float target = w / h, a = tex.width / (float)tex.height;
            img.uvRect = a > target ? new Rect((1 - target / a) / 2, 0, target / a, 1) : new Rect(0, (1 - a / target) / 2, 1, a / target);
            img.raycastTarget = false;
            var band = Panel(frame.transform, new Color(0, 0, 0, 0.45f), "credito", null);
            band.sprite = null;
            band.rectTransform.anchorMin = Vector2.zero;
            band.rectTransform.anchorMax = new Vector2(1, 0);
            band.rectTransform.pivot = new Vector2(0.5f, 0);
            band.rectTransform.sizeDelta = new Vector2(0, 24);
            band.raycastTarget = false;
            var t = Label(band.transform, credit, 13, new Color(1, 1, 1, 0.92f), TextAnchor.MiddleRight);
            t.raycastTarget = false;
            Stretch(t.rectTransform, 10, 0, 10, 0);
        }

        public static void Build(RectTransform win, GameState s, Player me, int i, GameApp app)
        {
            var sq = SQUARES[i];
            var pr = s.PropAt(i);
            var owner = pr != null ? s.Get(pr.owner) : null;
            bool mine = owner != null && owner.id == me.id && s.status == "playing" && !me.bankrupt;

            var photo = FundoChile.View.PlacePhotos.Get(sq.Name, out var credit);
            if (photo != null) Photo(win, photo, credit.Credit, 592, 250);

            var row = Rect("contenido", win);
            HStack(row, 20, 0, TextAnchor.UpperLeft);
            // con tarjeta, el alto de la tarjeta; sin ella (impuestos, esquinas), solo lo que ocupa el texto
            float rowH = sq.Buyable ? 300 : -1;
            Size(row, rowH, rowH, -1, -1, -1, sq.Buyable ? 1 : -1);
            if (sq.Buyable) DeedCard.Make(row, i, pr, null, 1.4f, false, photo == null);
            var info = Rect("info", row);
            VStack(info, 6, 0);
            Size(info, rowH, rowH, 300, 300, 1);

            if (sq.Type == "property")
            {
                var rents = PropertyRents(sq);
                for (int h = 0; h < rents.Length; h++)
                {
                    string label = h == 0 ? "Arriendo" : h == 5 ? "Con edificio" : $"Con {h} casa{(h > 1 ? "s" : "")}";
                    bool hl = pr != null && pr.houses == h;
                    Label(info, (hl ? "<b>" : "") + $"{label}: {Fmt(rents[h])}" + (hl ? "  <color=" + Paleta.Html(Paleta.Rojo) + "><</color></b>" : ""), 19).gameObject.AddComponent<LayoutElement>().preferredHeight = 24;
                }
                var zone = string.Join(", ", GroupSquares(sq.Group).Select(g => SQUARES[g].Name));
                Label(info, $"Con toda la zona ({zone}) el arriendo sin casas se duplica. Cada casa cuesta {Fmt(GROUPS[sq.Group].House)}.", 16, Muted).gameObject.AddComponent<LayoutElement>().preferredHeight = 60;
            }
            if (sq.Type == "port")
                for (int n = 1; n < PORT_RENT.Length; n++)
                    Label(info, $"Con {n} puerto{(n > 1 ? "s" : "")}: {Fmt(PORT_RENT[n])}", 19).gameObject.AddComponent<LayoutElement>().preferredHeight = 24;
            if (sq.Type == "utility")
                Label(info, $"Arriendo: {UTILITY_MULT[1]} veces lo que salió en los dados (x1.000). Con los dos servicios, {UTILITY_MULT[2]} veces.", 19).gameObject.AddComponent<LayoutElement>().preferredHeight = 60;
            if (sq.Type == "tax") Label(info, $"Paga {Fmt(sq.Amount)} al fisco.", 20).gameObject.AddComponent<LayoutElement>().preferredHeight = 30;
            if (Descriptions.TryGetValue(sq.Type, out var desc)) Label(info, desc, 20).gameObject.AddComponent<LayoutElement>().preferredHeight = 60;

            if (sq.Buyable)
            {
                Label(info, $"Precio: <b>{Fmt(sq.Price)}</b>   ·   Hipoteca: {Fmt(sq.Price / 2)}", 18).gameObject.AddComponent<LayoutElement>().preferredHeight = 26;
                Label(info, "Dueño: " + (owner != null ? $"<b><color={owner.color}>{owner.name}</color></b>" : "el banco") + (pr != null && pr.mortgaged ? " (hipotecada)" : ""), 18).gameObject.AddComponent<LayoutElement>().preferredHeight = 26;
                if (pr != null && pr.mortgaged)
                    Label(info, $"<color={Paleta.Html(Paleta.RojoOscuro)}>Lleva {pr.laps ?? 0} de {MORTGAGE_LAPS} vueltas por la Salida. Si no se levanta la hipoteca antes de la vuelta {MORTGAGE_LAPS}, se remata entre los demás y el dueño recibe el 50%.</color>", 16).gameObject.AddComponent<LayoutElement>().preferredHeight = 64;
            }

            if (!mine) return;
            var grid = Rect("acciones", win);
            var gl = grid.gameObject.AddComponent<GridLayoutGroup>();
            gl.cellSize = new Vector2(285, 50);
            gl.spacing = new Vector2(10, 10);
            gl.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            gl.constraintCount = 2;
            Size(grid, 110, 110);
            if (sq.Type == "property")
            {
                var b = Button(grid, (pr.houses == 4 ? "Edificio" : "Casa") + $" ({Fmt(GROUPS[sq.Group].House)})", () => app.Act("build", a => a.square = i), Style.Primary, 18);
                b.interactable = pr.houses < 5 && !pr.mortgaged;
                var sell = Button(grid, $"Vender casa (+{Fmt(GROUPS[sq.Group].House / 2)})", () => app.Act("sellHouse", a => a.square = i), Style.Secondary, 18);
                sell.interactable = pr.houses > 0;
            }
            if (pr.mortgaged) Button(grid, $"Levantar hipoteca ({Fmt(UnmortgageCost(sq))})", () => app.Act("unmortgage", a => a.square = i), Style.Blue, 18);
            else
            {
                var m = Button(grid, $"Hipotecar (+{Fmt(sq.Price / 2)})", () => app.Act("mortgage", a => a.square = i), Style.Secondary, 18);
                m.interactable = pr.houses == 0;
            }
        }
    }

    // Ventana para armar una propuesta de intercambio: algo de cada lado, nunca a cambio de nada.
    public static class TradeView
    {
        // counter: la oferta recibida, para responderla con una contraoferta (parte de la misma oferta al revés)
        public static void Build(RectTransform win, GameApp app, Hud hud, Trade counter = null)
        {
            var s = app.State;
            var me = app.Me;
            var others = s.players.Where(p => p.id != me.id && !p.bankrupt && (counter == null || p.id == counter.from)).ToList();
            if (others.Count == 0) return;
            var to = others[0].id;
            var give = new HashSet<int>(counter != null ? counter.get.props : new List<int>());
            var get = new HashSet<int>(counter != null ? counter.give.props : new List<int>());
            int giveMoney = counter != null ? counter.get.money : 0, getMoney = counter != null ? counter.give.money : 0;
            bool forced = counter == null && Engine.MustTradeNow(s, me);

            var body = Rect("cuerpo", win);
            VStack(body, 10, 0);
            Size(body, 560, 560, -1, -1, -1, 1);

            void Rebuild()
            {
                Clear(body);
                s = app.State;
                me = app.Me;
                if (s == null || me == null) return;
                if (forced) Label(body, "<b>Ronda de negocios:</b> propone algo que ayude a completar zonas. El otro jugador puede rechazarlo.", 18, Blue).gameObject.AddComponent<LayoutElement>().preferredHeight = 28;

                if (counter != null)
                    Label(body, $"Cambia lo que quieras de su oferta y envíala: le toca decidir a <b>{s.Get(to).name}</b>.", 18, Ink).gameObject.AddComponent<LayoutElement>().preferredHeight = 44;
                var pick = Row(body, 8, 44);
                pick.gameObject.SetActive(counter == null);
                Label(pick, "Con:", 20, Ink, TextAnchor.MiddleLeft, FontStyle.Bold).gameObject.AddComponent<LayoutElement>().preferredWidth = 60;
                foreach (var o in others)
                {
                    var oid = o.id;
                    var b = Button(pick, o.name, () => { to = oid; get.Clear(); getMoney = 0; Rebuild(); }, o.id == to ? Style.Blue : Style.Secondary, 18);
                    Size(b, 44, 44, 150, 150);
                }

                var cols = Rect("columnas", body);
                HStack(cols, 16, 0, TextAnchor.UpperLeft, true);
                Size(cols, 440, 440, -1, -1, -1, 1);
                Side(cols, "Tú entregas", me, give, giveMoney, v => { giveMoney = v; }, Rebuild);
                Side(cols, "Pides a " + s.Get(to).name, s.Get(to), get, getMoney, v => { getMoney = v; }, Rebuild);

                bool ok = (give.Count > 0 || giveMoney > 0) && (get.Count > 0 || getMoney > 0);
                var foot = Row(body, 12, 56);
                var hint = Label(foot, ok ? "" : "Tiene que haber algo de ambos lados: no se vale pedir a cambio de nada.", 17, RedDark, TextAnchor.MiddleLeft, FontStyle.Italic);
                Size(hint, 50, 50, 300, 300, 1);
                var send = Button(foot, counter != null ? "Enviar contraoferta" : "Enviar propuesta", () =>
                {
                    app.Act(counter != null ? "counterTrade" : "proposeTrade", a =>
                    {
                        if (counter == null) a.to = to;
                        a.give = new Offer { money = giveMoney, props = give.ToList() };
                        a.get = new Offer { money = getMoney, props = get.ToList() };
                    }, false, err => { if (err == null) hud.CloseModal(); });
                }, Style.Primary, 20);
                send.interactable = ok;
                Size(send, 54, 54, 240, 240);
            }

            Rebuild();
        }

        static void Side(Transform parent, string title, Player p, HashSet<int> chosen, int money, System.Action<int> setMoney, System.Action rebuild)
        {
            var s = GameApp.I.State;
            var col = Panel(parent, Paper, "lado", null);
            VStack(col, 8, 14);
            Size(col, 440, 440, 300, 300, 1, 1);
            Label(col.transform, $"<b>{title}</b>  <color={Paleta.Html(Paleta.Apagado)}>(tiene {Fmt(p.money)})</color>", 20).gameObject.AddComponent<LayoutElement>().preferredHeight = 28;
            var content = Scroll(col.transform, out var sc);
            Size(sc, 300, 300, -1, -1, -1, 1);
            Object.DestroyImmediate(content.GetComponent<VerticalLayoutGroup>());
            var gl = content.gameObject.AddComponent<GridLayoutGroup>();
            gl.cellSize = new Vector2(104, 140);
            gl.spacing = new Vector2(8, 8);
            var props = Engine.PropsOf(s, p.id);
            if (props.Count == 0) Label(content, "Sin propiedades", 17, Muted);
            foreach (var i in props)
            {
                int idx = i;
                DeedCard.Make(content, i, s.PropAt(i), () => { if (!chosen.Remove(idx)) chosen.Add(idx); rebuild(); }, 0.84f, chosen.Contains(i));
            }
            var row = Row(col.transform, 8, 44);
            Label(row, "Plata:", 18).gameObject.AddComponent<LayoutElement>().preferredWidth = 70;
            var field = Input(row, "$0", 18, 9);
            field.contentType = TMP_InputField.ContentType.IntegerNumber;
            field.text = money > 0 ? (money * 1000).ToString() : "";
            Size(field, 44, 44, 160, 160, 1);
            field.onEndEdit.AddListener(v =>
            {
                long.TryParse(v, out var pesos);
                setMoney((int)System.Math.Max(0, pesos / 1000));
                rebuild();
            });
            Label(row, "pesos", 16, Muted).gameObject.AddComponent<LayoutElement>().preferredWidth = 60;
        }
    }
}
