# Créditos de los modelos 3D de las fichas

Nueve fichas usan modelos 3D hechos por personas (no con IA), descargados de [Poly Pizza](https://poly.pizza). Los archivos `.glb` van sin cambios en `Assets/FundoChile/Resources/Fichas/` (con extensión `.bytes`) y el juego los lee al iniciar (`View/ModelToken.cs`): los centra sobre la peana, los escala y, en el caso del cóndor, cambia los colores.

| Ficha | Modelo | Autor | Licencia | Página |
| --- | --- | --- | --- | --- |
| Pingüino | Penguin | Poly by Google | [CC BY 3.0](https://creativecommons.org/licenses/by/3.0/) | https://poly.pizza/m/fBXvsC6pe_V |
| Llama | Llama | Quaternius | [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/) | https://poly.pizza/m/JxVJ9rfWGy |
| Ají | Chili Pepper | jeremy | [CC BY 3.0](https://creativecommons.org/licenses/by/3.0/) | https://poly.pizza/m/2x3UVYE7D-R |
| Micro | Bus | Poly by Google | [CC BY 3.0](https://creativecommons.org/licenses/by/3.0/) | https://poly.pizza/m/4CPpvEmrMoF |
| Caballo | Horse | Quaternius | [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/) | https://poly.pizza/m/qvTrSG9pZF |
| Velero | Sail Boat | Quaternius | [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/) | https://poly.pizza/m/BgSZXwmm7k |
| Guitarra | Acoustic guitar | jeremy | [CC BY 3.0](https://creativecommons.org/licenses/by/3.0/) | https://poly.pizza/m/afr6GCpce_I |
| Uva | Grapes | Poly by Google | [CC BY 3.0](https://creativecommons.org/licenses/by/3.0/) | https://poly.pizza/m/ek6Azqlrpv_ |
| Cóndor | Turkey vulture (repintado como cóndor) | Poly by Google | [CC BY 3.0](https://creativecommons.org/licenses/by/3.0/) | https://poly.pizza/m/fvAgunyr1kd |

El moái, la empanada y el volcán están armados por código en `View/TokenFactory.cs`.
