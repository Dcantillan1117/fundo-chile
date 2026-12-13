// Motor del juego: funciones puras. Reduce(estado, acción) -> estado nuevo o error.
using System;
using System.Collections.Generic;
using System.Linq;
using static FundoChile.Core.BoardData;

namespace FundoChile.Core
{
    public class GameError : Exception
    {
        public GameError(string m) : base(m) { }
    }

    public struct ReduceResult
    {
        public GameState State;
        public string Error;
    }

    public static class Engine
    {
        const int LOG_LIMIT = 80;
        [ThreadStatic] static long NOW;
        static readonly Random Rng = new Random();
        static readonly object RngLock = new object();

        static int Rand(int n) { lock (RngLock) return Rng.Next(n); }
        static int Die() => Rand(6) + 1;
        static List<T> Shuffle<T>(IEnumerable<T> src)
        {
            var a = src.ToList();
            for (int i = a.Count - 1; i > 0; i--)
            {
                int j = Rand(i + 1);
                (a[i], a[j]) = (a[j], a[i]);
            }
            return a;
        }

        static void Fail(string m) => throw new GameError(m);

        static void Log(GameState s, string m, string k = null, string by = null, string color = null)
            => s.log.Add(new LogEntry { t = NOW, m = m, k = k, by = by, color = color });

        static void SetPhase(GameState s, string phase)
        {
            s.phase = phase;
            s.phaseAt = NOW;
        }

        static Player NewPlayer(GameState s, string id, string name)
        {
            var usedT = new HashSet<string>(s.players.Select(p => p.token));
            var usedC = new HashSet<string>(s.players.Select(p => p.color));
            return new Player
            {
                id = id, name = name,
                token = TOKENS.FirstOrDefault(t => !usedT.Contains(t)),
                color = COLORS.FirstOrDefault(c => !usedC.Contains(c)),
                money = START_MONEY, pos = 0,
            };
        }

        static string CleanName(string name)
        {
            var n = (name ?? "").Trim();
            if (n.Length > 16) n = n.Substring(0, 16);
            if (n.Length == 0) Fail("Escribe tu nombre.");
            return n;
        }

        public static GameState CreateState(string code, string playerId, string name)
        {
            var s = new GameState
            {
                code = code, status = "lobby", hostId = playerId,
                turn = 0, phase = "roll", phaseAt = NOW, rollId = 0, doubles = 0,
                decks = new Decks
                {
                    fortuna = Shuffle(Enumerable.Range(0, CARDS["fortuna"].Length)),
                    cosas = Shuffle(Enumerable.Range(0, CARDS["cosas"].Length)),
                },
                rev = 1,
            };
            s.players.Add(NewPlayer(s, playerId, CleanName(name)));
            Log(s, $"{s.players[0].name} creó la sala {code}.");
            return s;
        }

        // ---------- helpers ----------
        static List<Player> Active(GameState s) => s.players.Where(p => !p.bankrupt).ToList();

        static void RequirePlaying(GameState s)
        {
            if (s.status != "playing") Fail("La partida no está en curso.");
        }

        static Player RequireMe(GameState s, GameAction a)
        {
            var p = s.Get(a.playerId);
            if (p == null) Fail("No estás en esta sala.");
            if (p.bankrupt) Fail("Quedaste en quiebra, solo puedes mirar.");
            return p;
        }

        static Player RequireTurn(GameState s, GameAction a)
        {
            RequirePlaying(s);
            var p = RequireMe(s, a);
            if (s.Current.id != p.id) Fail("No es tu turno.");
            return p;
        }

        static void RequireNoAuction(GameState s)
        {
            if (s.auction != null) Fail("Espera a que termine la subasta.");
        }

        public static bool OwnsGroup(GameState s, string ownerId, string group)
            => GroupSquares(group).All(i => s.PropAt(i) != null && s.PropAt(i).owner == ownerId);

        public static bool OwnsAnyGroup(GameState s, string ownerId) => GROUPS.Keys.Any(g => OwnsGroup(s, ownerId, g));

        public static bool AllSold(GameState s)
        {
            for (int i = 0; i < SQUARES.Length; i++) if (SQUARES[i].Buyable && s.PropAt(i) == null) return false;
            return true;
        }

        public static List<int> PropsOf(GameState s, string id)
            => s.props.Where(kv => kv.Value.owner == id).Select(kv => kv.Key).OrderBy(i => i).ToList();

        // Ronda obligatoria de negocios: cuando el banco ya no tiene propiedades, quien no tiene
        // ninguna zona completa debe proponer un intercambio antes de tirar los dados.
        public static bool MustTradeNow(GameState s, Player p)
        {
            if (p == null || s.status != "playing" || s.phase != "roll") return false;
            if (s.Current.id != p.id || s.turnProposed || s.trade != null || s.auction != null) return false;
            if (!AllSold(s) || OwnsAnyGroup(s, p.id)) return false;
            return p.money > 0 || PropsOf(s, p.id).Count > 0;
        }

