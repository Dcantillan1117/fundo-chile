# Guía de estilo de Fundo Chile

Reglas para que todo lo que se agregue al juego (pantallas, ventanas, cartas, casillas, fichas) se vea del mismo juego. La versión visual, con muestras de color, ejemplos de letras y capturas, está en la página **Fundo Chile** de Claude (sistema de diseño): https://claude.ai/artifact/92fEKhHwHJVYkYbwgwUoEz

Esta guía y esa página dicen lo mismo. Si cambias una, cambia la otra. Y lo que manda de verdad es el código: `Paleta.cs`, `Fuentes.cs` y `UIKit.cs`.

## El estilo en una frase

Un **fundo chileno** convertido en juego de mesa: cremas y papeles de campo, tierra y madera, con el **rojo y el azul de la bandera** para la marca y las acciones, y un **dorado** para lo que hay que destacar. Superficies lisas, esquinas redondeadas y sombras duras y cortas, como piezas de cartón sobre la mesa. Nada de degradados, brillos ni efectos de moda.

## Dónde vive cada cosa

| Qué | Dónde | Cómo se usa |
| --- | --- | --- |
| Colores | `Assets/FundoChile/Scripts/UI/Paleta.cs` | `Paleta.Rojo`, `Paleta.Crema`… Cada color trae un comentario con su uso. |
| Colores dentro de un texto | `Paleta.Html(color)` | `$"<color={Paleta.Html(Paleta.Azul)}>FUNDO</color>"` |
| Colores de zonas y de jugadores | `Assets/FundoChile/Scripts/Core/BoardData.cs` | `GROUPS[..].Color` y `COLORS`. Se quedan en Core porque también los usa el servidor. |
| Letras | `Assets/FundoChile/Scripts/UI/Fuentes.cs` | `Fuentes.Titulo`, `Fuentes.Texto`… |
| Botones, paneles, campos, textos | `Assets/FundoChile/Scripts/UI/UIKit.cs` | `UIKit.Button`, `UIKit.Panel`, `UIKit.PaperPanel`, `UIKit.Title`, `UIKit.Label`, `UIKit.Input`, `UIKit.Icon`, `UIKit.Slider`, `UIKit.Selector` |
| Textos y piezas del tablero 3D | `Assets/FundoChile/Scripts/View/Kit.cs` | `Kit.Title3D`, `Kit.Text3D`, `Kit.Mat(color)` |
| Fichas, casas y edificio | `View/TokenFactory.cs`, `View/BuildingFactory.cs` | `TokenFactory.Build(ficha, color, padre)`, `BuildingFactory.Make(padre, casas)` |

## Reglas

1. **No escribas un color `#rrggbb` en el código.** Usa un color de `Paleta`. Si ninguno sirve, agrega uno nuevo en `Paleta.cs` con un nombre que diga para qué se usa (no cómo se ve) y un comentario `/// <summary>` con su uso. Agrégalo también a la página de la guía.
2. **Elige el color por su uso, no por el tono.** Si es el fondo de una ventana, va `Paleta.Crema`, aunque otro color se parezca.
3. **No escribas `new Color(...)` para un color de diseño.** Solo se acepta para transparencias que no son de la paleta (por ejemplo, el negro de una sombra).
4. **Una sola acción principal por pantalla:** el botón rojo (`Style.Primary`). La segunda va en azul (`Style.Blue`).
5. **Letras:** Fredoka para títulos y botones, Nunito para todo el texto y Cormorant Garamond solo para la presentación del estudio. No agregues otras familias.
6. **Nada de imágenes hechas con IA.** Las fotos son reales (Wikimedia Commons), con autor y licencia en `CREDITOS-FOTOS.md` y el crédito visible en la tarjeta.
7. **Revisa el contraste:** el texto normal necesita 4,5 : 1 contra su fondo (3 : 1 desde 24 px). No uses solo rojo contra verde para distinguir dos cosas.
8. **Revisa con la vitrina:** después de un cambio visual, compila y saca las capturas con `FundoChile.exe -fcvitrina <carpeta>`, y compáralas con las anteriores.

## Colores

Los nombres y valores exactos están en `Paleta.cs`. Las familias son:

