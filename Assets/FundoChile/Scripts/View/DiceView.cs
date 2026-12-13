// Dados 3D: caen girando al centro del tablero y muestran el resultado de la jugada.
using TMPro;
using FundoChile.UI;
using UnityEngine;
using static FundoChile.View.Kit;

namespace FundoChile.View
{
    public class DiceView : MonoBehaviour
    {
        const float SIZE = 0.55f;
        readonly Transform[] dice = new Transform[2];
        readonly Quaternion[] targetRot = new Quaternion[2];
        readonly Vector3[] restPos = { new Vector3(-0.42f, SIZE / 2, 0), new Vector3(0.42f, SIZE / 2, 0.08f) };
        int shownRoll = -1;

        public void Build()
        {
            for (int k = 0; k < 2; k++)
            {
                var d = new GameObject("dado").transform;
                d.SetParent(transform, false);
                Box(d, Vector3.zero, Vector3.one * SIZE, Mat(Paleta.Dado, 0.6f));
                // aristas suaves
                foreach (var ax in new[] { Vector3.right, Vector3.up, Vector3.forward })
                    Box(d, Vector3.zero, Vector3.one * SIZE * 0.98f + ax * SIZE * 0.04f, Mat(Paleta.DadoBorde, 0.6f));
                AddPips(d);
                d.localPosition = restPos[k];
                d.gameObject.SetActive(false);
                dice[k] = d;
            }
        }

        // Caras: +Y=1, -Y=6, +Z=2, -Z=5, +X=3, -X=4.
        void AddPips(Transform d)
        {
            Face(d, Vector3.up, 1);
            Face(d, Vector3.down, 6);
            Face(d, Vector3.forward, 2);
            Face(d, Vector3.back, 5);
            Face(d, Vector3.right, 3);
            Face(d, Vector3.left, 4);
        }

        void Face(Transform d, Vector3 n, int v)
        {
            var pts = new System.Collections.Generic.List<Vector2>();
            float o = 0.25f;
            if (v == 1 || v == 3 || v == 5) pts.Add(Vector2.zero);
            if (v >= 2) { pts.Add(new Vector2(-o, -o)); pts.Add(new Vector2(o, o)); }
            if (v >= 4) { pts.Add(new Vector2(-o, o)); pts.Add(new Vector2(o, -o)); }
            if (v == 6) { pts.Add(new Vector2(-o, 0)); pts.Add(new Vector2(o, 0)); }
            var rot = Quaternion.FromToRotation(Vector3.up, n);
            var pip = v == 1 ? Mat(Paleta.Rojo, 0.5f) : Mat(Paleta.Azul, 0.5f);
            foreach (var p in pts)
            {
                var local = rot * new Vector3(p.x * SIZE, SIZE / 2 + 0.002f, p.y * SIZE);
                var c = Cyl(d, local, new Vector3(0.11f, 0.004f, 0.11f) * (v == 1 ? 1.5f : 1f), pip);
                c.transform.localRotation = rot;
            }
        }

        static Quaternion FaceUp(int v)
        {
            switch (v)
            {
                case 1: return Quaternion.identity;
                case 6: return Quaternion.Euler(180, 0, 0);
                case 2: return Quaternion.Euler(-90, 0, 0);
                case 5: return Quaternion.Euler(90, 0, 0);
                case 3: return Quaternion.Euler(0, 0, 90);
                default: return Quaternion.Euler(0, 0, -90);
            }
        }

        // ---------- tirada ----------
        const float DT = 1f / 120f;
        const float HOLD = 1.0f; // tiempo para leer el resultado antes de que avance la ficha
        readonly System.Collections.Generic.List<Vector3>[] paths = { new System.Collections.Generic.List<Vector3>(), new System.Collections.Generic.List<Vector3>() };
        readonly System.Collections.Generic.List<float>[] bounces = { new System.Collections.Generic.List<float>(), new System.Collections.Generic.List<float>() };
        readonly int[] nextBounce = new int[2];
        readonly Vector3[] spinAxis = new Vector3[2];
        readonly float[] spinTotal = new float[2];
        float rollStart = -10, rollLength = 1;
        TextMeshPro resultText, resultSub;
        float resultAt = -10;
        AudioSource audioSrc;
        AudioClip clack;

