// Configuración web de Firebase, leída desde variables de entorno VITE_FIREBASE_*
// (archivo .env.local en tu PC, y "Environment Variables" en Vercel). Ver README.md.
// Estos valores no son secretos: la seguridad la dan las reglas de la base de datos.
// Si faltan, el juego funciona en "modo local": solo entre pestañas del mismo navegador.

const env = import.meta.env;

export const firebaseConfig = {
  apiKey: env.VITE_FIREBASE_API_KEY || '',
  authDomain: env.VITE_FIREBASE_AUTH_DOMAIN || '',
  databaseURL: env.VITE_FIREBASE_DATABASE_URL || '',
  projectId: env.VITE_FIREBASE_PROJECT_ID || '',
  appId: env.VITE_FIREBASE_APP_ID || '',
};
