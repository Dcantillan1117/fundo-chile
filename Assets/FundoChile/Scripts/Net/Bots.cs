// Jugadores de la máquina: deciden una acción a la vez, con calma para que se vea el juego.
// No depende de Unity, así que EngineTests también los hace jugar partidas completas.
using System;
using System.Collections.Generic;
using System.Linq;
using FundoChile.Core;

namespace FundoChile.Net
{
    public static class Bots
    {
        static readonly Random R = new Random();

        public static bool IsBot(string id) => id != null && id.StartsWith("bot-");

        // Devuelve la próxima acción que haría algún bot, o null si ninguno tiene nada que hacer.
        // Cada opción se prueba contra el motor antes de devolverla: si el motor la rechaza se pasa
        // a la siguiente, así un bot nunca se queda pegado repitiendo una acción inválida.
        public static GameAction Next(GameState s, long now, bool animating)
        {
            if (s == null || s.status != "playing") return null;
            foreach (var a in Candidates(s, animating))
            {
                if (a.now == 0) a.now = now;
                if (Engine.Reduce(s, a).Error == null) return a;
            }
            return null;
        }

        // Opciones en orden de preferencia; las últimas de cada caso son el plan de respaldo.
        static IEnumerable<GameAction> Candidates(GameState s, bool animating)
        {
            var au = s.auction;
            if (au != null)
            {
                foreach (var p in s.players.Where(p => IsBot(p.id) && !p.bankrupt && p.id != au.seller && p.id != au.bidder && !au.passed.Contains(p.id)))
                {
                    var sq = BoardData.SQUARES[au.square];
                    int next = au.bidder != null ? au.bid + 10 : au.min;
                    bool wants = next <= sq.Price * 0.9 && p.money - next > 250 && R.NextDouble() < 0.85;
                    if (wants) yield return new GameAction("bid") { playerId = p.id, amount = next };
                    yield return new GameAction("auctionPass") { playerId = p.id };
                }
                yield break;
            }

            var t = s.trade;
            if (t != null && IsBot(t.to))
            {
                // lo que entrega vale más si rompe una zona que el bot está juntando
                int giveValue = t.give.money + t.give.props.Sum(i => BoardData.SQUARES[i].Price);
                double getValue = t.get.money + t.get.props.Sum(i => BoardData.SQUARES[i].Price * (OwnsOtherInGroup(s, t.to, i) ? 1.3 : 1.0));
                bool accept = giveValue >= getValue * 1.15 && R.NextDouble() < 0.9;
                if (accept) yield return new GameAction("acceptTrade") { playerId = t.to };
                // si no está tan lejos, contraoferta: lo mismo pero pidiendo la diferencia en plata
                var proposer = s.Get(t.from);
                if (!accept && t.round < 2 && giveValue >= getValue * 0.7 && proposer != null)
                {
                    int extra = (int)Math.Ceiling((getValue * 1.2 - giveValue) / 10.0) * 10;
                    if (extra > 0 && proposer.money >= t.give.money + extra)
                        yield return new GameAction("counterTrade")
                        {
                            playerId = t.to,
                            give = new Offer { money = t.get.money, props = t.get.props.ToList() },
                            get = new Offer { money = t.give.money + extra, props = t.give.props.ToList() },
                        };
                }
                yield return new GameAction("rejectTrade") { playerId = t.to };
                yield break;
            }

            var cur = s.Current;
            if (cur == null || !IsBot(cur.id) || animating) yield break;
            var me = cur.id;

            if (cur.money < 0)
            {
                // vender parejo: primero en las propiedades que tienen más casas dentro de su zona
                var withHouses = Engine.PropsOf(s, me).Where(i => s.props[i].houses > 0).ToList();
                foreach (var i in withHouses.OrderByDescending(i => s.props[i].houses).ThenByDescending(i => BoardData.SQUARES[i].Price))
                {
                    var group = BoardData.GroupSquares(BoardData.SQUARES[i].Group);
                    if (s.props[i].houses == group.Max(g => s.props[g].houses))
                        yield return new GameAction("sellHouse") { playerId = me, square = i };
                }
                foreach (var i in withHouses)
                    yield return new GameAction("sellHouse") { playerId = me, square = i };
                foreach (var i in Engine.PropsOf(s, me).OrderBy(i => BoardData.SQUARES[i].Price))
                    if (!s.props[i].mortgaged) yield return new GameAction("mortgage") { playerId = me, square = i };
                yield return new GameAction("bankrupt") { playerId = me };
                yield break;
            }

            if (s.phase == "roll")
            {
                // ronda de negocios obligatoria, o a veces por iniciativa propia si le falta una para completar zona
                bool forced = Engine.MustTradeNow(s, cur);
                if (t == null && !s.turnProposed && (forced || R.NextDouble() < 0.3))
                    foreach (var a in TradeProposals(s, cur, forced)) yield return a;
                if (cur.inJail && cur.jailCards.Count > 0) yield return new GameAction("useJailCard") { playerId = me };
                if (cur.inJail && cur.money > 400 && R.NextDouble() < 0.5) yield return new GameAction("payJail") { playerId = me };
                yield return new GameAction("roll") { playerId = me };
                yield break;
            }

            if (s.phase == "buy" && s.pending != null)
            {
                var sq = BoardData.SQUARES[s.pending.square];
                if (cur.money - sq.Price >= 120) yield return new GameAction("buy") { playerId = me };
                yield return new GameAction("pass") { playerId = me };
                yield break;
            }

            if (s.phase == "end")
            {
                // construir si tiene zonas completas y plata de sobra
                foreach (var i in Engine.PropsOf(s, me))
                {
                    var sq = BoardData.SQUARES[i];
                    if (sq.Type != "property" || !Engine.OwnsGroup(s, me, sq.Group)) continue;
                    int cost = BoardData.GROUPS[sq.Group].House;
                    if (cur.money - cost < 350) continue;
                    var group = BoardData.GroupSquares(sq.Group);
                    if (group.Any(g => s.props[g].mortgaged)) continue;
                    int min = group.Min(g => s.props[g].houses);
                    if (s.props[i].houses == min && min < 5) yield return new GameAction("build") { playerId = me, square = i };
                }
                foreach (var i in Engine.PropsOf(s, me))
                {
                    var pr = s.props[i];
                    if (pr.mortgaged && cur.money - BoardData.UnmortgageCost(BoardData.SQUARES[i]) > 500)
                        yield return new GameAction("unmortgage") { playerId = me, square = i };
                }
                yield return new GameAction("endTurn") { playerId = me };
            }
        }

