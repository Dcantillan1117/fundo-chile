// La paleta del juego, en un solo lugar. Cada color tiene un nombre que dice para qué se usa.
// Para cambiar un color se cambia aquí y cambia en todo el juego. La guía de estilo muestra estos mismos
// colores con su uso; si agregas o cambias uno, actualiza también la guía.
// Colores de zonas y jugadores: están en Core/BoardData.cs porque también los usa el servidor.
// Para un color dentro de un texto: $"<color={Paleta.Html(Paleta.Azul)}>FUNDO</color>"
using UnityEngine;

namespace FundoChile.UI
{
    public static class Paleta
    {
        // ---- Chile: rojo, azul y blanco de la bandera ----
        /// <summary>Rojo de la bandera. Botón principal, la palabra CHILE, Fortuna, SALIDA, el 1 de los dados y los dobles.</summary>
        public static readonly Color Rojo = H("#d52b1e");
        /// <summary>Botón rojo presionado, textos de error, cabecera de subasta, canto del mazo de Fortuna.</summary>
        public static readonly Color RojoOscuro = H("#a81f15");
        /// <summary>Franja de vueltas de una hipoteca y alero del edificio.</summary>
        public static readonly Color RojoProfundo = H("#7a1a14");
        /// <summary>La palabra CHILE sobre la barra oscura de arriba (el rojo normal no se lee ahí).</summary>
        public static readonly Color RojoClaro = H("#ff6b5e");
        /// <summary>Azul de la marca. Palabra FUNDO, Cosas de Chile, botón azul, "(tú)", turnos en el registro, puntos de los dados.</summary>
        public static readonly Color Azul = H("#163f80");
        /// <summary>Botón azul presionado y canto del mazo de Cosas de Chile.</summary>
        public static readonly Color AzulOscuro = H("#0b2a5b");
        /// <summary>Cuadro azul de la bandera del tablero.</summary>
        public static readonly Color AzulBandera = H("#1e40a8");
        /// <summary>Franja blanca de la bandera del tablero.</summary>
        public static readonly Color BlancoBandera = H("#f7f7f7");

        // ---- Fundo: dorados, cremas y tierra ----
        /// <summary>Dorado del fundo. Botón dorado (jugar contra la máquina), borde de la tarjeta elegida, quitasol.</summary>
        public static readonly Color Oro = H("#e8a317");
        /// <summary>Botón dorado presionado.</summary>
        public static readonly Color OroOscuro = H("#c58a10");
        /// <summary>Marcas cálidas en texto: "(anfitrión)", "tarjeta" para salir del calabozo.</summary>
        public static readonly Color OroTostado = H("#b7791f");
        /// <summary>Fondo de ventanas, paneles, cartas y tarjetas de propiedad.</summary>
        public static readonly Color Crema = H("#fffdf6");
        /// <summary>Fondo de las notas dentro del panel ("Tira los dados…").</summary>
        public static readonly Color Papel = H("#f6efdc");
        /// <summary>Botón secundario (Cerrar, Cancelar, No comprar).</summary>
        public static readonly Color Arena = H("#f3ecd9");
        /// <summary>Botón secundario presionado.</summary>
        public static readonly Color ArenaPresionada = H("#e6dcc2");
        /// <summary>Fondo de las barras de tiempo (fin de turno, subasta).</summary>
        public static readonly Color BarraFondo = H("#ece3cc");
        /// <summary>Bordes finos de campos y tarjetas.</summary>
        public static readonly Color Linea = H("#e3dac3");
        /// <summary>Jugador de turno en el panel y tarjeta elegida en un intercambio.</summary>
        public static readonly Color Seleccion = H("#fff1c4");
        /// <summary>Caja del turno cuando es el tuyo.</summary>
        public static readonly Color TurnoFondo = H("#fff6d8");
        /// <summary>Cartel del ganador.</summary>
        public static readonly Color GanadorFondo = H("#fff3c9");
        /// <summary>Textos secundarios sobre el tablero (subtítulo del centro, suma de los dados).</summary>
        public static readonly Color TierraTexto = H("#6b5e45");

        // ---- Texto ----
        /// <summary>Texto principal sobre fondos claros, nombres de casillas, marco de las fotos.</summary>
        public static readonly Color Tinta = H("#1d2433");
        /// <summary>Texto sobre la barra oscura (FUNDO, la plata) y tela de la banderita del dueño, que se tiñe con su color.</summary>
        public static readonly Color Blanco = H("#ffffff");
        /// <summary>Texto secundario: descripciones, pistas de campos, "(máquina)", "Entrega:".</summary>
        public static readonly Color Apagado = H("#6b7280");
        /// <summary>Arriendo dentro de una tarjeta de propiedad.</summary>
        public static readonly Color TextoTarjeta = H("#374151");
        /// <summary>Precio impreso en las casillas del tablero.</summary>
        public static readonly Color TextoPrecio = H("#3b4252");

