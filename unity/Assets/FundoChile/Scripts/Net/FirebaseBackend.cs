// Salas online sobre Firebase Realtime Database usando su API REST (no necesita el SDK de Firebase).
// - Cada sala vive en rooms/CODIGO como { json, updatedAt }: igual que en la versión web.
// - Las acciones se aplican con escrituras condicionales (ETag / if-match): si otro jugador escribió
//   primero, se vuelve a leer y se reintenta. Es el equivalente REST de runTransaction.
// - Los cambios llegan en vivo por un stream (Server-Sent Events).
using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using FundoChile.Core;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEngine.Networking;

namespace FundoChile.Net
{
    public class FirebaseBackend : IBackend
    {
        readonly string baseUrl;
        readonly MonoBehaviour host;
        long offset; // reloj del servidor - reloj local (ms)
        bool offsetFromWrite;
        Coroutine streamCo;
        UnityWebRequest streamReq;
        string streamCode;
        Action<GameState> listener;
        int lastRev = -1;
        int subscription;

        public string Mode => "firebase";

        public FirebaseBackend(string databaseUrl, MonoBehaviour host)
        {
            baseUrl = databaseUrl;
            this.host = host;
        }

        public long Now() => DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() + offset;

        string RoomUrl(string code) => $"{baseUrl}/rooms/{code}.json";

        // ---------- lectura en vivo ----------
        public void Subscribe(string code, Action<GameState> onState)
        {
            Unsubscribe();
            listener = onState;
            streamCode = code;
            lastRev = -1;
            subscription++;
            streamCo = host.StartCoroutine(StreamLoop(code, subscription));
        }

        public void Unsubscribe()
        {
            subscription++;
            if (streamCo != null) host.StopCoroutine(streamCo);
            streamCo = null;
            if (streamReq != null)
            {
                streamReq.Abort();
                streamReq.Dispose();
                streamReq = null;
            }
            listener = null;
            streamCode = null;
        }

        void Emit(string code, GameState s, bool force = false)
        {
            if (code != streamCode || listener == null) return;
            if (s != null && !force && s.rev < lastRev) return; // llegó tarde un estado viejo
            lastRev = s != null ? s.rev : -1;
            listener(s);
        }

        IEnumerator StreamLoop(string code, int sub)
        {
            while (sub == subscription)
            {
                // Primero una lectura normal (para tener el estado aunque el stream tarde) y la hora del servidor.
                using (var get = UnityWebRequest.Get(RoomUrl(code)))
                {
                    long t0 = LocalMs();
                    yield return get.SendWebRequest();
                    if (sub != subscription) yield break;
                    if (get.result == UnityWebRequest.Result.Success)
                    {
                        CoarseOffsetFromDate(get, t0);
                        Emit(code, ParseRoom(get.downloadHandler.text), true);
                    }
                }

                var handler = new SseHandler();
                var room = new JObject();
                bool hasRoom = false;
                handler.OnEvent = (ev, data) =>
                {
                    if (sub != subscription) return;
                    if (ev != "put" && ev != "patch") return;
                    try
                    {
                        var msg = JObject.Parse(data);
                        string path = (string)msg["path"] ?? "/";
                        var d = msg["data"];
                        if (path == "/")
                        {
                            if (ev == "put")
                            {
                                room = d is JObject jo ? jo : new JObject();
                                hasRoom = d is JObject;
                            }
                            else if (d is JObject patch)
                            {
                                foreach (var kv in patch) room[kv.Key] = kv.Value;
                                hasRoom = true;
                            }
                        }
                        else
                        {
                            room[path.Trim('/')] = d;
                            hasRoom = true;
                        }
                        var json = hasRoom ? (string)room["json"] : null;
                        Emit(code, json != null ? GameState.FromJson(json) : null);
                    }
                    catch (Exception e)
                    {
                        Debug.LogWarning("Stream: " + e.Message);
                    }
                };
                streamReq = new UnityWebRequest(RoomUrl(code), "GET") { downloadHandler = handler, timeout = 0 };
                streamReq.SetRequestHeader("Accept", "text/event-stream");
                yield return streamReq.SendWebRequest();
                if (sub != subscription) yield break;
                streamReq?.Dispose();
                streamReq = null;
                yield return new WaitForSecondsRealtime(1f); // se cortó: reconecta
            }
        }

        static GameState ParseRoom(string text)
        {
            if (string.IsNullOrEmpty(text) || text == "null") return null;
            var o = JObject.Parse(text);
            var json = (string)o["json"];
            return json != null ? GameState.FromJson(json) : null;
        }

        static long LocalMs() => DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

