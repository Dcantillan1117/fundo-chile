# Fundo Chile: instrucciones para Claude

Juego de mesa para Windows en Unity 6 (6000.3.28f1). Todo (tablero, paisaje, interfaz) se arma por código al iniciar: no hay nada armado a mano en la escena. Cómo instalar, compilar y la estructura de carpetas están en `README.md`.

Responde en español.

## Estilo visual

Todo cambio visual sigue la guía de estilo:

@GUIA-DE-ESTILO.md

En resumen:
- Los colores salen de `Paleta` (`Assets/FundoChile/Scripts/UI/Paleta.cs`), nunca de un `#rrggbb` en el código.
- Las letras salen de `Fuentes`.
- Los botones, paneles y campos se hacen con `UIKit`.
- Si agregas o cambias un color, actualiza `Paleta.cs`, `GUIA-DE-ESTILO.md` y la página visual de la guía (si tienes acceso a ella; si no, avísale a quien la mantiene).
- Nada de imágenes hechas con IA: las fotos son reales y llevan su crédito en `CREDITOS-FOTOS.md`.

## Código

- Las reglas del juego (`Assets/FundoChile/Scripts/Core/`) no dependen de Unity y tienen pruebas en `EngineTests/`. Si tocas Core o `Net/Bots.cs`, córrelas con `dotnet run -c Release` dentro de `EngineTests/`.
- En código del editor de Unity usa `TryGetComponent` en vez de `GetComponent(...) ?? ...`: los objetos destruidos no son `null` para el operador `??`.