        // Momento (Time.time) en que termina la tirada más la pausa para leer los números.
        public float BusyUntil { get; private set; }
        public bool Rolling => Time.time < BusyUntil;
        public Vector3 Center => (dice[0].position + dice[1].position) * 0.5f;

        // partida nueva: olvida la tirada anterior y esconde dados y resultado
        public void ResetRoll()
        {
            shownRoll = -1;
            BusyUntil = 0;
            rollStart = -10;
            foreach (var d in dice) if (d) d.gameObject.SetActive(false);
            if (resultText != null)
            {
                resultText.gameObject.SetActive(false);
                resultSub.gameObject.SetActive(false);
            }
        }

        public void Show(int[] values, int rollId)
        {
            if (values == null || values.Length < 2)
            {
                foreach (var d in dice) d.gameObject.SetActive(false);
                return;
            }
            if (rollId == shownRoll) return;
            bool animate = shownRoll != -1;
            shownRoll = rollId;
            for (int k = 0; k < 2; k++)
            {
                dice[k].gameObject.SetActive(true);
                targetRot[k] = Quaternion.Euler(0, Random.Range(-25f, 25f), 0) * FaceUp(values[k]);
            }
            if (!animate)
            {
                for (int k = 0; k < 2; k++)
                {
                    dice[k].localRotation = targetRot[k];
                    dice[k].localPosition = restPos[k];
                }
                return;
            }
            rollLength = 0;
            for (int k = 0; k < 2; k++)
            {
                Simulate(k);
                rollLength = Mathf.Max(rollLength, paths[k].Count * DT);
                spinAxis[k] = Random.onUnitSphere;
                spinTotal[k] = Random.Range(900f, 1400f);
                nextBounce[k] = 0;
            }
            rollStart = Time.time;
            BusyUntil = rollStart + rollLength + HOLD;
            BoardView.Log($"dados lanzados {values[0]}+{values[1]}, quietos en {rollLength:0.00}s");
            ShowResult(values, false);
        }

        // Lanza el dado desde el borde del paño: vuela, rebota con cada vez menos fuerza y se desliza hasta parar.
        // Después se corre toda la trayectoria para que termine justo en su lugar de descanso.
        void Simulate(int k)
        {
            var path = paths[k];
            path.Clear();
            bounces[k].Clear();
            var p = new Vector3(Random.Range(-0.4f, 0.4f), 1.4f + Random.Range(0, 0.3f), 0);
            var v = new Vector3(Random.Range(-0.6f, 0.6f), 1.8f, Random.Range(3.4f, 4.0f));
            const float g = -16f;
            float floor = SIZE / 2;
            int rest = 0;
            for (int step = 0; step < 400; step++)
            {
                v.y += g * DT;
                p += v * DT;
                if (p.y < floor)
                {
                    p.y = floor;
                    if (Mathf.Abs(v.y) > 0.7f)
                    {
                        bounces[k].Add(path.Count * DT);
                        bounces[k].Add(Mathf.Abs(v.y));
                        v.y = -v.y * 0.42f;
                        v.x *= 0.65f;
                        v.z *= 0.65f;
                    }
                    else
                    {
                        v.y = 0;
                        v.x *= 0.9f; // roce al deslizarse
                        v.z *= 0.9f;
                    }
                }
                path.Add(p);
                if (p.y <= floor + 0.0001f && new Vector2(v.x, v.z).magnitude < 0.05f && ++rest > 6) break;
            }
            var shift = restPos[k] - path[path.Count - 1];
            shift.y = 0;
            for (int i = 0; i < path.Count; i++) path[i] += shift;
        }