        void CoarseOffsetFromDate(UnityWebRequest req, long t0)
        {
            if (offsetFromWrite) return;
            var date = req.GetResponseHeader("Date");
            if (date != null && DateTimeOffset.TryParse(date, out var d))
            {
                long mid = (t0 + LocalMs()) / 2;
                offset = d.ToUnixTimeMilliseconds() + 500 - mid; // el header tiene resolución de 1 s
            }
        }

        // ---------- acciones ----------
        public void Dispatch(string code, GameAction action, Action<string> done)
        {
            host.StartCoroutine(DispatchCo(code, action, done));
        }

        IEnumerator DispatchCo(string code, GameAction action, Action<string> done)
        {
            for (int attempt = 0; attempt < 12; attempt++)
            {
                string etag;
                GameState prev;
                using (var get = UnityWebRequest.Get(RoomUrl(code)))
                {
                    get.SetRequestHeader("X-Firebase-ETag", "true");
                    yield return get.SendWebRequest();
                    if (get.result != UnityWebRequest.Result.Success)
                    {
                        done?.Invoke("Error de conexión con Firebase: " + get.error);
                        yield break;
                    }
                    etag = get.GetResponseHeader("ETag");
                    try
                    {
                        prev = ParseRoom(get.downloadHandler.text);
                    }
                    catch (Exception e)
                    {
                        done?.Invoke("La sala tiene datos dañados: " + e.Message);
                        yield break;
                    }
                }

                if (action.now == 0 || attempt > 0) action.now = Now();
                var r = Engine.Reduce(prev, action);
                if (r.Error != null)
                {
                    done?.Invoke(r.Error);
                    yield break;
                }

                var body = "{\"json\":" + JsonConvert.ToString(r.State.ToJson()) + ",\"updatedAt\":{\".sv\":\"timestamp\"}}";
                using (var put = new UnityWebRequest(RoomUrl(code), "PUT"))
                {
                    put.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(body)) { contentType = "application/json" };
                    put.downloadHandler = new DownloadHandlerBuffer();
                    put.SetRequestHeader("Content-Type", "application/json");
                    if (!string.IsNullOrEmpty(etag)) put.SetRequestHeader("if-match", etag);
                    long t0 = LocalMs();
                    yield return put.SendWebRequest();
                    long t1 = LocalMs();
                    if (put.responseCode == 412) continue; // alguien escribió antes: reintenta con el estado nuevo
                    if (put.result != UnityWebRequest.Result.Success)
                    {
                        done?.Invoke("Error de conexión con Firebase: " + put.error);
                        yield break;
                    }
                    try
                    {
                        var resp = JObject.Parse(put.downloadHandler.text);
                        long server = (long)resp["updatedAt"];
                        offset = server - (t0 + t1) / 2;
                        offsetFromWrite = true;
                    }
                    catch
                    {
                        // sin hora del servidor: se mantiene la estimación anterior
                    }
                }
                Emit(code, r.State); // respuesta inmediata; el stream confirmará
                done?.Invoke(null);
                yield break;
            }
            done?.Invoke("Mucha gente jugando a la vez: intenta otra vez.");
        }

        // Lee un stream text/event-stream y entrega cada evento (nombre, data).
        class SseHandler : DownloadHandlerScript
        {
            public Action<string, string> OnEvent;
            readonly StringBuilder buf = new StringBuilder();
            readonly Decoder decoder = Encoding.UTF8.GetDecoder();
            readonly char[] chars = new char[16384];

            public SseHandler() : base(new byte[16384]) { }

            protected override bool ReceiveData(byte[] data, int dataLength)
            {
                if (data == null || dataLength == 0) return true;
                int offset = 0;
                while (offset < dataLength)
                {
                    int take = Math.Min(4096, dataLength - offset);
                    int n = decoder.GetChars(data, offset, take, chars, 0);
                    buf.Append(chars, 0, n);
                    offset += take;
                }
                Flush();
                return true;
            }

            void Flush()
            {
                while (true)
                {
                    string all = buf.ToString();
                    int end = all.IndexOf("\n\n", StringComparison.Ordinal);
                    if (end < 0) return;
                    string block = all.Substring(0, end);
                    buf.Remove(0, end + 2);
                    string ev = null;
                    var data = new StringBuilder();
                    foreach (var raw in block.Split('\n'))
                    {
                        var line = raw.TrimEnd('\r');
                        if (line.StartsWith("event:")) ev = line.Substring(6).Trim();
                        else if (line.StartsWith("data:")) data.Append(line.Substring(5).TrimStart());
                    }
                    if (ev != null) OnEvent?.Invoke(ev, data.ToString());
                }
            }
        }
    }
}