- **Chile:** `Rojo` y `Azul` son la marca. `Rojo` es la acción principal (Comprar, Tirar dados), Fortuna, SALIDA y los dobles. `Azul` es la segunda acción, Cosas de Chile y "lo tuyo" (el "(tú)" del panel). Cada uno tiene su `…Oscuro` para el botón presionado. `RojoClaro` existe solo para que CHILE se lea sobre la barra oscura de arriba.
- **Fundo:** `Oro` destaca (jugar contra la máquina, la tarjeta elegida). `Crema` es el fondo de todo lo que flota: ventanas, paneles y cartas. `Papel` es para las notas dentro de un panel y `Arena` para los botones secundarios. `RielBarra` es la parte sin llenar de las barras de volumen.
- **Texto:** `Tinta` para el texto principal y `Apagado` para el secundario. `Blanco` va solo sobre fondos oscuros o de color.
- **Estados:** verdes para éxito y casas. `AvisoFondo` con `RojoOscuro` para deudas y Rendirse. `InfoFondo` con `Azul` para avisos neutros.
- **Tablero 3D:** madera, paño, casillas y las piezas de cada esquina.
- **Fichas:** los colores de las figuras de cada ficha (`FichaPiedra`, `FichaLana`, `FichaUva`…) y `FichaAro`, el aro dorado de la peana. Se reparten entre varias fichas: el blanco, el negro y las maderas son los mismos para todas.
- **Íconos y presentación:** los colores de los íconos de las casillas y de la intro Osito & Seon.

### Pares que hoy quedan bajo el mínimo de contraste

Se dejaron como estaban, para arreglarlos en el rediseño (fase 3). No los copies en pantallas nuevas.

| Texto | Fondo | Contraste | Dónde |
| --- | --- | --- | --- |
| `Apagado` | `Papel` | 4,2 | Texto secundario dentro de una nota |
| `Apagado` | `Seleccion` | 4,3 | "(máquina)" en la fila del jugador de turno |
| `OroTostado` | `Crema` | 3,6 | "(anfitrión)" y "tarjeta" en el panel |
| `VerdeCasas` | `Crema` | 3,4 | "2 casas" en una tarjeta de propiedad (13 px) |

## Letras

Las tres familias tienen licencia libre SIL OFL. Los `.ttf` están en `Assets/FundoChile/Fonts/` y de ahí salen las fuentes TextMeshPro (ver `Assets/FundoChile/Fonts/LEEME.md`).

| Familia | Para qué | En código |
| --- | --- | --- |
| Cormorant Garamond | Solo la presentación del estudio | `Fuentes.Presentacion`, `PresentacionGruesa`, `PresentacionCursiva` |
| Fredoka | Títulos, botones, nombres grandes en el tablero | `UIKit.Title` (SemiBold; `heavy: true` = Bold), `Kit.Title3D` |
| Nunito | Todo el texto | `UIKit.Label`, `Kit.Text3D` |

- Dentro de un texto, `<b>` e `<i>` usan la versión gruesa y la cursiva reales de la fuente.
- Los tamaños de la interfaz están en unidades con resolución de referencia 1920 × 1080.
- En el tablero 3D el tamaño va en unidades del mundo: `size` es el alto de la letra (TextMeshPro usa 1 unidad = 10 pt).
- Los emojis no se dibujan: los textos del juego los quitan antes de mostrarse.

### Tamaños en uso

| Estilo | Familia | Tamaño | Grosor | Dónde |
| --- | --- | --- | --- | --- |
| titulo-dorso-carta | Fredoka | 160 | Bold | Símbolo del dorso de una carta |
| titulo-portada | Fredoka | 64 | Bold | FUNDO CHILE en el menú de inicio |
| titulo-marca | Fredoka | 32 | Bold | FUNDO CHILE en la barra de arriba |
| titulo-banda-carta | Fredoka | 32 | SemiBold | Banda de una carta de Fortuna o Cosas de Chile |
| titulo-ventana | Fredoka | 30 | SemiBold | Título de una ventana |
| titulo-subasta | Fredoka | 24 | SemiBold | Cabecera de la subasta |
| titulo-oferta | Fredoka | 22 | SemiBold | "X le ofrece a Y" en el panel |
| boton-grande | Fredoka | 28 | SemiBold | Botones del menú de inicio |
| boton | Fredoka | 20 | SemiBold | Tamaño por defecto de `UIKit.Button` |
| boton-panel | Fredoka | 18 | SemiBold | El más usado: botones del panel y ventanas |
| boton-chico | Fredoka | 16 | SemiBold | Botones dentro de una fila del panel |
| monto-carta | Nunito | 60 | Bold | Monto de una carta de cobro o pago |
| cartel-turno | Nunito | 46 | Regular | Cartel que cruza la pantalla al cambiar de turno |
| monto-subasta | Nunito | 40 | Bold | Oferta más alta en la subasta |
| ganador | Nunito | 38 | Regular | Cartel del ganador |
| plata | Nunito | 30 | Bold | Tu plata en la barra de arriba |
| cabecera-turno | Nunito | 24 | Regular | "¡Es tu turno!" en el panel |
| cuerpo | Nunito | 20 | Regular | Texto normal (por defecto de `UIKit.Label`) |
| cuerpo-panel | Nunito | 18 | Regular | El más usado: jugadores, ofertas, registro |
| detalle | Nunito | 17 | Regular | Líneas del registro y detalles |
| detalle-chico | Nunito | 16 | Regular | Notas pequeñas |
| pista-campo | Nunito | 20 | Italic | Texto de ayuda dentro de un campo vacío |
| credito-foto | Nunito | 13 | Regular | Crédito sobre la foto de una propiedad |