        void ShowResult(int[] values, bool visible)
        {
            if (resultText == null)
            {
                resultText = Title3D(transform, "", new Vector3(0, 0.01f, -0.95f), 0.62f, Paleta.Azul);
                resultSub = Text3D(transform, "", new Vector3(0, 0.01f, -1.45f), 0.22f, Paleta.TierraTexto, TextAnchor.MiddleCenter, FontStyle.Bold);
            }
            int total = values[0] + values[1];
            resultText.text = total.ToString();
            resultSub.text = values[0] + " + " + values[1] + (values[0] == values[1] ? "  ¡dobles!" : "");
            resultText.color = values[0] == values[1] ? Paleta.Rojo : Paleta.Azul;
            resultText.gameObject.SetActive(visible);
            resultSub.gameObject.SetActive(visible);
        }

        void Update()
        {
            float e = Time.time - rollStart;
            if (e <= rollLength + 0.05f)
            {
                float u = Mathf.Clamp01(e / rollLength);
                for (int k = 0; k < 2; k++)
                {
                    var path = paths[k];
                    int idx = Mathf.Min(path.Count - 1, Mathf.FloorToInt(e / DT));
                    dice[k].localPosition = path[idx];
                    // gira rápido en el aire y se va frenando hasta quedar con la cara pedida hacia arriba
                    float mine = Mathf.Clamp01(e / (path.Count * DT));
                    float angle = spinTotal[k] * Mathf.Pow(1 - mine, 2.2f);
                    dice[k].localRotation = Quaternion.AngleAxis(angle, spinAxis[k]) * targetRot[k];
                    var b = bounces[k];
                    while (nextBounce[k] * 2 < b.Count && b[nextBounce[k] * 2] <= e)
                    {
                        Clack(Mathf.Clamp01(b[nextBounce[k] * 2 + 1] / 6f));
                        nextBounce[k]++;
                    }
                }
                if (u >= 1 && resultAt < rollStart)
                {
                    resultAt = Time.time;
                    BoardView.Log("dados quietos, resultado visible");
                    resultText.gameObject.SetActive(true);
                    resultSub.gameObject.SetActive(true);
                }
            }
            // el resultado aparece con un saltito y se va después de unos segundos
            if (resultText != null && resultText.gameObject.activeSelf && resultAt >= rollStart)
            {
                float r = Time.time - resultAt;
                float pop = r < 0.25f ? Mathf.Lerp(0.4f, 1.15f, r / 0.25f) : r < 0.4f ? Mathf.Lerp(1.15f, 1f, (r - 0.25f) / 0.15f) : 1f;
                resultText.transform.localScale = Vector3.one * pop;
                if (r > 3.2f)
                {
                    resultText.gameObject.SetActive(false);
                    resultSub.gameObject.SetActive(false);
                }
            }
        }

        // Golpe seco de dado contra la mesa, generado por código (ruido corto con un tono de madera).
        void Clack(float strength)
        {
            if (audioSrc == null)
            {
                audioSrc = gameObject.AddComponent<AudioSource>();
                audioSrc.playOnAwake = false;
                audioSrc.spatialBlend = 0;
                const int rate = 44100;
                int n = rate * 6 / 100;
                var data = new float[n];
                var rnd = new System.Random(7);
                for (int i = 0; i < n; i++)
                {
                    float t = i / (float)rate;
                    float env = Mathf.Exp(-t * 90);
                    data[i] = env * (0.55f * ((float)rnd.NextDouble() * 2 - 1) + 0.45f * Mathf.Sin(2 * Mathf.PI * 1250 * t) + 0.25f * Mathf.Sin(2 * Mathf.PI * 2700 * t));
                }
                clack = AudioClip.Create("dado", n, 1, rate, false);
                clack.SetData(data, 0);
            }
            audioSrc.pitch = Random.Range(0.9f, 1.15f);
            audioSrc.PlayOneShot(clack, 0.15f + 0.45f * strength);
        }
    }
}