        static bool GroupHasHouses(GameState s, string group) => GroupSquares(group).Any(i => s.PropAt(i) != null && s.PropAt(i).houses > 0);

        public static int RentFor(GameState s, int idx, int diceSum = 0)
        {
            var sq = SQUARES[idx];
            var pr = s.PropAt(idx);
            if (pr == null || pr.mortgaged) return 0;
            if (sq.Type == "property")
            {
                var rents = PropertyRents(sq);
                if (pr.houses > 0) return rents[pr.houses];
                return rents[0] * (OwnsGroup(s, pr.owner, sq.Group) ? 2 : 1);
            }
            if (sq.Type == "port")
            {
                int n = SquaresOfType("port").Count(i => s.PropAt(i) != null && s.PropAt(i).owner == pr.owner);
                return PORT_RENT[n];
            }
            if (sq.Type == "utility")
            {
                int n = SquaresOfType("utility").Count(i => s.PropAt(i) != null && s.PropAt(i).owner == pr.owner);
                int sum = diceSum != 0 ? diceSum : (s.dice != null ? s.dice[0] + s.dice[1] : 7);
                return sum * UTILITY_MULT[n];
            }
            return 0;
        }

        static void Pay(GameState s, Player from, Player to, int amount)
        {
            from.money -= amount;
            if (to != null) to.money += amount;
            if (from.money < 0) from.lastCreditor = to?.id;
        }

        static void Salary(GameState s, Player p)
        {
            p.money += SALARY;
            Log(s, $"{p.name} pasa por la Salida y cobra {Fmt(SALARY)}.");
            MortgageLap(s, p);
        }

        // Cada vez que el dueño pasa por la Salida, sus hipotecas suman una vuelta.
        // A la tercera, si no la levantó, la propiedad se subasta entre los demás y él recibe la mitad.
        static void MortgageLap(GameState s, Player p)
        {
            var due = new List<int>();
            foreach (var i in PropsOf(s, p.id))
            {
                var pr = s.props[i];
                if (!pr.mortgaged) continue;
                pr.laps = (pr.laps ?? 0) + 1;
                if (pr.laps >= MORTGAGE_LAPS) due.Add(i);
                else if (pr.laps == MORTGAGE_LAPS - 1)
                    Log(s, $"⚠️ {p.name}: a la hipoteca de {SQUARES[i].Name} le queda 1 vuelta. Levántala o se remata.");
            }
            foreach (var i in due)
            {
                s.props.Remove(i);
                Log(s, $"🏦 {p.name} no levantó la hipoteca de {SQUARES[i].Name}: se remata entre los demás.");
            }
            QueueAuctions(s, due.Select(sq => new AuctionItem { square = sq, seller = p.id }).ToList());
        }

        static void SendToJail(GameState s, Player p)
        {
            p.pos = JAIL_POS;
            p.inJail = true;
            p.jailTurns = 0;
            s.doubles = 0;
            s.lastLanded = JAIL_POS;
            AddStop(s, p, jump: true);
            Log(s, $"🚓 {p.name} se va al calabozo.");
        }

        // Duración aproximada de la animación del recorrido, igual a la que hace cada cliente.
        public static long PathMs(PathInfo path)
        {
            if (path == null) return 0;
            long ms = 0;
            int pos = path.start;
            for (int k = 0; k < path.stops.Count; k++)
            {
                var st = path.stops[k];
                if (st.jump) ms += JUMP_MS + STEP_MS;
                else
                {
                    int fwd = ((st.pos - pos) % 40 + 40) % 40;
                    int n = fwd >= 37 ? 40 - fwd : fwd;
                    int ticks = fwd > 12 && fwd < 37 ? 12 + (int)Math.Ceiling((n - 12) / 2.0) : n;
                    ms += (ticks + 1) * STEP_MS;
                }
                if (st.card && k < path.stops.Count - 1) ms += CARD_HOLD_MS;
                pos = st.pos;
            }
            return ms;
        }

        // Desde cuándo cuenta el fin de turno automático: después de la última acción y de la animación.
        public static long AutoEndFrom(GameState s)
        {
            long anim = s.path != null ? s.path.at + PathMs(s.path) : 0;
            return Math.Max(s.phaseAt, anim);
        }

        // Recorrido de la jugada, para que cada cliente anime las paradas en orden.
        static void AddStop(GameState s, Player p, bool jump = false)
        {
            if (s.path == null || s.path.id != s.rollId || s.path.player != p.id) return;
            s.path.stops.Add(new PathStop { pos = p.pos, jump = jump });
        }

        static void MoveBy(GameState s, Player p, int steps, int diceSum)
        {
            if (steps > 0 && p.pos + steps >= 40) Salary(s, p);
            p.pos = ((p.pos + steps) % 40 + 40) % 40;
            AddStop(s, p);
            Land(s, p, diceSum);
        }

        static void MoveTo(GameState s, Player p, int to, int diceSum)
        {
            if (to <= p.pos) Salary(s, p);
            p.pos = to;
            AddStop(s, p);
            Land(s, p, diceSum);
        }

