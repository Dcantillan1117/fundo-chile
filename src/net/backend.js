import { firebaseConfig } from '../firebaseConfig.js';
import { createFirebaseBackend } from './firebase.js';
import { createLocalBackend } from './local.js';

const forceLocal = new URLSearchParams(location.search).has('local');
const hasFirebase = Boolean(firebaseConfig.apiKey && firebaseConfig.databaseURL);

export const backend = hasFirebase && !forceLocal ? createFirebaseBackend(firebaseConfig) : createLocalBackend();

// Identidad del jugador: una por pestaña (así se puede probar con varias pestañas).
export function getPlayerId() {
  let id = sessionStorage.getItem('fc:pid');
  if (!id) {
    id = Math.random().toString(36).slice(2, 10) + Date.now().toString(36);
    sessionStorage.setItem('fc:pid', id);
  }
  return id;
}

const LETTERS = 'ABCDEFGHJKLMNPQRSTUVWXYZ';
export function newRoomCode() {
  let c = '';
  for (let i = 0; i < 4; i++) c += LETTERS[Math.floor(Math.random() * LETTERS.length)];
  return c;
}
