// Dados 3D: caen girando al centro del tablero y muestran el resultado de la jugada.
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
        float t = 1;
        Vector3[] spin = new Vector3[2];

        public void Build()
        {
            for (int k = 0; k < 2; k++)
            {
                var d = new GameObject("dado").transform;
                d.SetParent(transform, false);
                Box(d, Vector3.zero, Vector3.one * SIZE, Mat("#fdfdf8", 0.6f));
                // aristas suaves
                foreach (var ax in new[] { Vector3.right, Vector3.up, Vector3.forward })
                    Box(d, Vector3.zero, Vector3.one * SIZE * 0.98f + ax * SIZE * 0.04f, Mat("#f1efe6", 0.6f));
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
            var pip = v == 1 ? Mat("#d52b1e", 0.5f) : Mat("#163f80", 0.5f);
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
                spin[k] = new Vector3(Random.Range(500f, 900f), Random.Range(-400f, 400f), Random.Range(500f, 900f));
            }
            t = animate ? 0 : 1;
            if (!animate)
                for (int k = 0; k < 2; k++)
                {
                    dice[k].localRotation = targetRot[k];
                    dice[k].localPosition = restPos[k];
                }
        }

        void Update()
        {
            if (t >= 1) return;
            t = Mathf.Min(1, t + Time.deltaTime / 0.75f);
            for (int k = 0; k < 2; k++)
            {
                var d = dice[k];
                float e = 1 - Mathf.Pow(1 - t, 3);
                var start = restPos[k] + new Vector3(k == 0 ? -1.3f : 1.3f, 2.2f, -1.2f);
                var p = Vector3.Lerp(start, restPos[k], e);
                p.y += Mathf.Abs(Mathf.Sin(t * Mathf.PI * 2.2f)) * (1 - t) * 0.6f;
                d.localPosition = p;
                var spun = Quaternion.Euler(spin[k] * (1 - e));
                d.localRotation = spun * targetRot[k];
            }
        }
    }
}