        static void Land(GameState s, Player p, int diceSum)
        {
            var sq = SQUARES[p.pos];
            s.lastLanded = p.pos;
            if (sq.Buyable)
            {
                var pr = s.PropAt(p.pos);
                if (pr == null)
                {
                    s.pending = new Pending { type = "buy", square = p.pos };
                    Log(s, $"{p.name} cae en {sq.Name} (en venta por {Fmt(sq.Price)}).");
                }
                else if (pr.owner == p.id) Log(s, $"{p.name} cae en su propia propiedad, {sq.Name}.");
                else if (pr.mortgaged) Log(s, $"{p.name} cae en {sq.Name}, pero está hipotecada: no paga.");
                else
                {
                    var owner = s.Get(pr.owner);
                    int rent = RentFor(s, p.pos, diceSum);
                    Pay(s, p, owner, rent);
                    s.lastRent = new LastRent { rollId = s.rollId, payerId = p.id, ownerId = owner.id, square = p.pos, amount = rent };
                    Log(s, $"{p.name} paga {Fmt(rent)} de arriendo a {owner.name} por {sq.Name}.");
                }
                return;
            }
            switch (sq.Type)
            {
                case "tax":
                    Pay(s, p, null, sq.Amount);
                    Log(s, $"{p.name} paga {Fmt(sq.Amount)} de {sq.Name}.");
                    break;
                case "card":
                    DrawCard(s, p, sq.Deck, diceSum);
                    break;
                case "gotojail":
                    Log(s, $"{p.name} cae en el {sq.Name}.");
                    SendToJail(s, p);
                    break;
                case "free":
                    Log(s, $"{p.name} disfruta el {sq.Name}.");
                    break;
                case "jail":
                    Log(s, $"{p.name} pasa a visitar el calabozo.");
                    break;
            }
        }

        static void DrawCard(GameState s, Player p, string deckName, int diceSum)
        {
            var deck = s.decks.Get(deckName);
            int ci = deck[0];
            deck.RemoveAt(0);
            var card = CARDS[deckName][ci];
            if (card.Kind != "jailFree") deck.Add(ci);
            s.lastCard = new LastCard { deck = deckName, text = card.Text, player = p.name, playerId = p.id, from = p.pos, rollId = s.rollId };
            if (s.path != null && s.path.id == s.rollId && s.path.stops.Count > 0) s.path.stops[s.path.stops.Count - 1].card = true;
            var deckSq = SQUARES.First(q => q.Deck == deckName);
            Log(s, $"🃏 {p.name} saca {deckSq.Name}: \"{card.Text}\"");
            var others = Active(s).Where(o => o.id != p.id).ToList();
            switch (card.Kind)
            {
                case "money":
                    if (card.Amount > 0) p.money += card.Amount;
                    else Pay(s, p, null, -card.Amount);
                    break;
                case "moveTo": MoveTo(s, p, card.To, diceSum); break;
                case "moveBy": MoveBy(s, p, card.Steps, diceSum); break;
                case "jail": SendToJail(s, p); break;
                case "jailFree": p.jailCards.Add(deckName); break;
                case "repairs":
                {
                    int total = 0;
                    foreach (var kv in s.props)
                    {
                        if (kv.Value.owner != p.id || SQUARES[kv.Key].Type != "property") continue;
                        total += kv.Value.houses == 5 ? card.Hotel : kv.Value.houses * card.House;
                    }
                    Pay(s, p, null, total);
                    Log(s, $"{p.name} paga {Fmt(total)} en reparaciones.");
                    break;
                }
                case "payEach": foreach (var o in others) Pay(s, p, o, card.Amount); break;
                case "collectEach": foreach (var o in others) Pay(s, o, p, card.Amount); break;
            }
        }

        static void AfterMove(GameState s, Player p, bool again)
        {
            bool canAgain = again && !p.inJail;
            if (s.pending != null)
            {
                s.pending.again = canAgain;
                SetPhase(s, "buy");
            }
            else SetPhase(s, canAgain ? "roll" : "end");
        }

        static void FinishPending(GameState s)
        {
            bool again = s.pending != null && s.pending.again;
            s.pending = null;
            SetPhase(s, again ? "roll" : "end");
        }

        static void NextTurn(GameState s)
        {
            s.doubles = 0;
            s.pending = null;
            s.turnProposed = false;
            if (Active(s).Count == 0) return;
            int i = s.turn;
            do { i = (i + 1) % s.players.Count; } while (s.players[i].bankrupt);
            s.turn = i;
            SetPhase(s, "roll");
            Log(s, $"Turno de {s.players[i].name}.", "turn");
        }

