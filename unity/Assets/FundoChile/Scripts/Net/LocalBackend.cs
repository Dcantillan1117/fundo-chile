// Modo práctica: la sala vive en memoria y los demás jugadores los maneja la máquina.
using System;
using System.Collections.Generic;
using System.Linq;
using FundoChile.Core;

namespace FundoChile.Net
{
    public class LocalBackend : IBackend
    {
        readonly Dictionary<string, GameState> rooms = new Dictionary<string, GameState>();
        string code;
        Action<GameState> listener;

        public string Mode => "local";
        public long Now() => DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

        public void Subscribe(string c, Action<GameState> onState)
        {
            code = c;
            listener = onState;
            rooms.TryGetValue(c, out var s);
            listener?.Invoke(s);
        }

        public void Unsubscribe()
        {
            listener = null;
            code = null;
        }

        public GameState Peek(string c) => rooms.TryGetValue(c, out var s) ? s : null;

        public void Dispatch(string c, GameAction action, Action<string> done)
        {
            if (action.now == 0) action.now = Now();
            rooms.TryGetValue(c, out var prev);
            var r = Engine.Reduce(prev, action);
            if (r.Error != null)
            {
                done?.Invoke(r.Error);
                return;
            }
            rooms[c] = r.State;
            if (c == code) listener?.Invoke(r.State);
            done?.Invoke(null);
        }
    }

    // Jugadores de la máquina: deciden una acción a la vez, con calma para que se vea el juego.
    public static class Bots
    {
        static readonly Random R = new Random();

        public static bool IsBot(string id) => id != null && id.StartsWith("bot-");

        // Devuelve la próxima acción que haría algún bot, o null si ninguno tiene nada que hacer.
        public static GameAction Next(GameState s, long now, bool animating)
        {
            if (s == null || s.status != "playing") return null;

            var au = s.auction;
            if (au != null)
            {
                foreach (var p in s.players.Where(p => IsBot(p.id) && !p.bankrupt && p.id != au.seller && p.id != au.bidder && !au.passed.Contains(p.id)))
                {
                    var sq = BoardData.SQUARES[au.square];
                    int next = au.bidder != null ? au.bid + 10 : au.min;
                    bool wants = next <= sq.Price * 0.9 && p.money - next > 250 && R.NextDouble() < 0.85;
                    return wants ? new GameAction("bid") { playerId = p.id, amount = next } : new GameAction("auctionPass") { playerId = p.id };
                }
                return null;
            }

            var t = s.trade;
            if (t != null && IsBot(t.to))
            {
                int giveValue = t.give.money + t.give.props.Sum(i => BoardData.SQUARES[i].Price);
                int getValue = t.get.money + t.get.props.Sum(i => BoardData.SQUARES[i].Price);
                bool accept = giveValue >= getValue * 1.15 && R.NextDouble() < 0.9;
                return new GameAction(accept ? "acceptTrade" : "rejectTrade") { playerId = t.to };
            }

            var cur = s.Current;
            if (cur == null || !IsBot(cur.id) || animating) return null;
            var me = cur.id;

            if (cur.money < 0)
            {
                foreach (var i in Engine.PropsOf(s, me))
                {
                    var pr = s.props[i];
                    if (pr.houses > 0) return new GameAction("sellHouse") { playerId = me, square = i };
                }
                foreach (var i in Engine.PropsOf(s, me))
                    if (!s.props[i].mortgaged) return new GameAction("mortgage") { playerId = me, square = i };
                return new GameAction("bankrupt") { playerId = me };
            }

            if (s.phase == "roll")
            {
                if (Engine.MustTradeNow(s, cur) && t == null)
                {
                    var other = s.players.FirstOrDefault(x => x.id != me && !x.bankrupt && Engine.PropsOf(s, x.id).Count > 0);
                    if (other != null)
                    {
                        int theirs = Engine.PropsOf(s, other.id)[0];
                        int offerMoney = Math.Max(1, Math.Min(cur.money, BoardData.SQUARES[theirs].Price));
                        if (cur.money > 0)
                            return new GameAction("proposeTrade") { playerId = me, to = other.id, give = new Offer { money = offerMoney }, get = new Offer { props = new List<int> { theirs } } };
                    }
                }
                if (cur.inJail && cur.jailCards.Count > 0) return new GameAction("useJailCard") { playerId = me };
                if (cur.inJail && cur.money > 400 && R.NextDouble() < 0.5) return new GameAction("payJail") { playerId = me };
                return new GameAction("roll") { playerId = me };
            }

            if (s.phase == "buy" && s.pending != null)
            {
                var sq = BoardData.SQUARES[s.pending.square];
                bool buy = cur.money - sq.Price >= 120;
                return new GameAction(buy ? "buy" : "pass") { playerId = me };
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
                    if (s.props[i].houses == min && min < 5) return new GameAction("build") { playerId = me, square = i };
                }
                foreach (var i in Engine.PropsOf(s, me))
                {
                    var pr = s.props[i];
                    if (pr.mortgaged && cur.money - BoardData.UnmortgageCost(BoardData.SQUARES[i]) > 500)
                        return new GameAction("unmortgage") { playerId = me, square = i };
                }
                return new GameAction("endTurn") { playerId = me };
            }
            return null;
        }
    }
}
