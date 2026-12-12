import { defineConfig } from 'vite';
import react from '@vitejs/plugin-react';

export default defineConfig({
  plugins: [react()],
  // La carpeta unity/ es el proyecto de escritorio: Vite no debe vigilarla
  // (bloquea los archivos que Unity está escribiendo).
  server: { watch: { ignored: ['**/unity/**'] } },
});