        static void ReplaceId(GameState s, string oldId, string newId)
        {
            foreach (var p in s.players)
            {
                if (p.id == oldId) p.id = newId;
                if (p.lastCreditor == oldId) p.lastCreditor = newId;
            }
            foreach (var pr in s.props.Values) if (pr.owner == oldId) pr.owner = newId;
            if (s.hostId == oldId) s.hostId = newId;
            if (s.winner == oldId) s.winner = newId;
            if (s.trade != null)
            {
                if (s.trade.from == oldId) s.trade.from = newId;
                if (s.trade.to == oldId) s.trade.to = newId;
            }
            var au = s.auction;
            if (au != null)
            {
                if (au.bidder == oldId) au.bidder = newId;
                if (au.seller == oldId) au.seller = newId;
                au.passed = au.passed.Select(x => x == oldId ? newId : x).ToList();
                foreach (var q in au.queue) if (q.seller == oldId) q.seller = newId;
            }
        }

        static Prop OwnedProp(GameState s, Player p, int idx)
        {
            var pr = s.PropAt(idx);
            if (pr == null || pr.owner != p.id) Fail("Esa propiedad no es tuya.");
            return pr;
        }

        static bool Tradeable(GameState s, int idx)
        {
            var sq = SQUARES[idx];
            return sq.Type != "property" || !GroupHasHouses(s, sq.Group);
        }

        static Offer CleanOffer(Offer o)
        {
            return new Offer
            {
                money = Math.Max(0, o?.money ?? 0),
                props = o?.props != null ? o.props.Distinct().ToList() : new List<int>(),
            };
        }
        static bool OfferEmpty(Offer o) => o.money == 0 && o.props.Count == 0;

        // ---------- subastas ----------
        // seller: dueño de una hipoteca vencida (recibe 50%), o null si viene de una quiebra.
        static List<Player> Bidders(GameState s, Auction au) => Active(s).Where(p => p.id != au.seller).ToList();

        static void OpenNextAuction(GameState s, List<AuctionItem> queue)
        {
            while (queue.Count > 0)
            {
                var item = queue[0];
                queue.RemoveAt(0);
                var sq = SQUARES[item.square];
                var au = new Auction
                {
                    square = item.square, seller = item.seller, queue = queue, bid = 0, bidder = null,
                    min = (int)Math.Ceiling(sq.Price * 0.5), endsAt = NOW + AUCTION_MS,
                };
                if (Bidders(s, au).Count == 0)
                {
                    Log(s, $"🔨 Nadie puede ofrecer por {sq.Name}: vuelve al banco.");
                    continue;
                }
                s.auction = au;
                Log(s, $"🔨 Se subasta {sq.Name}. Oferta mínima: {Fmt(au.min)}.");
                return;
            }
            s.auction = null;
        }

        static void QueueAuctions(GameState s, List<AuctionItem> items)
        {
            if (items.Count == 0) return;
            if (s.auction != null) s.auction.queue.AddRange(items);
            else OpenNextAuction(s, items);
        }

        static void CloseAuctionNow(GameState s)
        {
            var au = s.auction;
            var sq = SQUARES[au.square];
            var winner = au.bidder != null ? s.Get(au.bidder) : null;
            if (winner != null && !winner.bankrupt && winner.money >= au.bid)
            {
                winner.money -= au.bid;
                s.props[au.square] = new Prop { owner = winner.id, houses = 0, mortgaged = false };
                Log(s, $"🔨 ¡Vendida! {winner.name} se queda con {sq.Name} por {Fmt(au.bid)}.");
                var seller = au.seller != null ? s.Get(au.seller) : null;
                if (seller != null && !seller.bankrupt)
                {
                    int share = au.bid / 2;
                    seller.money += share;
                    Log(s, $"{seller.name} recibe {Fmt(share)} (50% del remate).");
                }
            }
            else Log(s, $"🔨 Nadie ofreció por {sq.Name}: vuelve al banco.");
            OpenNextAuction(s, au.queue);
            s.phaseAt = NOW;
        }

        // Si todos los que pueden ofrecer ya pasaron (menos quien va ganando), se cierra al tiro.
        static void MaybeCloseEarly(GameState s)
        {
            var au = s.auction;
            var waiting = Bidders(s, au).Where(p => p.id != au.bidder && !au.passed.Contains(p.id)).ToList();
            if (waiting.Count == 0) CloseAuctionNow(s);
        }

        static void ValidateOffer(GameState s, Player p, Offer offer)
        {
            if (p.money < offer.money) Fail($"{p.name} no tiene {Fmt(offer.money)}.");
            foreach (var i in offer.props)
            {
                var pr = s.PropAt(i);
                string nm = i >= 0 && i < SQUARES.Length ? SQUARES[i].Name : "Esa propiedad";
                if (pr == null || pr.owner != p.id) Fail($"{nm} ya no es de {p.name}.");
                if (!Tradeable(s, i)) Fail($"{SQUARES[i].Name} tiene casas en su zona: véndelas antes de cambiarla.");
            }
        }

        static int Square(GameAction a)
        {
            int i = a.square ?? -1;
            if (i < 0 || i >= SQUARES.Length) Fail("Esa casilla no existe.");
            return i;
        }

