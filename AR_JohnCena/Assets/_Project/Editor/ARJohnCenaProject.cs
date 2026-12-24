using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.Rendering;
using Vuforia;

/// <summary>Project settings, Vuforia settings and the Android build.</summary>
public static class ARJohnCenaProject
{
    [MenuItem("Tools/AR John Cena/Apply Project Settings")]
    public static void ApplySettings()
    {
        PlayerSettings.companyName = "Team Drone";
        PlayerSettings.productName = "John Cena AR";
        PlayerSettings.bundleVersion = "3.0";
        PlayerSettings.Android.bundleVersionCode = 3;     // must grow with every update of the app
        PlayerSettings.colorSpace = ColorSpace.Linear;
        PlayerSettings.runInBackground = true;

        NamedBuildTarget android = NamedBuildTarget.Android;
        PlayerSettings.SetApplicationIdentifier(android, "com.teamdrone.johncenaar");
        PlayerSettings.SetScriptingBackend(android, ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
        PlayerSettings.Android.minSdkVersion = (AndroidSdkVersions)Mathf.Max(30, (int)PlayerSettings.Android.minSdkVersion);
        PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;
        PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
        PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.OpenGLES3 });
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
        PlayerSettings.iOS.cameraUsageDescription = "The camera is used for Augmented Reality.";

        // Quality for phones and for the Editor.
        for (int i = 0; i < QualitySettings.names.Length; i++)
        {
            QualitySettings.SetQualityLevel(i, false);
            QualitySettings.pixelLightCount = 4;
            QualitySettings.antiAliasing = 4;
            QualitySettings.shadows = ShadowQuality.All;
            QualitySettings.shadowResolution = ShadowResolution.High;
            QualitySettings.shadowDistance = 1.5f;
            QualitySettings.shadowCascades = 1;
            QualitySettings.anisotropicFiltering = AnisotropicFiltering.Enable;
            QualitySettings.vSyncCount = 0;
        }

        SetLayerName(8, "Crowd");
        ConfigureVuforia();
        AssetDatabase.SaveAssets();
        Debug.Log("AR John Cena: project settings applied.");
    }

    private static void SetLayerName(int layer, string layerName)
    {
        var tags = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
        tags.FindProperty("layers").GetArrayElementAtIndex(layer).stringValue = layerName;
        tags.ApplyModifiedPropertiesWithoutUndo();
    }

    // The license key is never written in code. It is pasted in the Vuforia Configuration window.
    private static void ConfigureVuforia()
    {
        VuforiaConfiguration config = VuforiaConfiguration.Instance;
        if (string.IsNullOrEmpty(AssetDatabase.GetAssetPath(config)))
        {
            // First run: Vuforia only has the settings in memory, so save them as an asset.
            if (!AssetDatabase.IsValidFolder("Assets/Resources")) AssetDatabase.CreateFolder("Assets", "Resources");
            AssetDatabase.CreateAsset(config, "Assets/Resources/VuforiaConfiguration.asset");
        }
        config.Vuforia.MaxSimultaneousImageTargets = 1;
        config.DeviceTracker.AutoInitAndStartTracker = false;   // we only need the printed card
        EditorUtility.SetDirty(config);
        Debug.Log("AR John Cena: Vuforia configuration at " + AssetDatabase.GetAssetPath(config));
    }

    /// <summary>First step for a new computer: settings and scene together.</summary>
    public static void SetupAll()
    {
        ApplySettings();
        ARJohnCenaBuilder.BuildScene();
    }

    [MenuItem("Tools/AR John Cena/Build Android APK")]
    public static void BuildAndroid()
    {
        ApplySettings();
        DemoBuilder.HoldVuforia(false);
        string folder = Path.GetFullPath(Path.Combine(Application.dataPath, "../Builds"));
        Directory.CreateDirectory(folder);
        var options = new BuildPlayerOptions
        {
            scenes = new[] { ARJohnCenaBuilder.ScenePath },
            locationPathName = Path.Combine(folder, "JohnCenaAR.apk"),
            target = BuildTarget.Android,
            options = BuildOptions.None
        };
        BuildSummary summary = BuildPipeline.BuildPlayer(options).summary;
        Debug.Log("AR John Cena: build " + summary.result + ", " + summary.totalErrors + " errors, " + summary.totalSize / 1048576 + " MB");
        if (Application.isBatchMode && summary.result != BuildResult.Succeeded) EditorApplication.Exit(1);
    }
}