        // ---- Estados y avisos ----
        /// <summary>Éxito y confirmación.</summary>
        public static readonly Color Verde = H("#1f9d55");
        /// <summary>Casas: el texto "2 casas" y las casitas del tablero.</summary>
        public static readonly Color VerdeCasas = H("#2f9e57");
        /// <summary>Carta de cobro de arriendo.</summary>
        public static readonly Color VerdeArriendo = H("#2f7d3a");
        /// <summary>Fondo de avisos de deuda y del botón Rendirse.</summary>
        public static readonly Color AvisoFondo = H("#fde8e6");
        /// <summary>Botón Rendirse presionado.</summary>
        public static readonly Color AvisoPresionado = H("#f8cfca");
        /// <summary>Fondo de un campo con error (nombre o código).</summary>
        public static readonly Color ErrorCampo = H("#fff1ef");
        /// <summary>Nota azul de la ronda de negocios.</summary>
        public static readonly Color InfoFondo = H("#e8f0ff");
        /// <summary>Plata en negativo sobre la barra oscura.</summary>
        public static readonly Color Deuda = H("#ff8a80");

        // ---- Tablero 3D ----
        /// <summary>Base de madera bajo el tablero.</summary>
        public static readonly Color MesaMadera = H("#5a3a22");
        /// <summary>Marco azul oscuro del tablero.</summary>
        public static readonly Color MarcoTablero = H("#24324a");
        /// <summary>Paño del centro del tablero.</summary>
        public static readonly Color Pano = H("#efe4c8");
        /// <summary>Casilla común (las de propiedad se tiñen un poco con el color de su zona).</summary>
        public static readonly Color Casilla = H("#f7f1de");
        /// <summary>Casilla de Fortuna.</summary>
        public static readonly Color CasillaFortuna = H("#fbe4df");
        /// <summary>Casilla de Cosas de Chile.</summary>
        public static readonly Color CasillaCosas = H("#e1e8f6");
        /// <summary>Casilla de puerto.</summary>
        public static readonly Color CasillaPuerto = H("#dfeaf2");
        /// <summary>Cartas apiladas en los mazos.</summary>
        public static readonly Color CartaMazo = H("#fbf7ec");
        /// <summary>Cabecera de la tarjeta de un puerto.</summary>
        public static readonly Color PuertoTarjeta = H("#1e3a5f");
        /// <summary>Cabecera de la tarjeta de un servicio.</summary>
        public static readonly Color ServicioTarjeta = H("#4b5563");
        /// <summary>HIPOTECADA impreso sobre una casilla del tablero.</summary>
        public static readonly Color SelloHipoteca = H("#c0231a");
        /// <summary>Piso de la celda del calabozo.</summary>
        public static readonly Color CeldaCalabozo = H("#f0a35e");
        /// <summary>Barrotes del calabozo.</summary>
        public static readonly Color Barrotes = H("#3a3f47");
        /// <summary>Texto FERIADO LARGO.</summary>
        public static readonly Color Feriado = H("#1f6f50");
        /// <summary>Texto CONTROL DE CARABINEROS.</summary>
        public static readonly Color Carabineros = H("#14532d");
        /// <summary>Palo del quitasol del feriado.</summary>
        public static readonly Color QuitasolPalo = H("#f5f5f5");
        /// <summary>Toalla de playa del feriado.</summary>
        public static readonly Color Toalla = H("#2aa1b8");
        /// <summary>Conos del control de carabineros.</summary>
        public static readonly Color Cono = H("#f97316");
        /// <summary>Base de los conos.</summary>
        public static readonly Color ConoBase = H("#1f2937");
        /// <summary>Asta de la banderita del dueño.</summary>
        public static readonly Color Asta = H("#d8d8d8");
        /// <summary>Edificio del tablero y el texto "Edificio" en las tarjetas.</summary>
        public static readonly Color Edificio = H("#c0392b");
        /// <summary>Ventanas iluminadas del edificio.</summary>
        public static readonly Color VentanaEdificio = H("#ffe9a8");
        /// <summary>Techo de las casas.</summary>
        public static readonly Color TechoCasa = H("#b3261e");
        /// <summary>Cara de los dados.</summary>
        public static readonly Color Dado = H("#fdfdf8");
        /// <summary>Cantos de los dados.</summary>
        public static readonly Color DadoBorde = H("#f1efe6");

        // ---- Íconos de las casillas ----
        /// <summary>Ancla de los puertos.</summary>
        public static readonly Color IconoAncla = H("#1e4f86");
        /// <summary>Ampolleta de la compañía de luz.</summary>
        public static readonly Color IconoAmpolleta = H("#d38b00");
        /// <summary>Gota del agua potable.</summary>
        public static readonly Color IconoGota = H("#2a86d1");
        /// <summary>Auto de las autopistas.</summary>
        public static readonly Color IconoAuto = H("#5b4a8a");
        /// <summary>Íconos sin color propio (impuestos).</summary>
        public static readonly Color IconoOtro = H("#8a5a12");

        // ---- Presentación Osito & Seon ----
        /// <summary>Fondo casi negro de la presentación Osito & Seon.</summary>
        public static readonly Color IntroFondo = H("#050608");
        /// <summary>El &, la línea y las motas doradas de la presentación.</summary>
        public static readonly Color IntroOro = H("#c9a14a");
        /// <summary>Letras OSITO y SEON.</summary>
        public static readonly Color IntroPapel = H("#ece6da");

        // "#rrggbb" de un color, para las etiquetas <color=...> de los textos
        public static string Html(Color c) => "#" + ColorUtility.ToHtmlStringRGB(c).ToLowerInvariant();

        static Color H(string hex)
        {
            ColorUtility.TryParseHtmlString(hex, out var c);
            return c;
        }
    }
}