        // ---------- acciones ----------
        static void Apply(GameState s, GameAction a)
        {
            switch (a.type)
            {
                case "join":
                {
                    if (s.Get(a.playerId) != null) return;
                    var name = CleanName(a.name);
                    var same = s.players.Find(p => string.Equals(p.name, name, StringComparison.OrdinalIgnoreCase));
                    if (s.status == "lobby")
                    {
                        if (same != null) Fail("Ese nombre ya está en uso en la sala.");
                        if (s.players.Count >= MAX_PLAYERS) Fail("La sala está llena (máximo 6).");
                        var p = NewPlayer(s, a.playerId, name);
                        s.players.Add(p);
                        Log(s, $"{p.token} {p.name} entró a la sala.");
                        return;
                    }
                    if (same == null) Fail("La partida ya empezó. Para volver, entra con el mismo nombre que usabas.");
                    ReplaceId(s, same.id, a.playerId);
                    Log(s, $"{same.name} volvió a conectarse.");
                    return;
                }
                case "leave":
                {
                    if (s.status != "lobby") Fail("No puedes salir con la partida en curso: ríndete si quieres retirarte.");
                    var p = s.Get(a.playerId);
                    if (p == null) return;
                    s.players.Remove(p);
                    if (s.hostId == p.id && s.players.Count > 0) s.hostId = s.players[0].id;
                    Log(s, $"{p.name} salió de la sala.");
                    return;
                }
                case "chooseToken":
                {
                    if (s.status != "lobby") Fail("La ficha se elige antes de empezar.");
                    var p = s.Get(a.playerId);
                    if (p == null) Fail("No estás en esta sala.");
                    if (!TOKENS.Contains(a.token)) Fail("Esa ficha no existe.");
                    if (s.players.Any(o => o.id != p.id && o.token == a.token)) Fail("Otro jugador ya eligió esa ficha.");
                    p.token = a.token;
                    return;
                }
                case "start":
                {
                    if (s.status != "lobby") Fail("La partida ya empezó.");
                    if (s.hostId != a.playerId) Fail("Solo quien creó la sala puede comenzar.");
                    if (s.players.Count < MIN_PLAYERS) Fail("Se necesitan al menos 2 jugadores.");
                    s.players = Shuffle(s.players);
                    s.status = "playing";
                    s.turn = 0;
                    SetPhase(s, "roll");
                    Log(s, "¡Comienza la partida! El orden de turnos se sorteó.");
                    Log(s, $"Turno de {s.players[0].name}.", "turn");
                    return;
                }
                case "roll": Roll(s, a); return;
                case "buy":
                {
                    var p = RequireTurn(s, a);
                    if (s.phase != "buy" || s.pending == null) Fail("No hay nada que comprar ahora.");
                    var sq = SQUARES[s.pending.square];
                    if (p.money < sq.Price) Fail("No te alcanza la plata.");
                    p.money -= sq.Price;
                    s.props[s.pending.square] = new Prop { owner = p.id, houses = 0, mortgaged = false };
                    Log(s, $"🏷️ {p.name} compra {sq.Name} por {Fmt(sq.Price)}.");
                    FinishPending(s);
                    return;
                }
                case "pass":
                {
                    var p = RequireTurn(s, a);
                    if (s.phase != "buy" || s.pending == null) Fail("No hay nada que decidir ahora.");
                    Log(s, $"{p.name} no compra {SQUARES[s.pending.square].Name}.");
                    FinishPending(s);
                    return;
                }
                case "endTurn":
                {
                    var p = RequireTurn(s, a);
                    RequireNoAuction(s);
                    if (s.phase == "buy") Fail("Primero decide si compras.");
                    if (s.phase != "end") Fail("Todavía te toca lanzar los dados.");
                    if (p.money < 0) Fail("Tienes deudas: hipoteca, vende casas o declárate en quiebra.");
                    NextTurn(s);
                    return;
                }
                case "autoEnd":
                {
                    RequirePlaying(s);
                    RequireNoAuction(s);
                    var p = s.Current;
                    if (s.phase != "end" || p.money < 0) Fail("El turno no se puede terminar solo.");
                    if (NOW < AutoEndFrom(s) + AUTO_END_MS - 300) Fail("Todavía no.");
                    Log(s, $"⏱️ Se terminó el turno de {p.name} automáticamente.");
                    NextTurn(s);
                    return;
                }
                case "payJail":
                {
                    var p = RequireTurn(s, a);
                    if (!p.inJail || s.phase != "roll") Fail("No estás en el calabozo.");
                    if (p.money < JAIL_FINE) Fail("No te alcanza para la fianza.");
                    p.money -= JAIL_FINE;
                    p.inJail = false;
                    p.jailTurns = 0;
                    Log(s, $"{p.name} paga {Fmt(JAIL_FINE)} de fianza y sale del calabozo.");
                    return;
                }
                case "useJailCard":
                {
                    var p = RequireTurn(s, a);
                    if (!p.inJail || s.phase != "roll") Fail("No estás en el calabozo.");
                    if (p.jailCards.Count == 0) Fail("No tienes tarjeta para salir.");
                    var deck = p.jailCards[p.jailCards.Count - 1];
                    p.jailCards.RemoveAt(p.jailCards.Count - 1);
                    s.decks.Get(deck).Add(Array.FindIndex(CARDS[deck], c => c.Kind == "jailFree"));
                    p.inJail = false;
                    p.jailTurns = 0;
                    Log(s, $"{p.name} usa su tarjeta y sale del calabozo.");
                    return;
                }
                case "build":
                {
                    RequirePlaying(s);
                    var p = RequireMe(s, a);
                    int idx = Square(a);
                    var pr = OwnedProp(s, p, idx);
                    var sq = SQUARES[idx];
                    if (sq.Type != "property") Fail("Aquí no se puede construir.");
                    var group = GroupSquares(sq.Group);
                    if (!OwnsGroup(s, p.id, sq.Group)) Fail($"Necesitas toda la zona {GROUPS[sq.Group].Name} para construir.");
                    if (group.Any(i => s.props[i].mortgaged)) Fail("Hay propiedades hipotecadas en la zona.");
                    if (pr.houses >= 5) Fail("Ya tiene edificio.");
                    int min = group.Min(i => s.props[i].houses);
                    if (pr.houses > min) Fail("Construye parejo: primero en las otras propiedades de la zona.");
                    int cost = GROUPS[sq.Group].House;
                    if (p.money < cost) Fail("No te alcanza la plata.");
                    p.money -= cost;
                    pr.houses += 1;
                    Log(s, $"🏠 {p.name} construye {(pr.houses == 5 ? "un edificio" : "una casa")} en {sq.Name}.");
                    return;
                }
                case "sellHouse":
                {
                    RequirePlaying(s);
                    var p = RequireMe(s, a);
                    int idx = Square(a);
                    var pr = OwnedProp(s, p, idx);
                    var sq = SQUARES[idx];
                    if (sq.Type != "property" || pr.houses == 0) Fail("No hay casas que vender.");
                    int max = GroupSquares(sq.Group).Max(i => s.props[i].houses);
                    if (pr.houses < max) Fail("Vende parejo: primero en las propiedades con más casas.");
                    int refund = GROUPS[sq.Group].House / 2;
                    pr.houses -= 1;
                    p.money += refund;
                    Log(s, $"{p.name} vende una construcción en {sq.Name} por {Fmt(refund)}.");
                    return;
                }
                case "mortgage":
                {
                    RequirePlaying(s);
                    var p = RequireMe(s, a);
                    int idx = Square(a);
                    var pr = OwnedProp(s, p, idx);
                    var sq = SQUARES[idx];
                    if (pr.mortgaged) Fail("Ya está hipotecada.");
                    if (sq.Type == "property" && GroupHasHouses(s, sq.Group)) Fail("Primero vende las casas de la zona.");
                    pr.mortgaged = true;
                    pr.laps = 0;
                    p.money += sq.Price / 2;
                    Log(s, $"{p.name} hipoteca {sq.Name} y recibe {Fmt(sq.Price / 2)}.");
                    return;
                }
                case "unmortgage":
                {
                    RequirePlaying(s);
                    var p = RequireMe(s, a);
                    int idx = Square(a);
                    var pr = OwnedProp(s, p, idx);
                    var sq = SQUARES[idx];
                    if (!pr.mortgaged) Fail("No está hipotecada.");
                    int cost = UnmortgageCost(sq);
                    if (p.money < cost) Fail("No te alcanza la plata.");
                    pr.mortgaged = false;
                    pr.laps = null;
                    p.money -= cost;
                    Log(s, $"{p.name} levanta la hipoteca de {sq.Name} pagando {Fmt(cost)}.");
                    return;
                }
                case "bankrupt": Bankrupt(s, a); return;
                case "bid":
                {
                    RequirePlaying(s);
                    var p = RequireMe(s, a);
                    var au = s.auction;
                    if (au == null) Fail("No hay subasta.");
                    if (NOW > au.endsAt) Fail("La subasta ya cerró.");
                    if (au.seller == p.id) Fail("No puedes ofrecer por tu propia propiedad rematada.");
                    if (au.passed.Contains(p.id)) Fail("Ya pasaste en esta subasta.");
                    int amount = a.amount ?? 0;
                    int minimum = au.bidder != null ? au.bid + 1 : au.min;
                    if (amount < minimum) Fail($"La oferta mínima es {Fmt(minimum)}.");
                    if (p.money < amount) Fail("No te alcanza la plata.");
                    au.bid = amount;
                    au.bidder = p.id;
                    au.endsAt = Math.Max(au.endsAt, NOW + AUCTION_EXTEND_MS);
                    Log(s, $"🔨 {p.name} ofrece {Fmt(amount)} por {SQUARES[au.square].Name}.");
                    MaybeCloseEarly(s);
                    return;
                }
                case "auctionPass":
                {
                    RequirePlaying(s);
                    var p = RequireMe(s, a);
                    var au = s.auction;
                    if (au == null) Fail("No hay subasta.");
                    if (au.seller == p.id) Fail("Esta subasta no es para ti.");
                    if (au.bidder == p.id) Fail("Vas ganando: no puedes pasar.");
                    if (au.passed.Contains(p.id)) return;
                    au.passed.Add(p.id);
                    Log(s, $"{p.name} pasa en la subasta de {SQUARES[au.square].Name}.");
                    MaybeCloseEarly(s);
                    return;
                }
                case "closeAuction":
                {
                    RequirePlaying(s);
                    if (s.auction == null) Fail("No hay subasta.");
                    if (NOW < s.auction.endsAt - 300) Fail("La subasta sigue abierta.");
                    CloseAuctionNow(s);
                    return;
                }
                case "proposeTrade":
                {
                    RequirePlaying(s);
                    var p = RequireMe(s, a);
                    if (s.trade != null) Fail("Ya hay un intercambio pendiente.");
                    var to = s.Get(a.to);
                    if (to == null || to.bankrupt || to.id == p.id) Fail("Elige otro jugador.");
                    var give = CleanOffer(a.give);
                    var get = CleanOffer(a.get);
                    if (OfferEmpty(give) || OfferEmpty(get)) Fail("Un intercambio necesita algo de ambos lados: no se vale pedir a cambio de nada.");
                    ValidateOffer(s, p, give);
                    ValidateOffer(s, to, get);
                    s.trade = new Trade { from = p.id, to = to.id, give = give, get = get };
                    if (s.Current.id == p.id) s.turnProposed = true;
                    Log(s, $"🤝 {p.name} le propone un intercambio a {to.name}.");
                    return;
                }
                case "acceptTrade":
                {
                    RequirePlaying(s);
                    var t = s.trade;
                    if (t == null) Fail("No hay intercambio pendiente.");
                    if (t.to != a.playerId) Fail("Esta oferta no es para ti.");
                    var from = s.Get(t.from);
                    var to = s.Get(t.to);
                    ValidateOffer(s, from, t.give);
                    ValidateOffer(s, to, t.get);
                    from.money += t.get.money - t.give.money;
                    to.money += t.give.money - t.get.money;
                    foreach (var i in t.give.props) s.props[i].owner = to.id;
                    foreach (var i in t.get.props) s.props[i].owner = from.id;
                    foreach (var i in t.give.props.Concat(t.get.props)) if (s.props[i].mortgaged) s.props[i].laps = 0;
                    s.trade = null;
                    Log(s, $"✅ {to.name} acepta el intercambio con {from.name}.");
                    return;
                }
                case "counterTrade":
                {
                    // quien recibe la oferta responde con otra: ahora él entrega (give) y pide (get),
                    // y le toca decidir al que propuso primero
                    RequirePlaying(s);
                    var t = s.trade;
                    if (t == null) Fail("No hay intercambio pendiente.");
                    if (t.to != a.playerId) Fail("Esta oferta no es para ti.");
                    if (t.round >= MAX_COUNTERS) Fail("Ya fueron demasiadas contraofertas: acepta o rechaza.");
                    var p = s.Get(a.playerId);
                    var other = s.Get(t.from);
                    if (other == null || other.bankrupt) Fail("Ese jugador ya no está.");
                    var give = CleanOffer(a.give);
                    var get = CleanOffer(a.get);
                    if (OfferEmpty(give) || OfferEmpty(get)) Fail("Un intercambio necesita algo de ambos lados: no se vale pedir a cambio de nada.");
                    ValidateOffer(s, p, give);
                    ValidateOffer(s, other, get);
                    s.trade = new Trade { from = p.id, to = other.id, give = give, get = get, round = t.round + 1 };
                    Log(s, $"🔁 {p.name} le hace una contraoferta a {other.name}.");
                    return;
                }
                case "rejectTrade":
                {
                    var t = s.trade;
                    if (t == null) Fail("No hay intercambio pendiente.");
                    if (t.to != a.playerId && t.from != a.playerId) Fail("Esta oferta no es tuya.");
                    var who = s.Get(a.playerId);
                    s.trade = null;
                    Log(s, t.from == a.playerId ? $"{who.name} retira su oferta." : $"❌ {who.name} rechaza el intercambio.");
                    return;
                }
                case "chat":
                {
                    var p = s.Get(a.playerId);
                    if (p == null) Fail("No estás en esta sala.");
                    var text = (a.text ?? "").Trim();
                    if (text.Length > 200) text = text.Substring(0, 200);
                    if (text.Length == 0) return;
                    Log(s, text, "chat", p.name, p.color);
                    return;
                }
                default:
                    Fail("Acción desconocida.");
                    return;
            }
        }

