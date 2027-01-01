using System;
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
        private static AndroidArchitecture? localArchitecture;

        [MenuItem("Taltalk/Build Android/ARM64 APK")]
        public static void Arm64() => Build(AndroidArchitecture.ARM64, "taltalk-arm64.apk");

#if !UNITY_6000_5_OR_NEWER
        [MenuItem("Taltalk/Build Android/x86-64 Emulator APK")]
        public static void EmulatorX64() => Build(AndroidArchitecture.X86_64, "taltalk-emulator-x64.apk");
#endif

        internal static void Configure()
        {
            var architecture = localArchitecture ?? CloudArchitecture();
            AndroidBranding.Apply();
#if UNITY_6000_0_OR_NEWER
            // The app uses the Activity window for its native accessibility view.
            PlayerSettings.Android.applicationEntry = AndroidApplicationEntry.Activity;
#endif
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;
            PlayerSettings.Android.renderOutsideSafeArea = true;
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.OpenGLES3 });
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.Android, ManagedStrippingLevel.Medium);
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
            PlayerSettings.Android.targetArchitectures = architecture;
            PlayerSettings.Android.buildApkPerCpuArchitecture = false;
        }

        private static AndroidArchitecture CloudArchitecture()
        {
            string value = Environment.GetEnvironmentVariable("TALTALK_ANDROID_ARCH")?.Trim();
            if (string.IsNullOrWhiteSpace(value) || string.Equals(value, "arm64", StringComparison.OrdinalIgnoreCase))
                return AndroidArchitecture.ARM64;
            if (string.Equals(value, "x86_64", StringComparison.OrdinalIgnoreCase))
            {
#if UNITY_6000_5_OR_NEWER
                throw new BuildFailedException("This Unity version does not support x86-64 Android builds. Use ARM64 or build with Unity 2022.3.62f1.");
#else
                return AndroidArchitecture.X86_64;
#endif
            }
#if UNITY_6000_5_OR_NEWER
            throw new BuildFailedException($"Invalid TALTALK_ANDROID_ARCH: {value}. Use arm64.");
#else
            throw new BuildFailedException($"Invalid TALTALK_ANDROID_ARCH: {value}. Use arm64 or x86_64.");
#endif
        }

        private static void Build(AndroidArchitecture architecture, string filename)
        {
            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Android, BuildTarget.Android))
                throw new BuildFailedException("Install Android Build Support, SDK, NDK and OpenJDK for this Unity editor.");
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
                throw new BuildFailedException("Switch the project to Android or pass -buildTarget Android in batch mode.");

            localArchitecture = architecture;
            try
            {
                Configure();
                PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;
                PlayerSettings.Android.useCustomKeystore = false;
                EditorUserBuildSettings.buildAppBundle = false;
                EditorUserBuildSettings.exportAsGoogleAndroidProject = false;

                string directory = Path.Combine("Builds", "Android");
                Directory.CreateDirectory(directory);
                var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = new[] { CreatePracticeScene.Path },
                    locationPathName = Path.Combine(directory, filename),
                    target = BuildTarget.Android,
                    options = BuildOptions.CompressWithLz4HC | BuildOptions.StrictMode
                });
                if (report.summary.result != BuildResult.Succeeded)
                    throw new BuildFailedException($"Android build ended with {report.summary.result}.");
            }
            finally
            {
                localArchitecture = null;
            }
        }
    }

    public sealed class AndroidBuildChecks : IPreprocessBuildWithReport, IPostprocessBuildWithReport
    {
        public int callbackOrder => 0;

        public void OnPreprocessBuild(BuildReport report)
        {
            if (report.summary.platform == BuildTarget.Android)
                AndroidBuild.Configure();
        }

        public void OnPostprocessBuild(BuildReport report)
        {
            if (report.summary.platform != BuildTarget.Android) return;
            string path = report.summary.outputPath;
            if (!string.Equals(Path.GetExtension(path), ".apk", StringComparison.OrdinalIgnoreCase)) return;

            var apk = new FileInfo(path);
            if (!apk.Exists || apk.Length == 0)
                throw new BuildFailedException($"Unity reported an APK output, but no nonempty APK was found at '{path}'. Check the Gradle export log.");
            long bytes = apk.Length;
            File.WriteAllText(path + ".size.txt", $"APK bytes: {bytes}\n");
            Debug.Log($"Taltalk Android APK: {path}, {bytes:N0} bytes");
        }
    }

    internal sealed class ToyAssetImport : AssetPostprocessor
    {
        public override uint GetVersion() => 7;

        private void OnPreprocessTexture()
        {
            const string folder = "Assets/Taltalk/Resources/Taltalk/";
            bool launcher = assetPath.StartsWith(AndroidBranding.Icons, StringComparison.Ordinal);
            if (!launcher && !assetPath.StartsWith(folder, StringComparison.Ordinal)) return;
            var importer = (TextureImporter)assetImporter;
            bool jpeg = assetPath.EndsWith(".jpg", StringComparison.OrdinalIgnoreCase);
            importer.mipmapEnabled = false;
            importer.isReadable = false;
            // ETC2 rejects sizes that are not multiples of 4 and was wiping cut-out pictures.
            // PNG art stays uncompressed RGBA. Photos round up to a block-friendly size.
            importer.npotScale = jpeg ? TextureImporterNPOTScale.ToNearest : TextureImporterNPOTScale.None;
            if (launcher)
            {
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.alphaIsTransparency = true;
                return;
            }

            if (assetPath == AndroidBranding.Opening)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
            }

            string name = Path.GetFileNameWithoutExtension(assetPath);
            bool sky = name.StartsWith("NatureSky", StringComparison.Ordinal);
            bool leaves = name == "TrailFoliage";
            bool cactusSkin = name == "TrailCactus";
            bool surface = name is "TrailSoil" or "TrailMoss" or "TrailSand";
            bool channels = name is "TrailSoilDetail" or "TrailMossDetail" or "TrailSandDetail"
                or "TrailVariation" or "NatureDetail";
            if (sky || leaves || cactusSkin || surface || channels)
            {
                // Packed AO and roughness aren't transparency. Colour dilation or
                // gamma correction would corrupt the normal and roughness channels.
                importer.mipmapEnabled = true;
                importer.sRGBTexture = !channels;
                importer.alphaSource = channels || leaves || cactusSkin ? TextureImporterAlphaSource.FromInput : TextureImporterAlphaSource.None;
                importer.alphaIsTransparency = leaves;
                importer.wrapModeU = leaves ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
                importer.wrapModeV = sky || leaves || cactusSkin ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
                importer.filterMode = FilterMode.Trilinear;
                importer.anisoLevel = surface || channels ? 2 : 1;
                var mobile = importer.GetPlatformTextureSettings("Android");
                mobile.overridden = true;
                mobile.maxTextureSize = 1024;
                mobile.format = channels || leaves || cactusSkin ? TextureImporterFormat.ETC2_RGBA8 : TextureImporterFormat.ETC2_RGB4;
                mobile.compressionQuality = 100;
                importer.SetPlatformTextureSettings(mobile);
                return;
            }
            bool portrait = name.EndsWith("Portrait", StringComparison.Ordinal);
            // Opaque landscape paintings need their own budget. Never compress the
            // transparent sprite sheet, cut-out characters or lesson pictures as RGB.
            bool scenery = name is "AdventureGrove" or "AlphabetGarden" or "SunMeadow" or "OrchardBridge"
                or "MoonHollow" or "HoneyVale" or "SkyTerrace" or "StarWorkshop"
                or "StarHarbor" or "SteamHills" or "WillowCreek" or "VelvetStage";
            if (scenery)
            {
                importer.mipmapEnabled = true;
                importer.npotScale = TextureImporterNPOTScale.ToNearest;
                importer.alphaSource = TextureImporterAlphaSource.None;
                importer.alphaIsTransparency = false;
                importer.filterMode = FilterMode.Trilinear;
            }
            else if (!jpeg)
            {
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.alphaSource = TextureImporterAlphaSource.FromInput;
                importer.alphaIsTransparency = true;
            }
            var platform = importer.GetPlatformTextureSettings("Android");
            platform.overridden = true;
            platform.maxTextureSize = jpeg || scenery ? 2048 : portrait || name == "Canopy" ? 1024 : 512;
            platform.format = jpeg || scenery ? TextureImporterFormat.ETC2_RGB4 : TextureImporterFormat.RGBA32;
            platform.crunchedCompression = false;
            platform.compressionQuality = 100;
            importer.SetPlatformTextureSettings(platform);
        }
    }
}