Para una pantalla nueva, usa uno de estos tamaños antes de inventar otro.

## Espacios

Separación entre elementos (`spacing` de `UIKit.VStack` y `HStack`): **4, 6, 8, 10, 12, 14, 16, 18 y 20**. Por defecto es 8, y lo más usado en el panel es 10.

Relleno interior (`pad`):

| Relleno | Dónde |
| --- | --- |
| 6 | Fila de un jugador |
| 10 | Registro, caja de una oferta |
| 12 | Panel de la derecha, barra de arriba |
| 14 | Notas, columnas del intercambio |
| 24 | Ventanas |
| 34 a 36 | Tarjeta del menú de inicio y de la sala |

## Formas

| Forma | Valor | En código | Dónde |
| --- | --- | --- | --- |
| Radio grande | 22 px | `UIKit.Round` | Paneles, ventanas, cartas, menú de inicio |
| Radio chico | 10 px | `UIKit.RoundSmall` | Botones, campos, notas, tarjetas, filas, barras |
| Círculo | 50 % | `UIKit.Circle` | Punto de color de cada jugador |

## Sombras y bordes

Las sombras son **duras y sin difuminar**: una copia negra corrida hacia abajo (componente `Shadow` de Unity).

| Sombra | Valor | Dónde |
| --- | --- | --- |
| Panel | negro al 25 %, 4 px abajo | `UIKit.Panel(..., shadow: true)`: ventanas, cartas, tarjetas |
| Botón | negro al 30 %, 3 px abajo | Solo botones rojo, azul y dorado. Los secundarios van planos. |
| Texto de cabecera | negro al 40 %, 1 px abajo y a la derecha | `UIKit.TextShadow`, en el nombre de una tarjeta de propiedad |

Solo los campos de texto llevan borde: 1 px de `Paleta.Linea`. Las demás superficies se separan por color, no por línea.

## Botones

Todos se hacen con `UIKit.Button(padre, texto, acción, estilo, tamaño)`, con letra Fredoka SemiBold y radio chico.

| Estilo | Fondo | Texto | Presionado | Para qué |
| --- | --- | --- | --- | --- |
| `Primary` | `Rojo` | blanco | `RojoOscuro` | La acción principal de la pantalla (una sola) |
| `Blue` | `Azul` | blanco | `AzulOscuro` | Segunda acción (Proponer intercambio, Enviar) |
| `Gold` | `Oro` | `Tinta` | `OroOscuro` | Jugar contra la máquina |
| `Secondary` | `Arena` | `Tinta` | `ArenaPresionada` | Cerrar, Cancelar, No comprar |
| `Danger` | `AvisoFondo` | `RojoOscuro` | `AvisoPresionado` | Rendirse |
| `Ghost` | transparente | `Tinta` | `Tinta` al 8 % | Acciones discretas |

Al pasar el mouse, el fondo se aclara un 12 % hacia blanco. Un botón desactivado queda al 40 %.

## Barras y selectores

Se usan en la ventana de Opciones (`UI/Opciones.cs`), que se abre con el botón Opciones del inicio, de la sala de espera y de la barra de la partida.

- **Barra de volumen** (`UIKit.Slider(padre, valor, alCambiar)`): riel `riel-barra` de 12 px con las puntas redondas, relleno `azul` y manija `azul` de 28 px con la sombra de los botones. Al pasar el mouse la manija se aclara y al arrastrarla pasa a `azul-oscuro`. A la derecha va el valor en Nunito Bold 18 (`80 %`).
- **Selector** (`UIKit.Selector(padre, anterior, siguiente)`): para elegir de una lista corta (modo de pantalla, resolución). Dos botones secundarios de 44 × 44 con `<` y `>`, y entre ellos el valor elegido en Nunito Bold 18 sobre una nota `papel`.
- Cada fila lleva el nombre a la izquierda en Nunito Bold 18 `apagado`, de 130 px de ancho, para que los controles queden alineados.
- Lo que cambia algo grande (la pantalla) espera a que se apriete **Aplicar** (`Primary`, desactivado mientras no haya cambios). El volumen cambia al tiro mientras se arrastra.

