// Foto de las 12 fichas sin abrir el juego ni ninguna ventana: arma cada ficha en una escena vacía,
// la fotografía de frente y en tres cuartos, y guarda una sola imagen con todas.
//   Unity.exe -batchmode -quit -projectPath . -executeMethod FundoChile.EditorTools.FichasFoto.Sacar -fcfoto <archivo.png>
// (sin -nographics: Unity necesita la tarjeta de video para dibujar, pero en batchmode no muestra nada)
using System;
using FundoChile.Core;
using FundoChile.UI;
using FundoChile.View;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace FundoChile.EditorTools
{
    public static class FichasFoto
    {
        public static void Sacar()
        {
            var args = Environment.GetCommandLineArgs();
            int k = Array.IndexOf(args, "-fcfoto");
            string path = k >= 0 && k + 1 < args.Length ? args[k + 1] : "fichas.png";

            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var sun = new GameObject("sol").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 1.15f;
            sun.transform.rotation = Quaternion.Euler(45, -30, 0);
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.55f, 0.55f, 0.6f);

            var cam = new GameObject("camara").AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Paleta.Crema;
            cam.fieldOfView = 30;
            const int S = 320;
            var rt = new RenderTexture(S, S, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            cam.targetTexture = rt;

            int n = BoardData.TOKEN_LIST.Length;
            var sheet = new Texture2D(S * 6, S * 4, TextureFormat.RGB24, false);
            var read = new Texture2D(S, S, TextureFormat.RGB24, false);
            for (int i = 0; i < n; i++)
            {
                var token = TokenFactory.Build(BoardData.TOKEN_LIST[i].Id, Paleta.Rojo, null);
                for (int view = 0; view < 2; view++)
                {
                    // de frente (las fichas miran hacia -Z) y en tres cuartos desde arriba
                    var rot = view == 0 ? Quaternion.Euler(12, 0, 0) : Quaternion.Euler(30, -40, 0);
                    cam.transform.rotation = rot;
                    cam.transform.position = new Vector3(0, 0.36f, 0) + rot * new Vector3(0, 0, -2.3f);
                    cam.Render();
                    RenderTexture.active = rt;
                    read.ReadPixels(new Rect(0, 0, S, S), 0, 0);
                    read.Apply();
                    int col = i % 6, row = (i / 6) * 2 + view;
                    sheet.SetPixels(col * S, (3 - row) * S, S, S, read.GetPixels());
                }
                UnityEngine.Object.DestroyImmediate(token);
            }
            RenderTexture.active = null;
            System.IO.File.WriteAllBytes(path, sheet.EncodeToPNG());
            Debug.Log("Fichas: foto guardada en " + path);
        }
    }
}
