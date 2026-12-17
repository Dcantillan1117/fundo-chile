// Controlador principal: conecta la red, el tablero 3D y la interfaz.
using System;
using FundoChile.Core;
using FundoChile.Net;
using FundoChile.UI;
using FundoChile.View;
using UnityEngine;
using UnityEngine.EventSystems;

namespace FundoChile.App
{
    public class GameApp : MonoBehaviour
    {
        public static GameApp I { get; private set; }

        public IBackend Backend { get; private set; }
        public FirebaseBackend Online { get; private set; }
        public LocalBackend Practice { get; private set; }
        public bool OnlineAvailable => Online != null;
        public string MyId { get; private set; }
        public string Room { get; private set; }
        public GameState State { get; private set; }
        public Player Me => State?.Get(MyId);
        public BoardView Board { get; private set; }
        public CameraRig Cam { get; private set; }
        public Screens Screens { get; private set; }
        public MusicaMenu Music { get; private set; }
        public bool IsPractice => Backend == Practice;
        public static bool AutoPlay { get; private set; }

        public event Action StateChanged;

        long stoppedAt;
        bool wasMoving;
        float nextAutoTry, nextCloseTry, nextBot;
        bool waitingFirstState;

        public static void Boot()
        {
            if (I != null) return;
            var go = new GameObject("FundoChile");
            DontDestroyOnLoad(go);
            go.AddComponent<GameApp>();
        }

        void Awake()
        {
            I = this;
            Application.targetFrameRate = 120;
            Application.runInBackground = true;
            Ajustes.AplicarAlIniciar(); // modo de pantalla y resolución guardados (la primera vez, la del monitor)
            // prueba: FundoChile.exe -fcautoplay -> en la práctica la máquina también juega por ti, más rápido
            AutoPlay = Array.IndexOf(Environment.GetCommandLineArgs(), "-fcautoplay") >= 0;
            MyId = AutoPlay ? "bot-" + Ids.NewPlayerId() : Ids.NewPlayerId();

            var cfg = FundoConfig.Load();
            if (cfg != null) Online = new FirebaseBackend(cfg.databaseURL, this);
            Practice = new LocalBackend();
            Backend = Online ?? (IBackend)Practice;

            // cámara
            var camGo = Camera.main != null ? Camera.main.gameObject : new GameObject("Main Camera", typeof(Camera));
            camGo.tag = "MainCamera";
            var cam = camGo.GetComponent<Camera>();
            cam.clearFlags = CameraClearFlags.Skybox;
            cam.fieldOfView = 38;
            cam.nearClipPlane = 0.3f;
            cam.farClipPlane = 600;
            if (camGo.GetComponent<AudioListener>() == null) camGo.AddComponent<AudioListener>();
            Cam = camGo.TryGetComponent(out CameraRig rig) ? rig : camGo.AddComponent<CameraRig>();
            foreach (var l in FindObjectsByType<Light>(FindObjectsSortMode.None)) Destroy(l.gameObject);

            new GameObject("Mundo").AddComponent<WorldBuilder>().Build();
            var boardGo = new GameObject("Tablero");
            Board = boardGo.AddComponent<BoardView>();
            Board.Build();

            UIKit.EnsureEventSystem();
            Screens = gameObject.AddComponent<Screens>();
            Screens.Init(this);
            Music = gameObject.AddComponent<MusicaMenu>();
            AutoShot.MaybeStart(this);
            Vitrina.MaybeStart(this);
        }

        // ---------- salas ----------
        public void Act(string type, Action<GameAction> configure = null, bool silent = false, Action<string> done = null)
        {
            if (Room == null) return;
            var a = new GameAction(type) { playerId = MyId, now = Backend.Now() };
            configure?.Invoke(a);
            Backend.Dispatch(Room, a, err =>
            {
                if (err != null && !silent) Screens.Toast(BoardData.Plain(err));
                done?.Invoke(err);
            });
        }

        public void CreateRoom(string name)
        {
            Backend = Online ?? (IBackend)Practice;
            TryCreate(name, 0);
        }

        void TryCreate(string name, int attempt)
        {
            if (attempt >= 5)
            {
                Screens.Toast("No se pudo crear la sala, intenta otra vez.");
                return;
            }
            var code = Ids.NewRoomCode();
            Screens.Busy(true);
            Backend.Dispatch(code, new GameAction("create") { code = code, playerId = MyId, name = name }, err =>
            {
                Screens.Busy(false);
                if (err == null) Enter(code);
                else if (err.Contains("ya existe")) TryCreate(name, attempt + 1);
                else Screens.Toast(err);
            });
        }

        public void JoinRoom(string code, string name)
        {
            code = (code ?? "").Trim().ToUpperInvariant();
            if (code.Length != 4) { Screens.Toast("El código tiene 4 letras."); return; }
            if (!OnlineAvailable) { Screens.Toast("Falta configurar Firebase para jugar online (mira el README)."); return; }
            Backend = Online;
            Screens.Busy(true);
            Backend.Dispatch(code, new GameAction("join") { playerId = MyId, name = name }, err =>
            {
                Screens.Busy(false);
                if (err != null) Screens.Toast(err);
                else Enter(code);
            });
        }

        static readonly string[] BotNames = { "Don Pepe", "Tía Rosa", "El Cabro", "Doña Juana", "Compadre Lucho" };

