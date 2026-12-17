# 🗿 Fundo Chile

Juego de mesa de escritorio para Windows, hecho en Unity 6: compra ciudades de Arica a Punta Arenas, cobra arriendo, construye casas y edificios, y deja a todos en quiebra.

Se juega online con amigos usando un código de sala de 4 letras (la partida se sincroniza con Firebase Realtime Database, plan gratuito) o contra la máquina, sin internet.

- Tablero 3D sobre una mesa en pleno fundo, con cielo, cordillera nevada, volcán humeante, lago, araucarias, álamos y nubes.
- Fichas en 3D (moái, pingüino, llama, empanada, cóndor...) que avanzan casilla por casilla, dados que ruedan y casas y edificios que aparecen sobre el tablero.
- Las casillas especiales llevan un ícono impreso: ancla en los puertos, ampolleta y gota en los servicios, signo de pregunta en Fortuna, estrella en Cosas de Chile, monedas y auto en los impuestos.
- Cuando una ficha avanza, la cámara se acerca y la sigue hasta que llega (se puede apagar con el botón "Seguir ficha").
- Al hacer clic en una propiedad, su tarjeta muestra una foto real del lugar (fotos de Wikimedia Commons; autores y licencias en [CREDITOS-FOTOS.md](CREDITOS-FOTOS.md)).
- Varias fichas usan modelos 3D low-poly de [Poly Pizza](https://poly.pizza) (CC0 y CC-BY; autores en [CREDITOS-MODELOS.md](CREDITOS-MODELOS.md)).
- Música de fondo en el menú, en loop sin corte, y Opciones para el modo de pantalla, la resolución y el volumen de sonidos y música (origen de cada sonido en [CREDITOS-SONIDOS.md](CREDITOS-SONIDOS.md)).
- Cámara: clic derecho y arrastrar para girar, rueda para acercar, Espacio para volver a la vista inicial (también hay vista aérea).
- Modo **contra la máquina** con 1 a 5 rivales.

## Descargar y jugar

1. Entra a [**Releases**](https://github.com/Dcantillan1117/fundo-chile/releases/latest) y descarga `FundoChile-Setup-<versión>.exe`.
2. Ábrelo e instala. No pide permisos de administrador: se instala en tu usuario y deja un acceso directo en el menú Inicio (y en el escritorio si lo marcas).
3. Si Windows muestra "Windows protegió su PC", haz clic en **Más información → Ejecutar de todas formas**. Aparece porque el instalador no está firmado con un certificado pagado; no es un virus.
4. Abre Fundo Chile, escribe tu nombre y:
   - **Crear sala online** y comparte el código de 4 letras con tus amigos, o
   - **Unirse** con el código que te pasaron, o
   - **Jugar contra la máquina**, sin internet.

Para desinstalar: Configuración de Windows → Aplicaciones → Fundo Chile → Desinstalar.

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

## Instalar el proyecto en tu PC (colaboradores)

Pasos para dejar el proyecto funcionando en un PC con Windows 10 u 11, partiendo de cero.

### 1. Aceptar la invitación al repositorio

El repositorio es privado. Acepta la invitación que llegó a tu correo, o entra a https://github.com/Dcantillan1117/fundo-chile con tu cuenta de GitHub y acéptala ahí.

### 2. Instalar Git

Descárgalo de https://git-scm.com/download/win e instálalo con las opciones por defecto. También se puede instalar desde PowerShell:

```powershell
winget install --id Git.Git -e
```

### 3. Clonar el repositorio

En PowerShell, ubícate en la carpeta donde quieras dejar el proyecto y ejecuta:

```powershell
git clone https://github.com/Dcantillan1117/fundo-chile.git
```

La primera vez se abre una ventana para iniciar sesión en GitHub (como el repositorio es privado, tiene que ser con la cuenta que aceptó la invitación).

### 4. Instalar Unity Hub y Unity 6000.3.28f1

1. Descarga Unity Hub desde https://unity.com/download, instálalo e inicia sesión (una cuenta Unity gratuita sirve, con licencia **Personal**).
2. Instala **exactamente** la versión **6000.3.28f1**, que es la que usa el proyecto. La forma más fácil es pegar este link en el navegador con Unity Hub abierto:

   ```
   unityhub://6000.3.28f1/8f082d2fe476
   ```

   También puedes buscarla en el [archivo de versiones de Unity](https://unity.com/releases/editor/archive). En los módulos no hace falta agregar nada: el soporte para compilar en Windows ya viene incluido. Visual Studio es opcional, para editar el código con autocompletado.

### 5. Abrir el proyecto

1. En Unity Hub: **Projects → Add → Add project from disk** y elige la carpeta `fundo-chile` que clonaste.
2. Ábrelo. La primera vez se demora varios minutos porque Unity arma la carpeta `Library` (esa carpeta es local y no se sube a git).
3. Abre la escena `Assets/FundoChile/Scenes/Main.unity` y presiona **Play**. Todo el juego (tablero, paisaje e interfaz) se arma solo al iniciar.

### 6. Configurar el modo online

Sin este paso el juego funciona, pero solo contra la máquina.

1. Pídele a Dcantillan1117 la URL de la base de datos de Firebase. Te la tiene que pasar por interno, porque no se sube al repositorio.
2. Copia `FundoConfig.example.json` a `Assets/FundoChile/Resources/FundoConfig.json` y reemplaza la URL de ejemplo por la que te pasaron:

   ```json
   { "databaseURL": "https://...firebaseio.com" }
   ```

   Ese archivo está en `.gitignore`, así que no se sube a git aunque hagas `git add -A`.

### 7. Trabajar con git

Antes de empezar, baja los cambios nuevos:

```powershell
git pull
```

Para subir tus cambios, haz cada cambio en una rama propia y abre un pull request en GitHub, así nadie pisa el trabajo del otro:

```powershell
git checkout -b mi-cambio
git add -A
git commit -m "Describe lo que cambiaste"
git push -u origin mi-cambio
```

Cierra Unity antes de un `git pull` que traiga muchos cambios. Las carpetas `Library`, `Temp`, `Logs`, `UserSettings` y `Build` son locales y git las ignora.

### 8. Pruebas del motor (opcional)

Las reglas del juego tienen pruebas que se corren fuera de Unity. Necesitan el SDK de .NET 11 (https://dotnet.microsoft.com/download):

```powershell
cd EngineTests
dotnet run -c Release
```

Tienen que terminar con `OK: todas las pruebas pasaron`.

## Compilar el juego para Windows

En el editor: menú **Fundo Chile → Compilar para Windows**. El juego queda en `Build/Windows/FundoChile.exe`; esa carpeta completa es la que se comparte con los amigos para jugar (si tenía `FundoConfig.json` al compilar, el .exe ya viene con el modo online).

Desde la consola:

```
"C:\Program Files\Unity\Hub\Editor\6000.3.28f1\Editor\Unity.exe" -batchmode -quit -projectPath . -executeMethod FundoChile.EditorTools.FundoBuild.BuildWindows
```

Todo (tablero, fichas, paisaje e interfaz) se genera por código al iniciar, así que no hay que armar nada a mano en la escena.

## Crear el instalador (para publicar una versión nueva)

Necesitas Unity 6000.3.28f1, [Inno Setup 6](https://jrsoftware.org/isinfo.php) (`winget install JRSoftware.InnoSetup`) y el archivo `Assets/FundoChile/Resources/FundoConfig.json` con la URL de Firebase (sin él, el instalador sale sin modo online). Desde la raíz del repo:

```powershell
powershell -ExecutionPolicy Bypass -File installer\crear-instalador.ps1 -Version 1.1
```

Compila el juego sin abrir ventanas y deja `Build\Instalador\FundoChile-Setup-1.1.exe`. Para publicarlo:

```powershell
gh release create v1.1 Build\Instalador\FundoChile-Setup-1.1.exe --title "Fundo Chile 1.1" --notes "Qué cambió"
```

El instalador no se sube al repositorio (la carpeta `Build` está ignorada): va como archivo adjunto de la versión en Releases.

## Configurar Firebase (una sola vez, solo para crear una base de datos nueva)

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
installer/                        instalador de Windows (Inno Setup) y script para armarlo
```

## Guía de estilo

Colores, letras, tamaños, espacios, bordes y sombras del juego: [GUIA-DE-ESTILO.md](GUIA-DE-ESTILO.md). Los colores se usan siempre desde `Paleta.cs`.
