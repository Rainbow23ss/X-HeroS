using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

// Batch-mode entry points used by tools/unity.sh.
public static class Tools
{
    const string ScenePath = "Assets/Scenes/Main.unity";

    public static void Import() { Setup(); Debug.Log("XH_IMPORT_OK"); EditorApplication.Exit(0); }

    public static void Build()
    {
        Setup();
        var report = BuildPipeline.BuildPlayer(new[] { ScenePath }, (System.Environment.GetEnvironmentVariable("XH_OUT") ?? "Build") + "/X-HeroS.exe", BuildTarget.StandaloneWindows64, BuildOptions.CompressWithLz4HC);
        Debug.Log("XH_BUILD " + report.summary.result + " errors=" + report.summary.totalErrors + " size=" + report.summary.totalSize);
        EditorApplication.Exit(report.summary.result == BuildResult.Succeeded ? 0 : 1);
    }

    static void Setup()
    {
        PlayerSettings.companyName = "Rainbow23ss";
        PlayerSettings.productName = "X-HeroS";
        PlayerSettings.bundleVersion = "1.1.0";
        PlayerSettings.defaultScreenWidth = 1600;
        PlayerSettings.defaultScreenHeight = 900;
        PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
        PlayerSettings.resizableWindow = true;
        PlayerSettings.runInBackground = true;
        PlayerSettings.colorSpace = ColorSpace.Linear;
        // Shadows are read straight from the shadow map: no extra depth pass over the whole scene.
        foreach (UnityEngine.Rendering.GraphicsTier tier in System.Enum.GetValues(typeof(UnityEngine.Rendering.GraphicsTier)))
        {
            var t = UnityEditor.Rendering.EditorGraphicsSettings.GetTierSettings(BuildTargetGroup.Standalone, tier);
            t.cascadedShadowMaps = false; UnityEditor.Rendering.EditorGraphicsSettings.SetTierSettings(BuildTargetGroup.Standalone, tier, t);
        }
        PlayerSettings.SetManagedStrippingLevel(UnityEditor.Build.NamedBuildTarget.Standalone, ManagedStrippingLevel.Disabled); // pages are found by registration only
        PlayerSettings.SplashScreen.backgroundColor = new Color(0.055f, 0.071f, 0.149f);
        var icon = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Resources/Art/Ui/appicon.png");
        if (icon != null) PlayerSettings.SetIcons(UnityEditor.Build.NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any);
        if (!File.Exists(ScenePath))
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Directory.CreateDirectory("Assets/Scenes");
            EditorSceneManager.SaveScene(scene, ScenePath);
        }
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        AssetDatabase.SaveAssets();
    }
}