        public void PlayPractice(string name, int bots)
        {
            if (Room != null) Exit(); // por si quedaba una partida abierta
            Practice = new LocalBackend(); // cada práctica parte de cero
            Backend = Practice;
            const string code = "PRAC";
            Practice.Dispatch(code, new GameAction("create") { code = code, playerId = MyId, name = name }, null);
            for (int i = 0; i < bots; i++)
            {
                var botName = BotNames[i % BotNames.Length];
                if (string.Equals(botName, name, StringComparison.OrdinalIgnoreCase)) botName += " II";
                Practice.Dispatch(code, new GameAction("join") { playerId = "bot-" + i, name = botName }, null);
            }
            Enter(code);
        }

        void Enter(string code)
        {
            Room = code;
            waitingFirstState = true;
            Backend.Subscribe(code, OnState);
        }

        public void Exit()
        {
            Backend.Unsubscribe();
            Room = null;
            State = null;
            Board.SetState(null);
            Screens.Hud?.ResetGame();
            Screens.Show();
            StateChanged?.Invoke();
        }

        void OnState(GameState s)
        {
            if (s == null && waitingFirstState && Room != null)
            {
                // la sala no existe (o se borró)
                Screens.Toast("La sala " + Room + " no existe.");
                Exit();
                return;
            }
            waitingFirstState = false;
            State = s;
            Board.SetState(s);
            Screens.Show();
            StateChanged?.Invoke();
        }

        // ---------- ciclo ----------
        float followUntil;

        public bool FollowPiece
        {
            get => PlayerPrefs.GetInt("fc:seguir", 1) == 1;
            set { PlayerPrefs.SetInt("fc:seguir", value ? 1 : 0); PlayerPrefs.Save(); if (!value) Cam.follow = null; }
        }

        void Update()
        {
            var s = State;
            if (s != null && Room != null)
            {
                long now = Backend.Now();
                bool moving = Board.Moving;
                if (wasMoving && !moving) stoppedAt = now;
                if (!wasMoving && !moving && stoppedAt == 0) stoppedAt = now;
                wasMoving = moving;

                // la cámara sigue a la ficha mientras avanza y vuelve a la vista general al llegar
                if (FollowPiece && s.status == "playing" && Board.DiceRolling)
                {
                    // primero la cámara mira los dados rodar
                    Cam.follow = Board.DiceCenter;
                    followUntil = Time.unscaledTime + 1.1f;
                }
                else if (FollowPiece && s.status == "playing" && Board.MovingPiecePos(out var piecePos))
                {
                    Cam.follow = piecePos;
                    followUntil = Time.unscaledTime + 1.1f;
                }
                else if (Time.unscaledTime > followUntil) Cam.follow = null;

                // la cámara mira desde el lado del tablero donde va la ficha del turno: al doblar una esquina, gira
                var curP = s.Current;
                if (FollowPiece && s.status == "playing" && curP != null && !curP.bankrupt)
                {
                    int shown = Board.DisplayedPos(curP.id);
                    if (shown >= 0 && shown / 10 != Cam.Side) Cam.FaceSide(shown / 10);
                }

                // fin de turno automático: 5 s sin hacer nada después de que la ficha se detiene
                long left = AutoEndLeft();
                if (left == 0 && Time.unscaledTime >= nextAutoTry)
                {
                    nextAutoTry = Time.unscaledTime + 1f;
                    Act("autoEnd", null, true);
                }
                // cierre de subasta cuando se acaba el tiempo (lo pide cualquier jugador)
                if (s.status == "playing" && s.auction != null && now >= s.auction.endsAt && Time.unscaledTime >= nextCloseTry)
                {
                    nextCloseTry = Time.unscaledTime + 0.7f;
                    Act("closeAuction", null, true);
                }
                // la máquina juega en el modo práctica
                if (IsPractice && Time.unscaledTime >= nextBot)
                {
                    var a = Bots.Next(s, now, moving || Screens.RevealBusy);
                    if (a != null)
                    {
                        nextBot = Time.unscaledTime + (a.type == "roll" ? 0.9f : 0.75f) * (AutoPlay ? 0.25f : 1f);
                        a.now = now;
                        Practice.Dispatch(Room, a, err => { if (err != null) Debug.LogWarning("Bot: " + a.type + " rechazado: " + err); });
                        if (AutoPlay) Debug.Log($"[autoplay] {a.type} {a.playerId} -> estado {Practice.Peek(Room)?.status}");
                    }
                }
            }
            HandleBoardClicks();
        }

        // ms que faltan para el fin automático, o -1 si no corresponde.
        public long AutoEndLeft()
        {
            var s = State;
            if (s == null || s.status != "playing" || s.phase != "end" || s.auction != null) return -1;
            var cur = s.Current;
            if (cur == null || cur.money < 0 || Board.Moving) return -1;
            long at = Math.Max(Engine.AutoEndFrom(s) + BoardData.AUTO_END_MS, stoppedAt + BoardData.AUTO_END_MS);
            return Math.Max(0, at - Backend.Now());
        }

        void HandleBoardClicks()
        {
            if (State == null || State.status == "lobby" || !Input.GetMouseButtonUp(0)) return;
            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()) return;
            var cam = Camera.main;
            if (cam == null) return;
            if (Physics.Raycast(cam.ScreenPointToRay(Input.mousePosition), out var hit, 200))
            {
                var sc = hit.collider.GetComponent<SquareClick>();
                if (sc != null) Screens.OpenSquare(sc.Index);
            }
        }
    }

    public static class Bootstrap
    {
        // Arranca el juego en cualquier escena, sin tener que armar nada a mano en el editor.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Start() => GameApp.Boot();
    }
}
