#if COURTX_QUEST
using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.XR.Management;
using UnityEditor.XR.OpenXR.Features;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.XR.Management;
using UnityEngine.XR.OpenXR;
using UnityEngine.XR.OpenXR.Features;
using UnityEngine.XR.OpenXR.Features.Interactions;
using UnityEngine.XR.OpenXR.Features.MetaQuestSupport;

public static class FiveQuestBuild
{
    const BuildTargetGroup Group = BuildTargetGroup.Android;
    const string XrFolder = "Assets/XR";

    public static void Configure()
    {
        if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
            throw new BuildFailedException("The Quest build requires the Android target.");

#if COURTX_QUEST_GRIP
        PlayerSettings.productName = "CourtX Quest Grip";
        PlayerSettings.bundleVersion = "0.7.4";
        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.courtx.fiveplayer.quest.grip");
#else
        PlayerSettings.productName = "CourtX Quest";
        PlayerSettings.bundleVersion = "0.7.2";
        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.courtx.fiveplayer.quest");
#endif
        PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
        PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel29;
        PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevel34;
        // Android requires a monotonic build number to restore the classic layout over build 703.
        PlayerSettings.Android.bundleVersionCode = 704;
        PlayerSettings.Android.buildApkPerCpuArchitecture = false;
        PlayerSettings.Android.useAPKExpansionFiles = false;
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
        PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
        PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.Vulkan });
        EditorUserBuildSettings.exportAsGoogleAndroidProject = false;
        EditorUserBuildSettings.buildAppBundle = false;

        if (!AssetDatabase.IsValidFolder(XrFolder))
            AssetDatabase.CreateFolder("Assets", "XR");
        var config = GetAsset<XRGeneralSettingsPerBuildTarget>(XrFolder + "/QuestXRGeneralSettings.asset");
        EditorBuildSettings.AddConfigObject(XRGeneralSettings.k_SettingsKey, config, true);
        if (!config.HasManagerSettingsForBuildTarget(Group))
            config.CreateDefaultManagerSettingsForBuildTarget(Group);
        var general = config.SettingsForBuildTarget(Group);
        general.InitManagerOnStart = true;
        var loader = GetAsset<OpenXRLoader>(XrFolder + "/QuestOpenXRLoader.asset");
        if (!general.Manager.activeLoaders.Contains(loader) && !general.Manager.TryAddLoader(loader))
            throw new BuildFailedException("Could not assign the OpenXR loader to Android.");
        if (general.Manager.activeLoaders.Count != 1)
            throw new BuildFailedException("Expected a single OpenXR loader for Quest.");

        FeatureHelpers.RefreshFeatures(Group);
        var xr = OpenXRSettings.GetSettingsForBuildTargetGroup(Group);
        xr.renderMode = OpenXRSettings.RenderMode.MultiPass;
        var meta = Enable<MetaQuestFeature>(xr);
        Enable<OculusTouchControllerProfile>(xr);
        Enable<MetaQuestTouchPlusControllerProfile>(xr);
        // Target only Quest 3, avoiding eye-tracking permissions intended for Quest Pro.
        var serializedMeta = new SerializedObject(meta);
        var devices = serializedMeta.FindProperty("targetDevices");
        bool foundQuest3 = false;
        for (int i = 0; i < devices.arraySize; ++i)
        {
            var device = devices.GetArrayElementAtIndex(i);
            bool isQuest3 = device.FindPropertyRelative("manifestName").stringValue == "eureka";
            device.FindPropertyRelative("enabled").boolValue = isQuest3;
            foundQuest3 |= isQuest3;
        }
        if (!foundQuest3) throw new BuildFailedException("OpenXR has no Quest 3 device entry.");
        serializedMeta.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(general.Manager);
        EditorUtility.SetDirty(general);
        EditorUtility.SetDirty(config);
        EditorUtility.SetDirty(xr);
        AssetDatabase.SaveAssets();
        Debug.Log("CourtX Quest: automatic Android OpenXR loader, Quest 3, Touch + Touch Plus, Vulkan MultiPass, ARM64.");
    }

    static T GetAsset<T>(string path) where T : ScriptableObject
    {
        var existing = AssetDatabase.LoadAssetAtPath<T>(path);
        if (existing != null) return existing;
        var created = ScriptableObject.CreateInstance<T>();
        AssetDatabase.CreateAsset(created, path);
        return created;
    }

    static T Enable<T>(OpenXRSettings settings) where T : OpenXRFeature
    {
        var feature = settings.GetFeature<T>();
        if (!feature) throw new BuildFailedException("Missing OpenXR feature: " + typeof(T).Name);
        feature.enabled = true;
        EditorUtility.SetDirty(feature);
        return feature;
    }

    public static void Build()
    {
        Configure();
        string output = Environment.GetEnvironmentVariable("COURTX_QUEST_APK");
        if (string.IsNullOrWhiteSpace(output))
            throw new BuildFailedException("Set COURTX_QUEST_APK to the desired output path.");
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(output)));

        var keystore = Environment.GetEnvironmentVariable("COURTX_ANDROID_KEYSTORE");
        PlayerSettings.Android.useCustomKeystore = !string.IsNullOrEmpty(keystore);
        if (PlayerSettings.Android.useCustomKeystore)
        {
            PlayerSettings.Android.keystoreName = keystore;
            PlayerSettings.Android.keyaliasName = Environment.GetEnvironmentVariable("COURTX_ANDROID_KEY_ALIAS");
            PlayerSettings.Android.keystorePass = Environment.GetEnvironmentVariable("COURTX_ANDROID_STORE_PASSWORD");
            PlayerSettings.Android.keyaliasPass = Environment.GetEnvironmentVariable("COURTX_ANDROID_KEY_PASSWORD");
        }
        var report = BuildPipeline.BuildPlayer(new[] { FivePlayerAuthoring.Scene }, output, BuildTarget.Android, BuildOptions.None);
        if (report.summary.result != BuildResult.Succeeded)
            throw new BuildFailedException("Quest APK build failed: " + report.summary.result);
        Debug.Log("CourtX Quest APK built: " + output);
    }
}
#endif
