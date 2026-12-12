// Fotos de las fichas para la interfaz: arma cada ficha 3D lejos de la escena, la dibuja con una
// cámara aparte en una textura con fondo transparente y la guarda como sprite.
using System.Collections.Generic;
using UnityEngine;

namespace FundoChile.View
{
    public static class TokenIcons
    {
        const int Layer = 30;
        const int Size = 256;
        static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();
        static Transform stage;
        static Camera cam;

        public static Sprite Get(string tokenId)
        {
            if (string.IsNullOrEmpty(tokenId)) return null;
            if (cache.TryGetValue(tokenId, out var s) && s) return s;
            s = Render(tokenId);
            cache[tokenId] = s;
            return s;
        }

        static void Setup()
        {
            // muy arriba del paisaje, para que nada le haga sombra
            stage = new GameObject("estudio de fichas").transform;
            stage.position = new Vector3(0, 400, 0);
            var cgo = new GameObject("camara de fichas");
            cgo.transform.SetParent(stage, false);
            cam = cgo.AddComponent<Camera>();
            cam.enabled = false;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0, 0, 0, 0);
            cam.cullingMask = 1 << Layer;
            cam.fieldOfView = 28;
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 30;
            cam.allowHDR = false;
        }

        static Sprite Render(string tokenId)
        {
            if (!stage) Setup();
            var token = TokenFactory.Build(tokenId, new Color(0.93f, 0.89f, 0.8f), stage);
            SetLayer(token.transform, Layer);
            foreach (var c in token.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);

            var renderers = token.GetComponentsInChildren<Renderer>();
            var b = renderers[0].bounds;
            foreach (var r in renderers) b.Encapsulate(r.bounds);
            float radius = b.extents.magnitude;
            var dir = Quaternion.Euler(22, -28, 0) * Vector3.back;
            float dist = radius / Mathf.Sin(cam.fieldOfView * 0.5f * Mathf.Deg2Rad) * 0.98f;
            cam.transform.position = b.center + dir * dist;
            cam.transform.LookAt(b.center);

            var rt = RenderTexture.GetTemporary(Size, Size, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Default, 4);
            cam.targetTexture = rt;
            cam.Render();
            var prev = RenderTexture.active;
            RenderTexture.active = rt;
            var tex = new Texture2D(Size, Size, TextureFormat.RGBA32, false);
            tex.ReadPixels(new Rect(0, 0, Size, Size), 0, 0);
            tex.Apply();
            RenderTexture.active = prev;
            cam.targetTexture = null;
            RenderTexture.ReleaseTemporary(rt);
            Object.DestroyImmediate(token);
            tex.name = "ficha " + tokenId;
            return Sprite.Create(tex, new Rect(0, 0, Size, Size), new Vector2(0.5f, 0.5f), 100);
        }

        static void SetLayer(Transform t, int layer)
        {
            t.gameObject.layer = layer;
            foreach (Transform c in t) SetLayer(c, layer);
        }
    }
}
