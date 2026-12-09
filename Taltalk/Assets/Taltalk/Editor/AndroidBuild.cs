using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.Rendering;

namespace Taltalk.Editor
{
    public static class AndroidBuild
    {
        public const long SizeLimit = 70_000_000;

        [MenuItem("Taltalk/Build Android/ARM64 APK")]
        public static void Arm64() => Build(AndroidArchitecture.ARM64, "taltalk-arm64.apk", true);

        [MenuItem("Taltalk/Build Android/x86-64 Emulator APK")]
        public static void EmulatorX64() => Build(AndroidArchitecture.X86_64, "taltalk-emulator-x64.apk", false);

        private static void Build(AndroidArchitecture architecture, string filename, bool enforceLimit)
        {
            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Android, BuildTarget.Android))
                throw new BuildFailedException("Install Android Build Support, SDK, NDK and OpenJDK for this Unity editor.");
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
                throw new BuildFailedException("Switch the project to Android or pass -buildTarget Android in batch mode.");

            PlayerSettings.productName = "톡톡! 숫자한글 탐험대";
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.gamecube.taltalk");
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.OpenGLES3 });
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.Android, ManagedStrippingLevel.Medium);
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;
            PlayerSettings.Android.targetArchitectures = architecture;
            PlayerSettings.Android.useCustomKeystore = false;
            EditorUserBuildSettings.buildAppBundle = false;
            EditorUserBuildSettings.exportAsGoogleAndroidProject = false;

            string directory = Path.Combine("Builds", "Android");
            Directory.CreateDirectory(directory);
            string path = Path.Combine(directory, filename);
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { CreatePracticeScene.Path },
                locationPathName = path,
                target = BuildTarget.Android,
                options = BuildOptions.CompressWithLz4HC | BuildOptions.StrictMode
            });
            if (report.summary.result != BuildResult.Succeeded)
                throw new BuildFailedException($"Android build ended with {report.summary.result}.");

            long bytes = new FileInfo(path).Length;
            File.WriteAllText(path + ".size.txt", $"APK bytes: {bytes}\nARM64 budget: {SizeLimit}\n");
            Debug.Log($"Android APK: {path}, {bytes:N0} bytes");
            if (enforceLimit && bytes > SizeLimit)
                throw new BuildFailedException($"ARM64 APK is {bytes:N0} bytes; the maximum is {SizeLimit:N0} bytes.");
        }
    }

    internal sealed class ToyAssetImport : AssetPostprocessor
    {
        private void OnPreprocessTexture()
        {
            const string folder = "Assets/Taltalk/Resources/Taltalk/";
            if (!assetPath.StartsWith(folder, System.StringComparison.Ordinal)) return;
            bool jpeg = assetPath.EndsWith(".jpg", System.StringComparison.OrdinalIgnoreCase);
            var importer = (TextureImporter)assetImporter;
            importer.mipmapEnabled = false;
            importer.isReadable = false;
            importer.npotScale = TextureImporterNPOTScale.None;
            var platform = importer.GetPlatformTextureSettings("Android");
            platform.overridden = true;
            platform.maxTextureSize = jpeg ? 2048 : 512;
            platform.format = jpeg ? TextureImporterFormat.ETC2_RGB4 : TextureImporterFormat.ETC2_RGBA8;
            platform.compressionQuality = 90;
            importer.SetPlatformTextureSettings(platform);
        }
    }
}
