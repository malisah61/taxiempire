using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public static class TaxiProject
{
    const string Root = "Assets/GeneratedTaxi";
    const string Main = Root + "/Main.unity";

    [InitializeOnLoadMethod]
    static void FirstImport()
    {
        if (!Application.isBatchMode && !File.Exists(Main))
            EditorApplication.delayCall += Generate;
    }

    [MenuItem("Taxi Empire/Generate")]
    public static void Generate()
    {
        if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        if (!AssetDatabase.IsValidFolder(Root)) AssetDatabase.CreateFolder("Assets", "GeneratedTaxi");
        var renderer = Asset<UniversalRendererData>("Renderer", () => ScriptableObject.CreateInstance<UniversalRendererData>());
        var pipeline = Asset("Pipeline", () => UniversalRenderPipelineAsset.Create(renderer));
        GraphicsSettings.defaultRenderPipeline = pipeline;
        int quality = QualitySettings.GetQualityLevel();
        for (int i = 0; i < QualitySettings.names.Length; i++)
        {
            QualitySettings.SetQualityLevel(i, false);
            QualitySettings.renderPipeline = pipeline;
        }
        QualitySettings.SetQualityLevel(quality, false);

        PlayerSettings.companyName = "Mehmet Ali Şahin";
        PlayerSettings.productName = "Taxi Empire";
        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.mehmetalisahin.taxiempire");
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var camera = new GameObject("City Camera").AddComponent<Camera>();
        camera.tag = "MainCamera";
        camera.orthographic = true;
        camera.orthographicSize = 55;
        camera.transform.position = new Vector3(60, 78, -60);
        camera.transform.LookAt(Vector3.zero);
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color32(38, 132, 162, 255);
        var sun = new GameObject("Afternoon").AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.transform.rotation = Quaternion.Euler(52, -34, 0);
        sun.intensity = 1.35f;
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = Color.white * .68f;
        AssetDatabase.SaveAssets();
        if (!EditorSceneManager.SaveScene(scene, Main)) throw new IOException(Main);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(Main, true) };
        EditorSceneManager.OpenScene(Main);
        if (!Camera.main || !GraphicsSettings.defaultRenderPipeline || !UnityEngine.Object.FindFirstObjectByType<Light>())
            throw new BuildFailedException("Scene generation failed");
    }

    static T Asset<T>(string name, Func<T> create) where T : UnityEngine.Object
    {
        string path = Root + "/" + name + ".asset";
        T asset = AssetDatabase.LoadAssetAtPath<T>(path);
        if (asset) return asset;
        asset = create();
        AssetDatabase.CreateAsset(asset, path);
        return asset;
    }

    static string Argument(string key)
    {
        var args = Environment.GetCommandLineArgs();
        int i = Array.IndexOf(args, "-" + key);
        return i >= 0 && i + 1 < args.Length ? args[i + 1] : "";
    }

    public static void Android()
    {
        Generate();
        bool bundle = Argument("androidExportType") == "androidAppBundle";
        EditorUserBuildSettings.buildAppBundle = bundle;
        PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64 | AndroidArchitecture.ARMv7;
        PlayerSettings.Android.bundleVersionCode = int.Parse(Argument("androidVersionCode"));
        PlayerSettings.Android.useCustomKeystore = bundle;
        if (bundle)
        {
            foreach (string key in new[]{"androidKeystoreName","androidKeystorePass","androidKeyaliasName","androidKeyaliasPass"})
                if (string.IsNullOrWhiteSpace(Argument(key))) throw new BuildFailedException("Missing Android signing configuration");
            PlayerSettings.Android.keystoreName = Argument("androidKeystoreName");
            PlayerSettings.Android.keystorePass = Argument("androidKeystorePass");
            PlayerSettings.Android.keyaliasName = Argument("androidKeyaliasName");
            PlayerSettings.Android.keyaliasPass = Argument("androidKeyaliasPass");
        }
        string path = Argument("customBuildPath");
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        var report = BuildPipeline.BuildPlayer(new[]{Main}, path, BuildTarget.Android,
            bundle ? BuildOptions.None : BuildOptions.Development);
        if (report.summary.result != BuildResult.Succeeded) throw new BuildFailedException("Android build failed");
    }
}
