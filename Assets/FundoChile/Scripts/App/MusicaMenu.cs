// Música de fondo del menú (inicio y sala de espera), en loop sin corte.
// El archivo va en Resources/Musica/menu (.ogg, .wav o .mp3). Si no está, no suena nada.
//
// Cómo se evita el corte al volver a empezar: hay dos reproductores. Un poco antes de que termine la vuelta
// (LOOP_FIN), el segundo parte desde LOOP_INICIO y durante CRUCE segundos uno baja mientras el otro sube. Los
// puntos se eligen donde la música se repite idéntica, así el cruce mezcla la canción consigo misma y no se nota.
// Los dos se programan con el reloj de audio (AudioSettings.dspTime): el empalme cae en la muestra exacta
// aunque el juego vaya lento.
using UnityEngine;

namespace FundoChile.App
{
    public class MusicaMenu : MonoBehaviour
    {
        // Puntos del loop, en segundos. Para que no se note, la música en LOOP_INICIO tiene que ser la misma que
        // en LOOP_FIN - CRUCE: así el cruce mezcla la canción consigo misma. LOOP_FIN = 0 usa el final del archivo.
        // menu.wav es el tema de El Tiempo de Mega (1998), versión extendida, en mono y cortado en LOOP_FIN.
        // Desde los 50 s se repite idéntico cada 69,40265 s (3.060.657 muestras a 44.100 Hz): el loop va de 50 s
        // a 50 + 69,40265 + CRUCE. La primera vez suena desde el comienzo, con la entrada.
        const float LOOP_INICIO = 50f, LOOP_FIN = 122.40265f;
        const float CRUCE = 3f;      // segundos que dura el cruce entre una vuelta y la siguiente
        const float VOLUMEN = 0.4f;  // volumen base (el archivo viene muy fuerte), que después se multiplica por el de Opciones
        const float FUNDIDO = 1.5f;  // segundos para aparecer al llegar al menú y para irse al empezar la partida

        class Voz
        {
            public AudioSource src;
            public double inicio;   // momento (reloj de audio) en que parte
            public float desde;     // segundo del archivo desde el que parte
            public bool primera;    // la primera vuelta parte desde el comienzo, sin subir de a poco
        }

        readonly Voz[] voces = { new Voz(), new Voz() };
        int actual;
        bool sonando, siguienteLista;
        float fundido;
        AudioClip clip;
        float inicioLoop, finLoop;

        // Lo pide la pantalla: true en el inicio y la sala de espera, false en la partida.
        public bool EnMenu { get; set; } = true;

        void Start()
        {
            clip = Resources.Load<AudioClip>("Musica/menu");
            if (clip == null) { Debug.Log("[fundo] sin música de menú (falta Resources/Musica/menu)"); enabled = false; return; }
            clip.LoadAudioData(); // que esté lista antes de programarla: si parte tarde, los empalmes quedarían corridos
            finLoop = LOOP_FIN > 0 ? Mathf.Min(LOOP_FIN, clip.length) : clip.length;
            inicioLoop = Mathf.Clamp(LOOP_INICIO, 0, Mathf.Max(0, finLoop - 2 * CRUCE));
            foreach (var v in voces)
            {
                v.src = gameObject.AddComponent<AudioSource>();
                v.src.clip = clip;
                v.src.playOnAwake = false;
                v.src.loop = false;
                v.src.spatialBlend = 0;
                v.src.volume = 0;
            }
        }

        void Update()
        {
            bool quiere = EnMenu && !FundoChile.UI.Intro.Playing;
            fundido = Mathf.MoveTowards(fundido, quiere ? 1 : 0, Time.unscaledDeltaTime / FUNDIDO);
            if (quiere && !sonando && clip.loadState == AudioDataLoadState.Loaded) Empezar();
            if (!sonando) return;
            if (!quiere && fundido <= 0) { Parar(); return; }

            double ahora = AudioSettings.dspTime;
            var v = voces[actual];
            double finVuelta = v.inicio + (finLoop - v.desde);
            double siguiente = finVuelta - CRUCE;
            // la siguiente vuelta se deja programada con un segundo de anticipación
            if (!siguienteLista && ahora > siguiente - 1.0)
            {
                var o = voces[1 - actual];
                o.src.Stop();
                o.src.time = inicioLoop;
                o.src.PlayScheduled(siguiente);
                o.inicio = siguiente;
                o.desde = inicioLoop;
                o.primera = false;
                v.src.SetScheduledEndTime(finVuelta);
                siguienteLista = true;
                FundoChile.View.BoardView.Log($"música: la próxima vuelta parte en {siguiente - ahora:0.00}s desde {inicioLoop:0.0}s");
            }
            if (siguienteLista && ahora >= siguiente)
            {
                actual = 1 - actual;
                siguienteLista = false;
            }

            float vol = fundido * VOLUMEN * Ajustes.Musica;
            foreach (var x in voces) x.src.volume = Ganancia(x, ahora) * vol;
        }

        // Sube durante el primer CRUCE de la vuelta y baja durante el último, en línea recta: como las dos copias
        // son la misma música, una baja lo que la otra sube y la suma queda siempre al mismo volumen.
        // (Con una curva de igual potencia, pensada para mezclar músicas distintas, sonaría 3 dB más fuerte al medio.)
        float Ganancia(Voz x, double ahora)
        {
            float pos = x.desde + (float)(ahora - x.inicio);
            if (pos < x.desde || pos > finLoop) return 0;
            float sube = x.primera ? 1 : Mathf.Clamp01((pos - x.desde) / CRUCE);
            float baja = 1 - Mathf.Clamp01((pos - (finLoop - CRUCE)) / CRUCE);
            return sube * baja;
        }

        void Empezar()
        {
            double t = AudioSettings.dspTime + 0.05;
            var v = voces[0];
            v.src.Stop();
            v.src.time = 0;
            v.src.PlayScheduled(t);
            v.inicio = t;
            v.desde = 0;
            v.primera = true;
            voces[1].src.Stop();
            actual = 0;
            siguienteLista = false;
            sonando = true;
        }

        void Parar()
        {
            foreach (var x in voces) x.src.Stop();
            sonando = false;
            siguienteLista = false;
        }
    }
}
