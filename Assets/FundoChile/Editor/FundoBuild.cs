// Herramientas del editor: prepara el proyecto y compila el juego para Windows.
// Desde el editor: menú "Fundo Chile". Desde la consola:
//   Unity.exe -batchmode -quit -projectPath unity -executeMethod FundoChile.EditorTools.FundoBuild.BuildWindows
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace FundoChile.EditorTools
{
    public static class FundoBuild
    {
        const string ScenePath = "Assets/FundoChile/Scenes/Main.unity";

        [MenuItem("Fundo Chile/Preparar proyecto")]
        public static void Setup()
        {
            if (!File.Exists(ScenePath))
            {
                Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
                var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                var cam = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
                cam.tag = "MainCamera";
                cam.transform.position = new Vector3(0, 14, -12);
                cam.transform.rotation = Quaternion.Euler(52, 0, 0);
                EditorSceneManager.SaveScene(scene, ScenePath);
            }
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };

            PlayerSettings.companyName = "Fundo Chile";
            PlayerSettings.productName = "Fundo Chile";
            PlayerSettings.runInBackground = true;
            // parte sin bordes a la resolución del monitor; después manda lo que el jugador elija en Opciones (App/Ajustes.cs)
            PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
            PlayerSettings.defaultIsNativeResolution = true;
            PlayerSettings.defaultScreenWidth = 1600; // tamaño de la ventana si se elige En ventana sin resolución guardada
            PlayerSettings.defaultScreenHeight = 900;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.visibleInBackground = true;
            PlayerSettings.colorSpace = ColorSpace.Linear;
            AssetDatabase.SaveAssets();
            Debug.Log("Fundo Chile: proyecto listo.");
        }

        [MenuItem("Fundo Chile/Compilar para Windows")]
        public static void BuildWindows()
        {
            Setup();
            var outDir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Build", "Windows"));
            Directory.CreateDirectory(outDir);
            var opts = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = Path.Combine(outDir, "FundoChile.exe"),
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None,
            };
            var report = BuildPipeline.BuildPlayer(opts);
            Debug.Log("Fundo Chile: compilación " + report.summary.result + " en " + outDir);
            if (Application.isBatchMode && report.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded) EditorApplication.Exit(1);
        }
    }
}
