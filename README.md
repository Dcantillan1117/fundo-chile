# 🗿 Fundo Chile

Juego de mesa de escritorio para Windows, hecho en Unity 6: compra ciudades de Arica a Punta Arenas, cobra arriendo, construye casas y edificios, y deja a todos en quiebra.

Se juega online con amigos usando un código de sala de 4 letras (la partida se sincroniza con Firebase Realtime Database, plan gratuito) o contra la máquina, sin internet.

- Tablero 3D sobre una mesa en pleno fundo, con cielo, cordillera nevada, volcán humeante, lago, araucarias, álamos y nubes.
- Fichas en 3D (moái, pingüino, llama, empanada, cóndor...) que avanzan casilla por casilla, dados que ruedan y casas y edificios que aparecen sobre el tablero.
- Cámara: clic derecho y arrastrar para girar, rueda para acercar, Espacio para volver a la vista inicial (también hay vista aérea).
- Modo **contra la máquina** con 1 a 5 rivales.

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

## Abrir y compilar

1. Abre la carpeta del repositorio con Unity Hub (versión **6000.3.28f1**).
2. Para jugar online, copia `FundoConfig.example.json` a `Assets/FundoChile/Resources/FundoConfig.json` y pon la URL de tu Realtime Database (ver abajo). Ese archivo no se sube a git. Sin él solo funciona el modo contra la máquina.
3. En el editor: menú **Fundo Chile → Compilar para Windows**. El juego queda en `Build/Windows/FundoChile.exe`; esa carpeta completa es la que se comparte con los amigos.

Desde la consola:

```
"C:\Program Files\Unity\Hub\Editor\6000.3.28f1\Editor\Unity.exe" -batchmode -quit -projectPath . -executeMethod FundoChile.EditorTools.FundoBuild.BuildWindows
```

Todo (tablero, fichas, paisaje e interfaz) se genera por código al iniciar, así que no hay que armar nada a mano en la escena.

Pruebas del motor del juego (necesitan el SDK de .NET):

```
cd EngineTests
dotnet run -c Release
```

## Configurar Firebase (una sola vez)

1. Entra a https://console.firebase.google.com y crea un proyecto (Google Analytics no es necesario).
2. En el menú: **Compilación → Realtime Database → Crear base de datos**. Elige la ubicación que quieras y parte en **modo bloqueado**.
3. En la pestaña **Reglas** de la base de datos, pega el contenido de [`database.rules.json`](database.rules.json) y publica.
4. Copia la URL de la base de datos (aparece arriba en Realtime Database) en `Assets/FundoChile/Resources/FundoConfig.json`:

```json
{ "databaseURL": "https://tu-proyecto-default-rtdb.firebaseio.com" }
```

> Si tu base de datos no está en EE.UU. la URL termina en `firebasedatabase.app`.

## Estructura

```
Assets/FundoChile/Scripts/Core/   reglas del juego, casillas, tarjetas y montos
Assets/FundoChile/Scripts/Net/    Firebase (REST + streaming) y modo local con bots
Assets/FundoChile/Scripts/View/   tablero, fichas, dados, paisaje y cámara
Assets/FundoChile/Scripts/UI/     pantallas: inicio, sala, partida y ventanas
Assets/FundoChile/Editor/         preparar el proyecto y compilar para Windows
EngineTests/                      pruebas del motor (dotnet)
```
