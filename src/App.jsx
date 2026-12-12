import { useCallback, useEffect, useRef, useState } from 'react';
import { backend, getPlayerId, newRoomCode } from './net/backend.js';
import Home from './components/Home.jsx';
import Lobby from './components/Lobby.jsx';
import Game from './components/Game.jsx';

const pid = getPlayerId();

function roomFromUrl() {
  const c = new URLSearchParams(location.search).get('sala');
  return c ? c.toUpperCase() : '';
}

function setUrlRoom(code) {
  const url = new URL(location.href);
  if (code) url.searchParams.set('sala', code);
  else url.searchParams.delete('sala');
  history.replaceState(null, '', url);
}

export default function App() {
  const [room, setRoom] = useState(() => sessionStorage.getItem('fc:room') || '');
  const [state, setState] = useState(undefined); // undefined = cargando, null = no existe
  const [toast, setToast] = useState(null);
  const toastTimer = useRef(null);

  const showToast = useCallback((msg) => {
    setToast(msg);
    clearTimeout(toastTimer.current);
    toastTimer.current = setTimeout(() => setToast(null), 3500);
  }, []);

  useEffect(() => {
    if (!room) return undefined;
    setState(undefined);
    return backend.subscribe(room, (s, err) => {
      if (err) showToast('No se pudo leer la sala: ' + err.message);
      setState(s);
    });
  }, [room, showToast]);

  const enter = (code) => {
    sessionStorage.setItem('fc:room', code);
    setUrlRoom(code);
    setRoom(code);
  };

  const exit = () => {
    sessionStorage.removeItem('fc:room');
    setUrlRoom('');
    setRoom('');
    setState(undefined);
  };

  const act = useCallback(
    async (type, extra = {}, { silent = false } = {}) => {
      const r = await backend.dispatch(room, { type, playerId: pid, now: backend.now(), ...extra });
      if (r.error && !silent) showToast(r.error);
      return r;
    },
    [room, showToast],
  );

  const create = async (name) => {
    for (let i = 0; i < 5; i++) {
      const code = newRoomCode();
      const r = await backend.dispatch(code, { type: 'create', code, playerId: pid, name });
      if (!r.error) return enter(code);
      if (!r.error.includes('ya existe')) return showToast(r.error);
    }
    showToast('No se pudo crear la sala, intenta otra vez.');
  };

  const join = async (code, name) => {
    code = code.trim().toUpperCase();
    if (!/^[A-Z]{4}$/.test(code)) return showToast('El código tiene 4 letras.');
    const r = await backend.dispatch(code, { type: 'join', playerId: pid, name });
    if (r.error) return showToast(r.error);
    enter(code);
  };

  let screen;
  const me = state && state.players.find((p) => p.id === pid);
  if (!room || state === null || (state && !me)) {
    screen = (
      <Home
        mode={backend.mode}
        initialCode={room || roomFromUrl()}
        missing={room && state === null}
        onCreate={create}
        onJoin={join}
        onClearMissing={exit}
      />
    );
  } else if (state === undefined) {
    screen = <div className="loading">Cargando sala {room}…</div>;
  } else if (state.status === 'lobby') {
    screen = <Lobby state={state} me={me} mode={backend.mode} act={act} onExit={exit} />;
  } else {
    screen = <Game state={state} me={me} act={act} onExit={exit} now={backend.now} />;
  }

  return (
    <>
      {screen}
      {toast && (
        <div className="toast" role="alert" onClick={() => setToast(null)}>
          {toast}
        </div>
      )}
    </>
  );
}