        static void Roll(GameState s, GameAction a)
        {
            var p = RequireTurn(s, a);
            RequireNoAuction(s);
            if (s.phase != "roll") Fail(s.phase == "buy" ? "Primero decide si compras." : "Ya lanzaste los dados.");
            if (p.money < 0) Fail("Tienes deudas: hipoteca o vende casas antes de seguir.");
            if (MustTradeNow(s, p)) Fail("Ronda de negocios: propón un intercambio antes de tirar.");
            int d1 = Die(), d2 = Die();
            int sum = d1 + d2;
            bool dbl = d1 == d2;
            s.dice = new[] { d1, d2 };
            s.rollId += 1;
            s.lastCard = null;
            s.lastRent = null;
            s.path = new PathInfo { id = s.rollId, player = p.id, start = p.pos, at = NOW };
            Log(s, $"🎲 {p.name} lanza {d1} y {d2}{(dbl ? " (¡dobles!)" : "")}.");

            if (p.inJail)
            {
                if (dbl)
                {
                    p.inJail = false;
                    p.jailTurns = 0;
                    Log(s, $"{p.name} sale del calabozo con dobles.");
                    MoveBy(s, p, sum, sum);
                }
                else
                {
                    p.jailTurns += 1;
                    if (p.jailTurns >= 3)
                    {
                        Pay(s, p, null, JAIL_FINE);
                        p.inJail = false;
                        p.jailTurns = 0;
                        Log(s, $"{p.name} cumple su condena, paga {Fmt(JAIL_FINE)} y sale.");
                        MoveBy(s, p, sum, sum);
                    }
                    else Log(s, $"{p.name} sigue en el calabozo (intento {p.jailTurns} de 3).");
                }
                AfterMove(s, p, false);
                return;
            }

            if (dbl)
            {
                s.doubles += 1;
                if (s.doubles >= 3)
                {
                    Log(s, "¡Tres dobles seguidos! Sospechoso...");
                    SendToJail(s, p);
                    AfterMove(s, p, false);
                    return;
                }
            }
            MoveBy(s, p, sum, sum);
            AfterMove(s, p, dbl);
        }

