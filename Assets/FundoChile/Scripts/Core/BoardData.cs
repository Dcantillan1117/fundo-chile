// Datos del tablero de Fundo Chile. Todos los montos están en "lucas" (miles de pesos).
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace FundoChile.Core
{
    public class TokenInfo
    {
        public string Id;   // identificador de la ficha (se guarda en la sala)
        public string Name;
        public TokenInfo(string id, string name) { Id = id; Name = name; }
    }

    public class GroupInfo
    {
        public string Key, Name, Color;
        public int House;
        public GroupInfo(string key, string name, string color, int house) { Key = key; Name = name; Color = color; House = house; }
    }

    public class SquareInfo
    {
        public string Type, Name, Group, Deck, Sub, Icon;
        public int Price, Amount;
        public bool Buyable => Type == "property" || Type == "port" || Type == "utility";
    }

    public class CardInfo
    {
        public string Text, Kind;
        public int Amount, To, Steps, House, Hotel;
    }

    public static class BoardData
    {
        public const int START_MONEY = 1500;
        public const int SALARY = 200;
        public const int JAIL_POS = 10;
        public const int JAIL_FINE = 50;
        public const int MAX_PLAYERS = 6;
        public const int MIN_PLAYERS = 2;
        public const long AUTO_END_MS = 5000;
        public const long AUCTION_MS = 12000;
        public const long AUCTION_EXTEND_MS = 6000;
        // Tiempos de la animación de la jugada (el motor los usa para no cortar el turno antes de que termine).
        public const long STEP_MS = 280;
        public const int MAX_COUNTERS = 6; // contraofertas seguidas en un mismo intercambio
        public const long CARD_HOLD_MS = 3100; // la tarjeta se levanta (1,1 s) y se lee (2 s) antes de que la ficha siga
        public const long JUMP_MS = 600;
        public const int MORTGAGE_LAPS = 3;

        public static readonly TokenInfo[] TOKEN_LIST =
        {
            new TokenInfo("🗿", "Moai"),
            new TokenInfo("🐧", "Pingüino"),
            new TokenInfo("🦙", "Llama"),
            new TokenInfo("🥟", "Empanada"),
            new TokenInfo("🌶️", "Ají"),
            new TokenInfo("🚌", "Micro"),
            new TokenInfo("🐴", "Caballo"),
            new TokenInfo("🌋", "Volcán"),
            new TokenInfo("⛵", "Velero"),
            new TokenInfo("🎸", "Guitarra"),
            new TokenInfo("🍇", "Uva"),
            new TokenInfo("🦅", "Cóndor"),
        };
        public static readonly string[] TOKENS = TOKEN_LIST.Select(t => t.Id).ToArray();
        public static readonly string[] COLORS = { "#d52b1e", "#1e5fd5", "#1f9d55", "#e8a317", "#8e44ad", "#16a2b8" };

        public static string TokenName(string id)
        {
            var t = TOKEN_LIST.FirstOrDefault(x => x.Id == id);
            return t != null ? t.Name : "Ficha";
        }

        public static int TokenIndex(string id)
        {
            for (int i = 0; i < TOKEN_LIST.Length; i++) if (TOKEN_LIST[i].Id == id) return i;
            return 0;
        }

        public static readonly Dictionary<string, GroupInfo> GROUPS = new Dictionary<string, GroupInfo>
        {
            { "ng", new GroupInfo("ng", "Norte Grande", "#9c6b3c", 50) },
            { "nc", new GroupInfo("nc", "Norte Chico", "#e3a32b", 50) },
            { "vc", new GroupInfo("vc", "Valle Central", "#7cb342", 100) },
            { "sur", new GroupInfo("sur", "Sur", "#2e7d5b", 100) },
            { "pat", new GroupInfo("pat", "Patagonia", "#4f9fd6", 150) },
            { "cn", new GroupInfo("cn", "Costa Norte", "#c2185b", 150) },
            { "cc", new GroupInfo("cc", "Costa Central", "#e65100", 200) },
            { "stgo", new GroupInfo("stgo", "Santiago Oriente", "#283593", 200) },
        };

        static SquareInfo P(string name, string group, int price) => new SquareInfo { Type = "property", Name = name, Group = group, Price = price };
        static SquareInfo Card(string deck) => new SquareInfo { Type = "card", Deck = deck, Name = deck == "fortuna" ? "Fortuna" : "Cosas de Chile" };
        static SquareInfo Port(string name) => new SquareInfo { Type = "port", Name = name, Price = 200 };

        public static readonly SquareInfo[] SQUARES =
        {
            new SquareInfo { Type = "start", Name = "Salida", Sub = "Cobra tu sueldo" },
            P("Pozo Almonte", "ng", 60),
            Card("cosas"),
            P("Tocopilla", "ng", 60),
            new SquareInfo { Type = "tax", Name = "Contribuciones", Amount = 200 },
            Port("Puerto de Arica"),
            P("Copiapó", "nc", 100),
            Card("fortuna"),
            P("Vallenar", "nc", 100),
            P("Ovalle", "nc", 120),
            new SquareInfo { Type = "jail", Name = "Calabozo", Sub = "Solo de visita" },
            P("Chillán", "vc", 140),
            new SquareInfo { Type = "utility", Name = "Compañía de Luz", Price = 150, Icon = "luz" },
            P("Los Ángeles", "vc", 140),
            P("Talca", "vc", 160),
            Port("Puerto de Mejillones"),
            P("Temuco", "sur", 180),
            Card("cosas"),
            P("Valdivia", "sur", 180),
            P("Puerto Montt", "sur", 200),
            new SquareInfo { Type = "free", Name = "Feriado Largo", Sub = "Descansa tranquilo" },
            P("Coyhaique", "pat", 220),
            Card("fortuna"),
            P("Puerto Natales", "pat", 220),
            P("Punta Arenas", "pat", 240),
            Port("Puerto San Antonio"),
            P("La Serena", "cn", 260),
            P("Iquique", "cn", 260),
            new SquareInfo { Type = "utility", Name = "Agua Potable", Price = 150, Icon = "agua" },
            P("Antofagasta", "cn", 280),
            new SquareInfo { Type = "gotojail", Name = "Control de Carabineros", Sub = "Vas al calabozo" },
            P("Viña del Mar", "cc", 300),
            P("Concepción", "cc", 300),
            Card("cosas"),
            P("Valparaíso", "cc", 320),
            Port("Puerto de Talcahuano"),
            Card("fortuna"),
            P("Providencia", "stgo", 350),
            new SquareInfo { Type = "tax", Name = "TAG Autopista", Amount = 100 },
            P("Las Condes", "stgo", 400),
        };

        // Arriendo: sin casas, 1 a 4 casas, edificio (5).
        static readonly int[] RENT_MULT = { 1, 4, 11, 28, 38, 48 };
        public static int[] PropertyRents(SquareInfo sq)
        {
            int b = Math.Max(4, (int)Math.Round(sq.Price / 12.0, MidpointRounding.AwayFromZero));
            return RENT_MULT.Select(m => b * m).ToArray();
        }
        public static readonly int[] PORT_RENT = { 0, 25, 50, 100, 200 };
        public static readonly int[] UTILITY_MULT = { 0, 4, 10 };

        public static List<int> GroupSquares(string group)
        {
            var o = new List<int>();
            for (int i = 0; i < SQUARES.Length; i++) if (SQUARES[i].Type == "property" && SQUARES[i].Group == group) o.Add(i);
            return o;
        }

        public static List<int> SquaresOfType(string type)
        {
            var o = new List<int>();
            for (int i = 0; i < SQUARES.Length; i++) if (SQUARES[i].Type == type) o.Add(i);
            return o;
        }

        static CardInfo Money(string t, int a) => new CardInfo { Text = t, Kind = "money", Amount = a };
        static CardInfo MoveTo(string t, int to) => new CardInfo { Text = t, Kind = "moveTo", To = to };

        public static readonly Dictionary<string, CardInfo[]> CARDS = new Dictionary<string, CardInfo[]>
        {
            {
                "fortuna", new[]
                {
                    MoveTo("Avanza a la Salida y cobra tu sueldo.", 0),
                    Money("¡Te ganaste el Kino! Cobra $150.000.", 150),
                    Money("Multa por exceso de velocidad. Paga $15.000.", -15),
                    MoveTo("Te vas de vacaciones a Punta Arenas.", 24),
                    MoveTo("Te invitaron a un asado en Las Condes. Avanza hasta allá.", 39),
                    new CardInfo { Text = "Te equivocaste de micro. Retrocede 3 casillas.", Kind = "moveBy", Steps = -3 },
                    new CardInfo { Text = "Te pillaron evadiendo el pasaje. Vas al calabozo.", Kind = "jail" },
                    new CardInfo { Text = "Un amigo abogado te saca del calabozo. Guarda esta tarjeta.", Kind = "jailFree" },
                    Money("Bono de invierno: cobra $50.000.", 50),
                    new CardInfo { Text = "Temporal en tus propiedades: paga $25.000 por casa y $100.000 por edificio.", Kind = "repairs", House = 25, Hotel = 100 },
                    new CardInfo { Text = "Te eligieron presidente de la junta de vecinos. Paga $50.000 a cada jugador.", Kind = "payEach", Amount = 50 },
                    MoveTo("Tomas el bus a Chillán a comprar longanizas.", 11),
                    MoveTo("Te contrataron en el Puerto San Antonio. Avanza hasta allá.", 25),
                    Money("Ganaste un premio en la Teletón por tu donación récord. Cobra $100.000.", 100),
                }
            },
            {
                "cosas", new[]
                {
                    Money("Aguinaldo de Fiestas Patrias: cobra $100.000.", 100),
                    Money("Operación Renta: te devuelven $20.000.", 20),
                    new CardInfo { Text = "¡Es tu cumpleaños! Cada jugador te da $10.000.", Kind = "collectEach", Amount = 10 },
                    Money("Consulta médica de urgencia. Paga $50.000.", -50),
                    Money("Heredaste de la tía de Rancagua: cobra $100.000.", 100),
                    Money("Ganaste el concurso de cueca del colegio: cobra $10.000.", 10),
                    Money("Vendiste empanadas para el 18: cobra $50.000.", 50),
                    Money("Se te pasó el permiso de circulación. Paga $50.000.", -50),
                    new CardInfo { Text = "Tu compadre te saca del calabozo. Guarda esta tarjeta.", Kind = "jailFree" },
                    new CardInfo { Text = "Carrete con ruidos molestos: vas al calabozo.", Kind = "jail" },
                    MoveTo("Avanza a la Salida y cobra tu sueldo.", 0),
                    new CardInfo { Text = "Arreglos tras el temblor: paga $40.000 por casa y $115.000 por edificio.", Kind = "repairs", House = 40, Hotel = 115 },
                    Money("Pagaste el TAG atrasado. Paga $100.000.", -100),
                    Money("Ganaste un sorteo en la feria: cobra $25.000.", 25),
                }
            },
        };

        public static string Fmt(long n)
        {
            string sign = n < 0 ? "-" : "";
            string digits = (Math.Abs(n) * 1000).ToString();
            digits = Regex.Replace(digits, @"\B(?=(\d{3})+(?!\d))", ".");
            return sign + "$" + digits;
        }

        public static int UnmortgageCost(SquareInfo sq) => (int)Math.Ceiling(sq.Price / 2.0 * 1.1);

        // Unity no dibuja emoji: se quitan del texto que se muestra en pantalla.
        public static string Plain(string s)
        {
            if (string.IsNullOrEmpty(s)) return s ?? "";
            var sb = new System.Text.StringBuilder(s.Length);
            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i];
                if (char.IsSurrogate(c)) continue;
                if (c == '️' || c == '‍') continue;
                if (c >= '←' && c <= '⯿') continue; // flechas, símbolos, dingbats
                sb.Append(c);
            }
            return sb.ToString().Trim();
        }
    }
}
