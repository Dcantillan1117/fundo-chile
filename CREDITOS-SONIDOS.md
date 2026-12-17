# Créditos de los sonidos y la música

Los sonidos están en `Assets/FundoChile/Resources/Sonidos/` y la música en `Assets/FundoChile/Resources/Musica/`. El volumen de cada grupo se ajusta en Opciones (Sonidos y Música).

| Archivo | Qué es | Origen | Notas |
| --- | --- | --- | --- |
| `Sonidos/dados.wav` | Dos dados rebotando sobre un paño | Efecto de sonido generado con [ElevenLabs](https://elevenlabs.io) | Recortado a 0,9 s desde el primer golpe y normalizado. Suena una vez por tirada (`View/DiceView.cs`). |
| `Sonidos/oferta.wav` | Campanita de dos notas cuando llega una oferta | Generado por código: `herramientas/campana-oferta.py` | |
| `Musica/menu.wav` | Tema de "El Tiempo" de Megavisión (1998), versión extendida | Música de Megavisión, sacada de YouTube | Solo para jugar entre amigos: el juego no se publica ni se vende. En mono y cortado en el final del loop (122,4 s). Desde los 50 s se repite idéntico cada 69,40265 s; el loop sin corte está en `App/MusicaMenu.cs`. |

Si algún día el juego se publica, hay que cambiar la música del menú por una con licencia libre y revisar las condiciones del plan de ElevenLabs con que se hizo el sonido de los dados.