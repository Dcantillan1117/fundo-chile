# Fuentes del juego

Van dentro del juego para que se vean igual en todos los PC, aunque no estén instaladas.

| Uso | Fuente | Archivos |
|---|---|---|
| Presentación (Osito & Seon) | Cormorant Garamond | SemiBold (nombre), Regular (PRODUCTION), Italic (A y &) |
| Títulos (FUNDO CHILE, botones, nombres de cartas) | Fredoka | Medium, SemiBold, Bold |
| Textos (descripciones, precios, chat, registro) | Nunito | Regular, SemiBold, Bold, Italic |

Todas son de [Google Fonts](https://github.com/google/fonts) con licencia SIL Open Font License 1.1
(cada carpeta tiene su `OFL.txt`): se pueden usar, incluir y vender con el juego, siempre que la
licencia vaya junto a los archivos y que las fuentes no se vendan por separado.

## TextMeshPro

`Assets/FundoChile/Resources/Fonts & Materials/` tiene las versiones SDF (nítidas a cualquier tamaño)
de los grosores que usa el juego, con un atlas fijo que trae todo el español. Están en esa carpeta para
que el juego las cargue por nombre (`UI/Fuentes.cs`) y para que sirvan las etiquetas
`<font="Nunito-Bold SDF">` dentro de un texto. Para regenerarlas (por ejemplo si se cambia una fuente o se agrega
un grosor en `Editor/FundoFonts.cs`): menú **Fundo Chile → Crear fuentes TMP**. Al regenerar se
actualizan los mismos archivos, así que las referencias no se rompen.

Los recursos esenciales de TextMeshPro (shaders y configuración) están en `Assets/TextMesh Pro`.

## Origen

Google Fonts las publica como fuentes variables; estos archivos son grosores fijos generados de esas
fuentes con fontTools (`instantiateVariableFont`), porque Unity solo toma el grosor por defecto de una
fuente variable.
