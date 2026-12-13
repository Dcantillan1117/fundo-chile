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
}
