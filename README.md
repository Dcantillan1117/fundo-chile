# 🗿 Fundo Chile

Juego de mesa online para jugar con amigos: compra ciudades de Arica a Punta Arenas, cobra arriendo, construye casas y edificios, y deja a todos en quiebra.

Cada jugador entra desde su celular o PC con un código de sala de 4 letras. La partida se sincroniza en tiempo real usando Firebase Realtime Database (plan gratuito).

## Reglas rápidas

- Empiezas con $1.500.000 y cobras $200.000 cada vez que pasas por la **Salida**.
- Si caes en una propiedad libre puedes comprarla; si es de otro, pagas arriendo.
- Con todas las propiedades de una zona el arriendo se duplica y puedes construir casas (parejo) hasta llegar a un edificio.
- Puertos: más puertos, más arriendo. Servicios (Luz y Agua): se cobra según los dados.
- **Control de Carabineros** te manda al calabozo. Para salir: saca dobles, paga $50.000 o usa una tarjeta. Tres dobles seguidos también te mandan preso.
- Puedes hipotecar propiedades, vender casas e intercambiar propiedades y plata con otros jugadores.
- Una hipoteca dura 3 vueltas del dueño por la Salida (cuentan también las que da por tarjetas o al salir del calabozo). Si a la tercera no la levantó, la propiedad se remata entre los demás jugadores y el dueño recibe el 50% de lo que se pague.
- Si quedas con plata negativa, tienes que hipotecar o vender, o declararte en quiebra. Las propiedades del que quiebra se **subastan** una por una, partiendo en el 50% de su valor. Gana el último que quede en pie.
- En las subastas cada jugador puede ofrecer o **pasar**. Cuando todos los demás pasaron, la subasta se cierra al tiro.
- Un intercambio siempre necesita algo de ambos lados (no se vale pedir a cambio de nada).
- **Ronda de negocios:** cuando el banco ya no tiene propiedades, el jugador que no tiene ninguna zona completa debe proponer un intercambio antes de tirar los dados.
- Los botones de tirar dados y terminar turno están en el centro del tablero. Cuando alguien paga arriendo, aparece un aviso con el monto.
- Si después de tirar (y de que termine la animación de la ficha) no haces nada por 5 segundos, el turno termina solo.

## Desarrollo local

```bash
npm install
npm run dev      # http://localhost:5173
npm test         # pruebas del motor del juego
```

Sin Firebase configurado el juego funciona en **modo local**: abre varias pestañas del mismo navegador para simular jugadores. Agregando `?local` a la URL se fuerza ese modo.

## Configurar Firebase (una sola vez)

1. Entra a https://console.firebase.google.com y crea un proyecto (Google Analytics no es necesario).
2. En el menú: **Compilación → Realtime Database → Crear base de datos**. Elige la ubicación que quieras y parte en **modo bloqueado**.
3. En la pestaña **Reglas** de la base de datos, pega el contenido de [`database.rules.json`](database.rules.json) y publica.
4. En **Configuración del proyecto → Tus apps**, agrega una **app web** (`</>`). Copia los valores de `firebaseConfig`.
5. Crea un archivo `.env.local` en la raíz del proyecto (no se sube a GitHub):

```
VITE_FIREBASE_API_KEY=...
VITE_FIREBASE_AUTH_DOMAIN=tu-proyecto.firebaseapp.com
VITE_FIREBASE_DATABASE_URL=https://tu-proyecto-default-rtdb.firebaseio.com
VITE_FIREBASE_PROJECT_ID=tu-proyecto
VITE_FIREBASE_APP_ID=...
```

> Ojo: el `databaseURL` aparece en la consola de Realtime Database. Si tu base de datos no está en EE.UU. la URL termina en `firebasedatabase.app`.

## Subir a Vercel

1. Entra a https://vercel.com, inicia sesión con GitHub y elige **Add New → Project**.
2. Importa este repositorio. Vercel detecta Vite solo (build `npm run build`, salida `dist`).
3. En **Environment Variables** agrega las mismas 5 variables `VITE_FIREBASE_*` del paso anterior.
4. **Deploy**. Comparte el link con tus amigos: uno crea la sala y los demás entran con el código (o con el link de invitación).

Cada vez que hagas `git push`, Vercel vuelve a publicar automáticamente.

## Estructura

```
src/game/board.js     casillas, zonas, tarjetas y montos
src/game/engine.js    reglas del juego (funciones puras)
src/net/              conexión: Firebase o modo local
src/components/       pantallas: inicio, sala, tablero, panel y ventanas
```
