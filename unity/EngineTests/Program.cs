// Pruebas del motor C#:
//   dotnet run -- random   -> 30 partidas aleatorias completas
//   dotnet run -- serve    -> lee {state, action} por línea y responde, para la prueba cruzada con el motor JS
using System;
using System.Collections.Generic;
using System.Linq;
using FundoChile.Core;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

static class Program
{
    static int failures = 0;

    static void Check(bool ok, string msg)
    {
        if (!ok)
        {
            failures++;
            Console.WriteLine("FALLA: " + msg);
        }
    }

    static GameState Apply(GameState s, GameAction a)
    {
        var r = Engine.Reduce(s, a);
        if (r.Error != null) throw new Exception($"{a.type}: {r.Error}");
        return r.State;
    }

    static GameState NewGame(int n)
    {
        var s = Apply(null, new GameAction("create") { code = "ABCD", playerId = "p0", name = "Ana" });
        for (int i = 1; i < n; i++) s = Apply(s, new GameAction("join") { playerId = "p" + i, name = "J" + i });
        return Apply(s, new GameAction("start") { playerId = "p0" });
    }

    static int Main(string[] args)
    {
        string mode = args.Length > 0 ? args[0] : "random";
        var stdout = new System.IO.StreamWriter(Console.OpenStandardOutput()) { AutoFlush = true };
        Console.SetOut(stdout);
        if (mode == "serve") return Serve();
        UnitTests();
        Console.WriteLine("unitarias listas");
        {
            var g = NewGame(4);
            var sw = System.Diagnostics.Stopwatch.StartNew();
            for (int k = 0; k < 200; k++) g.Clone();
            Console.WriteLine($"clone: {sw.Elapsed.TotalMilliseconds / 200:F2} ms");
            sw.Restart();
            for (int k = 0; k < 200; k++) g.ToJson();
            Console.WriteLine($"tojson: {sw.Elapsed.TotalMilliseconds / 200:F2} ms");
            sw.Restart();
            for (int k = 0; k < 200; k++) Engine.Reduce(g, new GameAction("chat") { playerId = g.players[0].id, text = "hola" });
            Console.WriteLine($"reduce chat: {sw.Elapsed.TotalMilliseconds / 200:F2} ms");
            sw.Restart();
            for (int k = 0; k < 200; k++) Engine.Reduce(g, new GameAction("roll") { playerId = g.Current.id });
            Console.WriteLine($"reduce roll: {sw.Elapsed.TotalMilliseconds / 200:F2} ms");
            for (int k = 0; k < 300; k++) g = Step(g);
            sw.Restart();
            for (int k = 0; k < 50; k++) g.Clone();
            Console.WriteLine($"clone mid: {sw.Elapsed.TotalMilliseconds / 50:F2} ms, json {g.ToJson().Length} chars, log {g.log.Count}");
            sw.Restart();
            for (int k = 0; k < 50; k++) Step(g);
            Console.WriteLine($"step mid: {sw.Elapsed.TotalMilliseconds / 50:F2} ms");
        }
        RandomGames();
        Console.WriteLine(failures == 0 ? "OK: todas las pruebas pasaron" : $"{failures} fallas");
        return failures == 0 ? 0 : 1;
    }

    static void UnitTests()
    {
        // reglas puntuales (las mismas de tests/engine.test.js)
        var s = NewGame(3);
        Check(s.status == "playing" && s.players.Count == 3, "crear y empezar");
        Check(Engine.Reduce(s, new GameAction("roll") { playerId = s.players[1].id }).Error == "No es tu turno.", "turno ajeno");

        s = NewGame(2);
        string a = s.players[0].id, b = s.players[1].id;
        s.props[39] = new Prop { owner = b };
        var r = Engine.Reduce(s, new GameAction("proposeTrade") { playerId = a, to = b, give = new Offer(), get = new Offer { props = new List<int> { 39 } } });
        Check(r.Error != null && r.Error.Contains("ambos lados"), "intercambio vacío");

        s = NewGame(3);
        a = s.players[0].id; b = s.players[1].id; string c = s.players[2].id;
        s.props[1] = new Prop { owner = a };
        s = Apply(s, new GameAction("bankrupt") { playerId = a, now = 1000 });
        Check(s.auction != null && s.auction.square == 1 && s.auction.min == 30, "subasta por quiebra al 50%");
        s = Apply(s, new GameAction("bid") { playerId = b, amount = 30, now = 1100 });
        s = Apply(s, new GameAction("auctionPass") { playerId = c, now = 1200 });
        Check(s.props[1].owner == b && s.auction == null, "pasar cierra la subasta");

        s = NewGame(3);
        a = s.players[0].id; b = s.players[1].id; c = s.players[2].id;
        s.props[1] = new Prop { owner = a };
        s = Apply(s, new GameAction("mortgage") { playerId = a, square = 1, now = 1 });
        s.props[1].laps = 2;
        s.players[0].pos = 39;
        int before = s.players[0].money;
        s = Apply(s, new GameAction("roll") { playerId = a, now = 2000 });
        Check(s.auction != null && s.auction.seller == a, "remate de hipoteca a la tercera vuelta");
        s = Apply(s, new GameAction("bid") { playerId = b, amount = 100, now = 2100 });
        s = Apply(s, new GameAction("auctionPass") { playerId = c, now = 2200 });
        Check(s.Get(a).money >= before + 50, "el dueño recibe 50%");

        var json = NewGame(2).ToJson();
        Check(!json.Contains("\"Current\""), "no se guardan propiedades calculadas");
        Check(GameState.FromJson(json).ToJson() == json, "ida y vuelta JSON");
    }

