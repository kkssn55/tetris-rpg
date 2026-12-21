using System;
using System.IO;
using Starlit.Core;
using Starlit.View;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Starlit.Build
{
    // Local builds only. Team IDs, signing material and uploads stay outside the project.
    public static class MobileBuild
    {
        private const string Scene = "Assets/Starlit/Scenes/Grove.unity";
        private const string Content = "Assets/Starlit/Resources/";

        [MenuItem("Starlit/Validate prototype")]
        public static void Validate()
        {
            Require(AssetDatabase.LoadAssetAtPath<SceneAsset>(Scene) != null, "Grove scene missing");
            var rules = JsonUtility.FromJson<Balance>(Read("Balance.json"));
            rules.Validate();
            var atlas = AssetDatabase.LoadAssetAtPath<Texture2D>(Content + "Atlas.png");
            Require(atlas != null && atlas.isReadable && atlas.filterMode == FilterMode.Point &&
                    atlas.mipmapCount == 1 && atlas.format == TextureFormat.RGBA32,
                "Atlas requires readable RGBA32, point filtering and no mipmaps.");
            var image = new Atlas(atlas.width, atlas.height, atlas.GetRawTextureData(), Read("AtlasMap.txt"), true);
            var run = new GameRun(rules, 1);
            var ui = new Controls(run, Viewport.MinHeight, 1);
            var renderer = new GameView(ui, image);
            renderer.Draw();
            run.Advance(rules.confirmed.onboardingSeconds);
            Require(run.Field.Boss != null && run.Timeline.Count == Enum.GetValues(typeof(Milestone)).Length,
                "Incomplete onboarding");
            Require(PlayerSettings.defaultInterfaceOrientation == UIOrientation.Portrait, "Portrait required");
            Debug.Log("Starlit scene, balance, atlas and idle onboarding validated.");
        }

        [MenuItem("Starlit/Build/Android Development APK")]
        public static void AndroidDevelopment()
        {
            Active(BuildTarget.Android);
            Validate();
            Require((PlayerSettings.Android.targetArchitectures & AndroidArchitecture.ARM64) != 0 &&
                    PlayerSettings.GetScriptingBackend(NamedBuildTarget.Android) == ScriptingImplementation.IL2CPP,
                "Select Android ARM64 and IL2CPP");
            var bundle = EditorUserBuildSettings.buildAppBundle;
            var export = EditorUserBuildSettings.exportAsGoogleAndroidProject;
            try
            {
                EditorUserBuildSettings.buildAppBundle = false;
                EditorUserBuildSettings.exportAsGoogleAndroidProject = false;
                Build(BuildTarget.Android, "Builds/Android/Starlit-" + Stamp() + ".apk", BuildOptions.Development);
            }
            finally
            {
                EditorUserBuildSettings.buildAppBundle = bundle;
                EditorUserBuildSettings.exportAsGoogleAndroidProject = export;
            }
        }

        [MenuItem("Starlit/Build/Export iOS Release")]
        public static void ExportIOS()
        {
            Active(BuildTarget.iOS);
            Validate();
            Require(PlayerSettings.iOS.sdkVersion == iOSSdkVersion.DeviceSDK &&
                    PlayerSettings.GetScriptingBackend(NamedBuildTarget.iOS) == ScriptingImplementation.IL2CPP,
                "Select iOS Device SDK and IL2CPP");
            if (PlayerSettings.GetApplicationIdentifier(NamedBuildTarget.iOS).StartsWith("com.example."))
                Debug.LogWarning("Replace the example bundle ID before archiving for TestFlight.");
            FillEmptyIOSIcons();
            var previous = EditorUserBuildSettings.iOSXcodeBuildConfig;
            try
            {
                EditorUserBuildSettings.iOSXcodeBuildConfig = XcodeBuildConfig.Release;
                Build(BuildTarget.iOS, "Builds/iOS/" + Stamp(), BuildOptions.None);
            }
            finally { EditorUserBuildSettings.iOSXcodeBuildConfig = previous; }
        }

        private static void FillEmptyIOSIcons()
        {
            var icon = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Starlit/AppIcon.png");
            Require(icon != null && icon.width == 1024 && icon.height == 1024, "Missing app icon");
            var platform = NamedBuildTarget.iOS;
            foreach (var kind in PlayerSettings.GetSupportedIconKinds(platform))
            {
                var slots = PlayerSettings.GetPlatformIcons(platform, kind);
                bool changed = false;
                foreach (var slot in slots)
                {
                    if (slot.maxLayerCount != 1 || slot.GetTexture(0) != null) continue;
                    slot.SetTexture(icon, 0);
                    changed = true;
                }
                if (changed) PlayerSettings.SetPlatformIcons(platform, kind, slots);
            }
        }

        private static string Read(string path)
        {
            var asset = AssetDatabase.LoadAssetAtPath<TextAsset>(Content + path);
            Require(asset != null, "Missing " + path);
            return asset.text;
        }

        private static string Stamp() => DateTime.UtcNow.ToString("yyyyMMdd-HHmmss");

        private static void Active(BuildTarget target)
        {
            Require(EditorUserBuildSettings.activeBuildTarget == target,
                "First switch to " + target + " in File > Build Profiles, or use -buildTarget.");
        }

        private static void Build(BuildTarget target, string path, BuildOptions options)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            Require(!Directory.Exists(path) && !File.Exists(path), "Output already exists: " + path);
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { Scene },
                target = target,
                locationPathName = path,
                options = options | BuildOptions.StrictMode
            });
            Require(report.summary.result == BuildResult.Succeeded, target + " build " + report.summary.result);
            Debug.Log("Local build: " + report.summary.outputPath);
        }

        private static void Require(bool ok, string detail)
        {
            if (!ok) throw new BuildFailedException(detail);
        }
    }
}
