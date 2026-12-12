import { reduce } from '../game/engine.js';

// Modo local: guarda las salas en localStorage y avisa a las otras pestañas del mismo navegador.
// Sirve para probar sin Firebase (abre varias pestañas y juega contra ti mismo).
const KEY = (code) => `fundochile:room:${code}`;

export function createLocalBackend() {
  const channel = new BroadcastChannel('fundochile');
  const listeners = new Set();

  const notify = (code) => listeners.forEach((l) => l(code));
  channel.onmessage = (e) => notify(e.data);

  const read = (code) => {
    const raw = localStorage.getItem(KEY(code));
    return raw ? JSON.parse(raw) : null;
  };

  return {
    mode: 'local',
    now: () => Date.now(),

    subscribe(code, cb) {
      const l = (c) => {
        if (c === code) cb(read(code));
      };
      listeners.add(l);
      cb(read(code));
      return () => listeners.delete(l);
    },

    async dispatch(code, action) {
      const r = reduce(read(code), action);
      if (r.error) return { error: r.error };
      localStorage.setItem(KEY(code), JSON.stringify(r.state));
      channel.postMessage(code);
      notify(code);
      return { ok: true };
    },
  };
}