    static readonly Random R = new Random();

    static void RandomGames()
    {
        for (int g = 0; g < 30; g++)
        {
            var sw = System.Diagnostics.Stopwatch.StartNew();
            var s = NewGame(2 + g % 5);
            int steps = 0;
            for (int step = 0; step < 5000 && s.status == "playing"; step++)
            {
                try
                {
                    if (Environment.GetEnvironmentVariable("FC_TRACE") == "1") Console.WriteLine($"  paso {steps} turno {s.turn} fase {s.phase} subasta {(s.auction != null)} plata {s.Current.money} pos {s.Current.pos}");
                    var t0 = System.Diagnostics.Stopwatch.GetTimestamp();
                    var before = s;
                    s = Step(s);
                    steps++;
                    var ms = (System.Diagnostics.Stopwatch.GetTimestamp() - t0) * 1000.0 / System.Diagnostics.Stopwatch.Frequency;
                    if (ms > 30) Console.WriteLine($"  lento {ms:F0} ms paso {steps} fase {before.phase} subasta {(before.auction != null)} trade {(before.trade != null)} plata {before.Current.money} -> {s.log[s.log.Count - 1].m}");
                }
                catch (Exception e)
                {
                    Check(false, $"partida {g} paso {step}: {e.Message}");
                    break;
                }
            }
            Console.WriteLine($"partida {g}: {steps} pasos, {s.status}, {sw.ElapsedMilliseconds} ms");
        }
    }

    static GameState Step(GameState s)
    {
        var p = s.Current;
        ReduceResult Act(string type, int? square = null) => Engine.Reduce(s, new GameAction(type) { playerId = p.id, square = square });
        if (s.auction != null)
        {
            var bidder = s.players.FirstOrDefault(x => !x.bankrupt && x.id != s.auction.seller && x.money > s.auction.min + 100);
            if (bidder != null && s.auction.bidder == null)
                s = Apply(s, new GameAction("bid") { playerId = bidder.id, amount = s.auction.min, now = s.auction.endsAt - 1000 });
            if (s.auction != null) s = Apply(s, new GameAction("closeAuction") { playerId = p.id, now = s.auction.endsAt });
            return s;
        }
        if (s.trade != null) s = Apply(s, new GameAction("rejectTrade") { playerId = s.trade.to });
        if (Engine.MustTradeNow(s, p))
        {
            var other = s.players.First(x => x.id != p.id && !x.bankrupt);
            var theirs = s.props.Where(kv => kv.Value.owner == other.id).Select(kv => kv.Key).FirstOrDefault();
            var mine = Engine.PropsOf(s, p.id);
            var give = p.money > 0 ? new Offer { money = 1 } : new Offer { props = new List<int> { mine[0] } };
            var t = Engine.Reduce(s, new GameAction("proposeTrade") { playerId = p.id, to = other.id, give = give, get = new Offer { props = new List<int> { theirs } } });
            if (t.Error == null) return Apply(t.State, new GameAction("rejectTrade") { playerId = other.id });
            s.turnProposed = true;
        }
        ReduceResult r;
        if (p.money < 0)
        {
            r = new ReduceResult { Error = "x" };
            foreach (var i in Engine.PropsOf(s, p.id))
            {
                r = Act(s.props[i].houses > 0 ? "sellHouse" : "mortgage", i);
                if (r.Error == null) break;
            }
            if (r.Error != null) r = Act("bankrupt");
        }
        else if (s.phase == "roll") r = Act("roll");
        else if (s.phase == "buy") r = Act(R.NextDouble() < 0.8 ? "buy" : "pass");
        else
        {
            var mine = Engine.PropsOf(s, p.id);
            if (mine.Count > 0)
            {
                int target = mine[R.Next(mine.Count)];
                if (BoardData.SQUARES[target].Type == "property" && p.money > 600)
                {
                    var b = Act("build", target);
                    if (b.Error == null) s = b.State;
                }
            }
            r = Engine.Reduce(s, new GameAction("endTurn") { playerId = p.id });
        }
        if (r.Error != null && r.Error.Contains("No te alcanza")) r = Act("pass");
        if (r.Error != null) throw new Exception(r.Error);
        return r.State;
    }

    // Protocolo de una línea por mensaje: {"state": <estado o null>, "action": {...}} -> {"state": ...} | {"error": "..."}
    static int Serve()
    {
        string line;
        while ((line = Console.ReadLine()) != null)
        {
            if (line.Trim().Length == 0) continue;
            var o = JObject.Parse(line);
            var st = o["state"] == null || o["state"].Type == JTokenType.Null ? null : GameState.FromJson(o["state"].ToString(Formatting.None));
            var action = JsonConvert.DeserializeObject<GameAction>(o["action"].ToString(Formatting.None), GameState.Json);
            var r = Engine.Reduce(st, action);
            if (r.Error != null) Console.WriteLine(JsonConvert.SerializeObject(new { error = r.Error }));
            else Console.WriteLine("{\"state\":" + r.State.ToJson() + "}");
            Console.Out.Flush();
        }
        return 0;
    }
}
