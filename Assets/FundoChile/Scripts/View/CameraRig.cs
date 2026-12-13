// Cámara orbital: clic derecho y arrastrar para girar, rueda para acercar, Espacio para volver a la vista inicial.
// En el menú gira lentamente alrededor del tablero.
using UnityEngine;
using UnityEngine.EventSystems;

namespace FundoChile.View
{
    public class CameraRig : MonoBehaviour
    {
        public Vector3 target = new Vector3(0, 0, 0.3f);
        public float yaw = 0, pitch = 54, distance = 17.5f;
        public bool idleOrbit = true;
        public float screenShift = 0.25f; // desplaza el tablero hacia la izquierda (el panel queda a la derecha)

        const float DefaultYaw = 0, DefaultPitch = 54, DefaultDistance = 17.5f;
        float curYaw, curPitch, curDist;
        Vector3 curTarget;

        // Si tiene valor, la cámara se acerca y sigue ese punto (la ficha que va avanzando).
        public Vector3? follow;
        Camera cam;

        void Awake()
        {
            cam = GetComponent<Camera>();
            curYaw = yaw; curPitch = pitch; curDist = distance;
            curTarget = target;
        }

        // Cámara de fondo: mira el horizonte (cielo, cordillera, volcán, lago) mientras la principal mira el tablero
        // desde arriba. La principal dibuja la mesa encima.
        Camera back;

        void Start()
        {
            if (!cam) return;
            var go = new GameObject("Camara paisaje");
            back = go.AddComponent<Camera>();
            back.depth = cam.depth - 1;
            back.clearFlags = CameraClearFlags.Skybox;
            back.cullingMask = 1 << WorldBuilder.LandscapeLayer;
            back.fieldOfView = 50;
            back.nearClipPlane = 0.5f;
            back.farClipPlane = 600;
            back.allowHDR = cam.allowHDR;
            back.allowMSAA = cam.allowMSAA;
            cam.clearFlags = CameraClearFlags.Depth;
            cam.cullingMask = ~(1 << WorldBuilder.LandscapeLayer);
        }

        public void ResetView()
        {
            yaw = Nearest(SideYaw(side)); pitch = DefaultPitch; distance = DefaultDistance;
        }

        // Lado del tablero desde donde se mira: 0 = sur (carril de la Salida), 1 = poniente,
        // 2 = norte, 3 = oriente. La partida siempre parte mirando desde el sur; cuando la ficha
        // dobla una esquina la cámara gira al lado nuevo, siempre por el camino corto.
        int side;
        public int Side => side;

        public void FaceSide(int newSide)
        {
            side = ((newSide % 4) + 4) % 4;
            yaw = Nearest(SideYaw(side));
        }

        static float SideYaw(int s) => DefaultYaw + s * 90f;

        // el mismo ángulo, pero el más cercano al giro actual (para no dar la vuelta larga)
        float Nearest(float angle) => yaw + Mathf.DeltaAngle(yaw, angle);
        bool wasIdle = true;

        // Entrada tras la presentación: la cámara parte arriba mirando el horizonte (cielo y cordillera)
        // y baja inclinándose hasta la vista del menú. HoldIntro la deja quieta arriba mientras
        // se ve la presentación; PlayIntro arranca la bajada.
        const float IntroPitch = 6, IntroDist = 34, IntroLift = 15, IntroYaw = -40;
        float introT = -1, introDur = 1;
        bool introHold;

        public void HoldIntro() { introHold = true; introT = -1; }
        public void PlayIntro(float seconds) { introHold = false; introDur = Mathf.Max(0.1f, seconds); introT = 0; }

        public void TopView()
        {
            yaw = Nearest(SideYaw(side)); pitch = 88; distance = 16.5f;
        }