        static void Bankrupt(GameState s, GameAction a)
        {
            RequirePlaying(s);
            var actor = RequireMe(s, a);
            var target = a.target != null ? s.Get(a.target) : actor;
            if (target == null || target.bankrupt) Fail("Ese jugador ya no está en juego.");
            if (target.id != actor.id && s.hostId != actor.id) Fail("Solo el anfitrión puede sacar a otro jugador.");
            var owned = PropsOf(s, target.id);
            foreach (var i in owned) s.props.Remove(i);
            foreach (var deck in target.jailCards) s.decks.Get(deck).Add(Array.FindIndex(CARDS[deck], c => c.Kind == "jailFree"));
            target.jailCards = new List<string>();
            target.bankrupt = true;
            target.money = 0;
            target.inJail = false;
            if (s.trade != null && (s.trade.from == target.id || s.trade.to == target.id)) s.trade = null;
            if (s.auction != null && s.auction.bidder == target.id)
            {
                s.auction.bid = 0;
                s.auction.bidder = null;
            }
            if (s.auction != null && s.auction.seller == target.id) s.auction.seller = null;
            Log(s, $"💸 {target.name} queda en quiebra.");
            var left = Active(s);
            if (left.Count == 1)
            {
                s.status = "ended";
                s.winner = left[0].id;
                s.pending = null;
                s.auction = null;
                Log(s, $"🏆 ¡{left[0].name} gana la partida y se queda con el fundo!");
                return;
            }
            QueueAuctions(s, owned.Select(i => new AuctionItem { square = i, seller = null }).ToList());
            if (s.auction != null) MaybeCloseEarly(s);
            if (s.Current.id == target.id) NextTurn(s);
        }

