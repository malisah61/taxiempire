using Taxi;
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
        ConfigureTouch();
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
        var shader = Shader.Find("Taxi/Harbour");
        if (!shader || ShaderUtil.ShaderHasError(shader)) throw new BuildFailedException("Harbour shader");
        var material = Asset("Harbour", () => new Material(shader));
        var city = Model("HarbourCity", new HarbourArt().City(new RoadGraph()), material);
        var game = new GameObject("Taxi Empire").AddComponent<CityGame>();
        game.settings = Asset("Economy", () => ScriptableObject.CreateInstance<FleetSettings>());
        game.view = camera;
        game.hud = CityHud.Create();
        game.carPrefab = Prefab("Taxi", new HarbourArt().TaxiCar(), material);
        game.riderPrefab = Prefab("Passenger", new HarbourArt().Person(), material);
        if (!city || !game.settings.balance.Valid()) throw new BuildFailedException("Invalid city");
        AssetDatabase.SaveAssets();
        if (!EditorSceneManager.SaveScene(scene, Main)) throw new IOException(Main);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(Main, true) };
        EditorSceneManager.OpenScene(Main);
        var saved = UnityEngine.Object.FindFirstObjectByType<CityGame>();
        if (!saved || !saved.carPrefab || !saved.riderPrefab || !saved.hud || !saved.settings)
            throw new BuildFailedException("Missing game references");
        if (!Camera.main || !GraphicsSettings.defaultRenderPipeline || !UnityEngine.Object.FindFirstObjectByType<Light>())
            throw new BuildFailedException("Scene generation failed");
    }

    static void ConfigureTouch()
    {
        // New projects can start with the legacy backend. Prefer Input System for player builds.
        var assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset");
        if (assets.Length == 0) return;
        var player = new SerializedObject(assets[0]);
        var input = player.FindProperty("activeInputHandler");
        if (input == null || input.intValue != 0) return;
        input.intValue = 1;
        player.ApplyModifiedPropertiesWithoutUndo();
    }

    public static void Validate()
    {
        Generate();
        Directory.CreateDirectory("artifacts");
        File.WriteAllText("artifacts/generation.txt",
            $"Unity {Application.unityVersion} | scene {Main} | URP, shader, camera, light, HUD and prefabs checked.");
    }

    static GameObject Model(string name, HarbourArt art, Material material)
    {
        var mesh = Asset(name, () => new Mesh { name = name });
        art.Write(mesh);
        EditorUtility.SetDirty(mesh);
        var model = new GameObject(name);
        model.AddComponent<MeshFilter>().sharedMesh = mesh;
        model.AddComponent<MeshRenderer>().sharedMaterial = material;
        return model;
    }

    static GameObject Prefab(string name, HarbourArt art, Material material)
    {
        var model = Model(name, art, material);
        var prefab = PrefabUtility.SaveAsPrefabAsset(model, Root + "/" + name + ".prefab");
        UnityEngine.Object.DestroyImmediate(model);
        return prefab;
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
        if (!int.TryParse(Argument("androidVersionCode"), out int code) || code < 1 || code > 2100000000)
            throw new BuildFailedException("Invalid Android version code");
        PlayerSettings.Android.bundleVersionCode = code;
        PlayerSettings.Android.useCustomKeystore = bundle;
        if (bundle)
        {
            foreach (string key in new[]{"androidKeystoreName","androidKeystorePass","androidKeyaliasName","androidKeyaliasPass"})
                if (string.IsNullOrWhiteSpace(Argument(key))) throw new BuildFailedException("Missing Android signing configuration");
            if (!File.Exists(Argument("androidKeystoreName")))
                throw new BuildFailedException("Missing upload keystore");
            PlayerSettings.Android.keystoreName = Argument("androidKeystoreName");
            PlayerSettings.Android.keystorePass = Argument("androidKeystorePass");
            PlayerSettings.Android.keyaliasName = Argument("androidKeyaliasName");
            PlayerSettings.Android.keyaliasPass = Argument("androidKeyaliasPass");
        }
        string path = Argument("customBuildPath");
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        var report = BuildPipeline.BuildPlayer(new[]{Main}, path, BuildTarget.Android,
            bundle ? BuildOptions.None : BuildOptions.Development);
        Directory.CreateDirectory("artifacts");
        File.WriteAllText("artifacts/android.txt",
            $"Unity {Application.unityVersion} | {report.summary.result} | code {code} | " +
            $"{report.summary.totalErrors} errors, {report.summary.totalWarnings} warnings, {report.summary.totalSize} bytes.");
        if (report.summary.result != BuildResult.Succeeded) throw new BuildFailedException("Android build failed");
    }
}