        void LateUpdate()
        {
            bool overUI = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
            if (wasIdle && !idleOrbit)
            {
                // empieza (o se retoma) la partida: vista inicial desde el sur
                side = 0;
                ResetView();
            }
            wasIdle = idleOrbit;
            if (idleOrbit)
            {
                yaw += Time.deltaTime * 4f;
                pitch = 38;
                distance = 22;
            }
            else
            {
                if (Input.GetMouseButton(1))
                {
                    yaw += Input.GetAxis("Mouse X") * 4f;
                    pitch = Mathf.Clamp(pitch - Input.GetAxis("Mouse Y") * 3f, 20, 89);
                }
                if (!overUI)
                {
                    float wheel = Input.mouseScrollDelta.y;
                    if (Mathf.Abs(wheel) > 0.01f) distance = Mathf.Clamp(distance * (1 - wheel * 0.1f), 8, 32);
                }
                if (Input.GetKey(KeyCode.Q)) yaw += 60 * Time.deltaTime;
                if (Input.GetKey(KeyCode.E)) yaw -= 60 * Time.deltaTime;
                if (Input.GetKeyDown(KeyCode.Space) && !TypingInUI()) ResetView();
            }
            bool following = follow.HasValue && !idleOrbit;
            var wantTarget = following ? new Vector3(follow.Value.x, 0, follow.Value.z) : target;
            float wantDist = following ? Mathf.Min(distance, 9.5f) : distance;
            float wantPitch = following ? Mathf.Min(pitch, 47f) : pitch;
            float k = 1 - Mathf.Exp(-Time.deltaTime * 6);
            float kf = 1 - Mathf.Exp(-Time.deltaTime * 3.2f); // acercarse y volver es más suave
            curYaw = Mathf.LerpAngle(curYaw, yaw, k);
            curPitch = Mathf.Lerp(curPitch, wantPitch, following || Mathf.Abs(curPitch - pitch) > 0.5f ? kf : k);
            curDist = Mathf.Lerp(curDist, wantDist, following || Mathf.Abs(curDist - distance) > 0.3f ? kf : k);
            curTarget = Vector3.Lerp(curTarget, wantTarget, kf);

            // pose final de este cuadro (la entrada la mezcla con la pose de arriba)
            float pYaw = curYaw, pPitch = curPitch, pDist = curDist;
            Vector3 pTarget = curTarget;
            if (introHold || introT >= 0)
            {
                float e = 0;
                if (!introHold)
                {
                    introT += Time.unscaledDeltaTime;
                    float x = Mathf.Clamp01(introT / introDur);
                    e = x * x * x * (x * (x * 6 - 15) + 10); // arranca y frena suave
                    if (x >= 1) introT = -1;
                }
                pYaw = Mathf.LerpAngle(curYaw + IntroYaw, curYaw, e);
                pPitch = Mathf.Lerp(IntroPitch, curPitch, e);
                pDist = Mathf.Lerp(IntroDist, curDist, e);
                pTarget = curTarget + Vector3.up * Mathf.Lerp(IntroLift, 0, e);
            }

            var rot = Quaternion.Euler(pPitch, pYaw, 0);
            transform.position = pTarget + rot * new Vector3(0, 0, -pDist);
            transform.rotation = rot;
            if (cam)
            {
                // corre la imagen para que el tablero quede centrado en el espacio libre a la izquierda del panel
                cam.usePhysicalProperties = false;
                var m = cam.projectionMatrix;
                cam.ResetProjectionMatrix();
                m = cam.projectionMatrix;
                m.m02 = idleOrbit ? 0 : screenShift;
                cam.projectionMatrix = m;
            }
            if (back)
            {
                // sigue el giro de la cámara principal y baja la mirada al horizonte
                float look = Mathf.Lerp(3, 26, Mathf.InverseLerp(20, 89, pPitch));
                float d = 30 + pDist * 0.6f;
                var by = Quaternion.Euler(0, pYaw, 0);
                back.transform.position = pTarget + by * new Vector3(0, 6.5f, -d);
                back.transform.rotation = Quaternion.Euler(look, pYaw, 0);
                back.ResetProjectionMatrix();
                var bm = back.projectionMatrix;
                bm.m02 = idleOrbit ? 0 : screenShift;
                back.projectionMatrix = bm;
            }
        }

        static bool TypingInUI()
        {
            var es = EventSystem.current;
            return es != null && es.currentSelectedGameObject != null && es.currentSelectedGameObject.GetComponent<TMPro.TMP_InputField>() != null;
        }
    }
}
