import { initializeApp } from 'firebase/app';
import { getDatabase, ref, onValue, runTransaction } from 'firebase/database';
import { reduce } from '../game/engine.js';

// Cada sala se guarda en rooms/CODIGO como { json, updatedAt }.
// Las acciones se aplican con una transacción: Firebase garantiza que se ejecutan de a una.
export function createFirebaseBackend(config) {
  const app = initializeApp(config);
  const db = getDatabase(app);

  // Diferencia entre el reloj de este equipo y el de Firebase, para que todos cuenten igual el tiempo.
  let offset = 0;
  onValue(ref(db, '.info/serverTimeOffset'), (snap) => {
    offset = Number(snap.val()) || 0;
  });

  return {
    mode: 'firebase',
    now: () => Date.now() + offset,

    subscribe(code, cb) {
      return onValue(
        ref(db, `rooms/${code}`),
        (snap) => {
          const v = snap.val();
          cb(v && v.json ? JSON.parse(v.json) : null);
        },
        (err) => cb(null, err),
      );
    },

    async dispatch(code, action) {
      let error = null;
      try {
        const res = await runTransaction(
          ref(db, `rooms/${code}`),
          (cur) => {
            error = null;
            const prev = cur && cur.json ? JSON.parse(cur.json) : null;
            // Sin caché local, Firebase llama primero con null: lo devolvemos tal cual
            // para que reintente con el valor real del servidor.
            if (prev === null && action.type !== 'create') return cur;
            const r = reduce(prev, action);
            if (r.error) {
              error = r.error;
              return undefined; // aborta la transacción
            }
            return { json: JSON.stringify(r.state), updatedAt: Date.now() };
          },
          { applyLocally: false },
        );
        if (error) return { error };
        if (!res.committed || !res.snapshot.exists()) return { error: 'La sala no existe.' };
        return { ok: true };
      } catch (e) {
        return { error: 'Error de conexión con Firebase: ' + e.message };
      }
    },
  };
}