        static bool OwnsOtherInGroup(GameState s, string id, int idx)
        {
            var sq = BoardData.SQUARES[idx];
            if (sq.Type != "property") return false;
            return BoardData.GroupSquares(sq.Group).Any(g => g != idx && s.PropAt(g)?.owner == id);
        }

        static GameAction Propose(string from, string to, Offer give, Offer get)
            => new GameAction("proposeTrade") { playerId = from, to = to, give = give, get = get };

        static Offer Money(int m) => new Offer { money = m };
        static Offer Props(int i) => new Offer { props = new List<int> { i } };

        // Intercambios que propone un bot. Primero los que le completan una zona (paga bien por ellos);
        // si la ronda de negocios lo obliga, cualquier oferta válida, y al final un trueque mínimo de plata.
        static IEnumerable<GameAction> TradeProposals(GameState s, Player cur, bool forced)
        {
            var me = cur.id;
            var others = s.players.Where(x => x.id != me && !x.bankrupt).ToList();
            var mine = Engine.PropsOf(s, me);

            foreach (var o in others)
                foreach (var i in Engine.PropsOf(s, o.id))
                {
                    var sq = BoardData.SQUARES[i];
                    if (sq.Type != "property") continue;
                    var group = BoardData.GroupSquares(sq.Group);
                    if (!group.All(g => g == i || s.PropAt(g)?.owner == me)) continue;
                    int offer = (int)Math.Round(sq.Price * 1.5 / 10.0) * 10;
                    if (cur.money - offer >= 150) yield return Propose(me, o.id, Money(offer), Props(i));
                    var swap = mine.Where(m => BoardData.SQUARES[m].Group != sq.Group && BoardData.SQUARES[m].Price >= sq.Price * 1.3 && !OwnsOtherInGroup(s, me, m))
                                   .OrderBy(m => BoardData.SQUARES[m].Price).Cast<int?>().FirstOrDefault();
                    if (swap.HasValue) yield return Propose(me, o.id, Props(swap.Value), Props(i));
                }
            if (!forced) yield break;

            foreach (var o in others)
                foreach (var i in Engine.PropsOf(s, o.id))
                {
                    if (cur.money > 0) yield return Propose(me, o.id, Money(Math.Min(cur.money, BoardData.SQUARES[i].Price)), Props(i));
                    foreach (var m in mine.Take(3)) yield return Propose(me, o.id, Props(m), Props(i));
                }
            foreach (var o in others.Where(x => x.money > 0))
            {
                if (cur.money > 0) yield return Propose(me, o.id, Money(1), Money(1));
                foreach (var m in mine) yield return Propose(me, o.id, Props(m), Money(1));
            }
        }
    }
}