        // Acciones que no cuentan como "hacer algo" para el temporizador de fin de turno.
        static readonly HashSet<string> PASSIVE = new HashSet<string> { "chat", "autoEnd", "closeAuction", "join", "auctionPass" };

        public static ReduceResult Reduce(GameState prev, GameAction action)
        {
            NOW = action.now != 0 ? action.now : DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            try
            {
                if (action.type == "create")
                {
                    if (prev != null) return new ReduceResult { Error = "Esa sala ya existe, intenta de nuevo." };
                    return new ReduceResult { State = CreateState(action.code, action.playerId, action.name) };
                }
                if (prev == null) return new ReduceResult { Error = "La sala no existe." };
                var s = prev.Clone();
                var cur = s.status == "playing" ? s.Current : null;
                Apply(s, action);
                if (cur != null && cur.id == action.playerId && !PASSIVE.Contains(action.type) && s.phase == "end") s.phaseAt = NOW;
                s.rev += 1;
                if (s.log.Count > LOG_LIMIT) s.log = s.log.Skip(s.log.Count - LOG_LIMIT).ToList();
                return new ReduceResult { State = s };
            }
            catch (GameError e)
            {
                return new ReduceResult { Error = e.Message };
            }
            catch (Exception e)
            {
                return new ReduceResult { Error = "Error inesperado: " + e.Message };
            }
        }
    }
}
