using System;
using FundoChile.Core;
using UnityEngine;

namespace FundoChile.Net
{
    // Dónde viven las salas. Online: Firebase Realtime Database (las mismas salas que la web).
    // Práctica: en memoria, contra la máquina.
    public interface IBackend
    {
        string Mode { get; }
        long Now();
        void Subscribe(string code, Action<GameState> onState);
        void Unsubscribe();
        void Dispatch(string code, GameAction action, Action<string> done); // done(error o null)
    }

    [Serializable]
    public class FundoConfig
    {
        public string databaseURL;

        // Assets/FundoChile/Resources/FundoConfig.json (no se sube a git; ver FundoConfig.example.json).
        public static FundoConfig Load()
        {
            var ta = Resources.Load<TextAsset>("FundoConfig");
            if (ta == null) return null;
            try
            {
                var c = JsonUtility.FromJson<FundoConfig>(ta.text);
                if (c == null || string.IsNullOrWhiteSpace(c.databaseURL)) return null;
                c.databaseURL = c.databaseURL.Trim().TrimEnd('/');
                return c;
            }
            catch
            {
                return null;
            }
        }
    }

    public static class Ids
    {
        // Un id nuevo cada vez que se abre el juego (como cada pestaña en la web).
        // Para volver a una partida empezada se entra con el mismo nombre.
        public static string NewPlayerId()
        {
            const string chars = "abcdefghijklmnopqrstuvwxyz0123456789";
            var r = new System.Random(Guid.NewGuid().GetHashCode());
            var c = new char[16];
            for (int i = 0; i < c.Length; i++) c[i] = chars[r.Next(chars.Length)];
            return new string(c);
        }

        public static string NewRoomCode()
        {
            const string letters = "ABCDEFGHJKLMNPQRSTUVWXYZ"; // sin I ni O
            var r = new System.Random(Guid.NewGuid().GetHashCode());
            var c = new char[4];
            for (int i = 0; i < 4; i++) c[i] = letters[r.Next(letters.Length)];
            return new string(c);
        }
    }
}
