// Estado de una partida. Tiene exactamente la misma forma JSON que el estado de la versión web,
// así una sala de Firebase se puede abrir desde el navegador o desde el juego de escritorio.
using System.Collections.Generic;
using Newtonsoft.Json;

namespace FundoChile.Core
{
    public class Player
    {
        public string id, name, token, color;
        public int money, pos;
        public bool inJail;
        public int jailTurns;
        public List<string> jailCards = new List<string>();
        public bool bankrupt;
        public string lastCreditor;
    }

    public class Prop
    {
        public string owner;
        public int houses;
        public bool mortgaged;
        public int? laps;
    }

    public class Pending
    {
        public string type;
        public int square;
        public bool again;
    }

    public class Decks
    {
        public List<int> fortuna = new List<int>();
        public List<int> cosas = new List<int>();
        public List<int> Get(string name) => name == "fortuna" ? fortuna : cosas;
    }

    public class Offer
    {
        public int money;
        public List<int> props = new List<int>();
    }

    public class Trade
    {
        public string from, to;
        public Offer give = new Offer();
        public Offer get = new Offer();
    }

    public class AuctionItem
    {
        public int square;
        public string seller;
    }

    public class Auction
    {
        public int square;
        public string seller;
        public List<AuctionItem> queue = new List<AuctionItem>();
        public int bid;
        public string bidder;
        public List<string> passed = new List<string>();
        public int min;
        public long endsAt;
    }

    public class LastCard
    {
        public string deck, text, player, playerId;
        public int from, rollId;
    }

    public class LastRent
    {
        public int rollId;
        public string payerId, ownerId;
        public int square, amount;
    }

    public class PathStop
    {
        public int pos;
        public bool card, jump;
    }

    public class PathInfo
    {
        public int id;
        public string player;
        public int start;
        public List<PathStop> stops = new List<PathStop>();
        public long at;
    }

    public class LogEntry
    {
        public long t;
        public string m, k, by, color;
    }

    public class GameState
    {
        public string code, status, hostId;
        public List<Player> players = new List<Player>();
        public Dictionary<int, Prop> props = new Dictionary<int, Prop>();
        public int turn;
        public string phase;
        public long phaseAt;
        public int[] dice;
        public int rollId, doubles;
        public Pending pending;
        public Decks decks = new Decks();
        public Trade trade;
        public Auction auction;
        public bool turnProposed;
        public LastCard lastCard;
        public int? lastLanded;
        public LastRent lastRent;
        public PathInfo path;
        public string winner;
        public List<LogEntry> log = new List<LogEntry>();
        public int rev;

        public static readonly JsonSerializerSettings Json = new JsonSerializerSettings
        {
            NullValueHandling = NullValueHandling.Ignore,
            MissingMemberHandling = MissingMemberHandling.Ignore,
        };

        public string ToJson() => JsonConvert.SerializeObject(this, Json);
        public static GameState FromJson(string json) => string.IsNullOrEmpty(json) ? null : JsonConvert.DeserializeObject<GameState>(json, Json);
        public GameState Clone() => FromJson(ToJson());

        public Player Get(string id) => players.Find(p => p.id == id);
        [JsonIgnore] public Player Current => players.Count > 0 && turn < players.Count ? players[turn] : null;
        public Prop PropAt(int i) => props.TryGetValue(i, out var p) ? p : null;
    }

    // Acción que se manda al motor. Mismos nombres de campos que en la web.
    public class GameAction
    {
        public string type, playerId, name, code, token, target, to, text;
        public long now;
        public int? square, amount;
        public Offer give, get;

        public GameAction() { }
        public GameAction(string type) { this.type = type; }
    }
}