## Papel, casillas, íconos y cartas

- **Papel:** las superficies crema (ventanas, panel, cartas, tarjetas y notas) llevan un grano de papel muy suave. Se hacen con `UIKit.PaperPanel(padre, color, …)` en vez de `UIKit.Panel`. El grano se repite sin costuras y respeta las esquinas redondeadas. Los botones, las franjas de color y los dorsos van lisos.
- **Casillas:** todas del mismo `casilla`. El color de la zona va solo en la franja del borde de adentro y el tipo, en el ícono. Encima van, centrados: el nombre en Fredoka, el ícono y el precio en Nunito Bold `texto-precio`. Un nombre largo pasa a dos líneas y, si una palabra no cabe, se achica en vez de cortarse.
- **Íconos:** todos tienen la misma forma: un círculo del color de su tipo con el dibujo en blanco y el mismo grosor de trazo (`View/TileIcons.cs`). La misma imagen se usa en el tablero, en los mazos, en las cartas y en las tarjetas (`UIKit.Icon(padre, icono, tamaño)`). El blanco llega al menos a 3 : 1 contra cada círculo.

| Ícono | Color del círculo | Casillas |
| --- | --- | --- |
| ancla | `icono-ancla` | Puertos |
| ampolleta | `icono-ampolleta` | Compañía de Luz |
| gota | `icono-gota` | Agua Potable |
| auto | `icono-auto` | TAG Autopista |
| monedas | `icono-otro` | Contribuciones |
| pregunta | `rojo` | Fortuna |
| estrella | `azul` | Cosas de Chile |

- **Cartas de Fortuna y Cosas de Chile:** el dorso es del color del mazo, con un filete blanco y el ícono del mazo en un sello blanco, con el nombre debajo. El frente es de papel `crema`, con un filete fino del color del mazo (`UIKit.FrameLine`) y la franja de arriba con el ícono y el título. Los mazos del tablero llevan el mismo sello.
- **Tarjeta de propiedad:** arriba la franja de la zona con el tipo y el nombre, debajo la foto del lugar con esquinas redondeadas (o el ícono, si es un puerto o servicio sin foto), luego el arriendo y abajo el precio. Si está hipotecada, en vez del arriendo va la franja de vueltas. En la ventana de una casilla la tarjeta va sin foto, porque la foto grande ya está al lado.

## Fichas, casas y edificio

- **Fichas con modelo:** nueve fichas usan modelos 3D low-poly hechos por personas (Poly Pizza, CC0 o CC-BY), con sus propios colores, sobre la misma peana. Se leen con `View/ModelToken.cs`; los créditos van en `CREDITOS-MODELOS.md`. Un modelo nuevo tiene que ser low-poly, de colores planos y con licencia CC0 o CC-BY.
- **Fichas** (`View/TokenFactory.cs`): figuras de madera pintada, todas con las mismas reglas. Van sobre una peana del color del jugador, con el canto en dos escalones y un aro `ficha-aro`. La figura mide unos 0,6 de alto. Los colores son los `Ficha…` de la paleta y el acabado es mate: solo brillan el vidrio de la micro, el ají y la lava. Cada figura mira hacia -Z.
- **Casas** (`View/BuildingFactory.cs`): casita chilena de muros `verde-casas` (el mismo verde de "2 casas" en las tarjetas), techo de tejas `techo-casa`, puerta `puerta-casa`, una ventana iluminada `ventana-edificio` y chimenea `cornisa`. Van en fila sobre la franja de la zona, con la puerta hacia afuera del tablero.
- **Edificio:** bloque `edificio` de cuatro pisos, con zócalo y cornisa `cornisa`, ventanas iluminadas por los cuatro lados y la puerta abajo, al frente.
- Para revisarlas, la vitrina saca `03c-fichas-y-casas.png`: las 12 fichas, de 1 a 4 casas y el edificio, vistas de cerca y sin la interfaz.

## La marca

No hay un logo en archivo: la marca es la palabra **FUNDO CHILE** en Fredoka Bold, con FUNDO en `Azul` y CHILE en `Rojo`. Sobre un fondo oscuro van `Blanco` y `RojoClaro`. La bandera chilena del tablero usa `AzulBandera`, `BlancoBandera` y `Rojo`, con las proporciones oficiales.

## Todavía sin cubrir

- El paisaje 3D (cerros, árboles, nubes, mar) todavía no usa la paleta: sus colores están escritos en `View/WorldBuilder.cs`.
- Las alturas de línea dependen de cada fuente en TextMeshPro y no se fijan aquí.
