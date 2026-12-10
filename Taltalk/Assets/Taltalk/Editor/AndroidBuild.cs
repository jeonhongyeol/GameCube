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
        internal const long Arm64SizeTarget = 70_000_000;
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
            File.WriteAllText(path + ".size.txt", $"APK bytes: {bytes}\nARM64 target: {AndroidBuild.Arm64SizeTarget}\n");
            Debug.Log($"Taltalk Android APK: {path}, {bytes:N0} bytes");
            if (PlayerSettings.Android.targetArchitectures == AndroidArchitecture.ARM64 && bytes > AndroidBuild.Arm64SizeTarget)
                Debug.LogWarning($"ARM64 APK is {bytes:N0} bytes, above the {AndroidBuild.Arm64SizeTarget:N0}-byte size target.");
        }
    }

    internal sealed class ToyAssetImport : AssetPostprocessor
    {
        public override uint GetVersion() => 3;

        private void OnPreprocessTexture()
        {
            const string folder = "Assets/Taltalk/Resources/Taltalk/";
            bool launcher = assetPath.StartsWith(AndroidBranding.Icons, StringComparison.Ordinal);
            if (!launcher && !assetPath.StartsWith(folder, StringComparison.Ordinal)) return;
            var importer = (TextureImporter)assetImporter;
            importer.mipmapEnabled = false;
            importer.isReadable = false;
            importer.npotScale = TextureImporterNPOTScale.None;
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

            bool jpeg = assetPath.EndsWith(".jpg", StringComparison.OrdinalIgnoreCase);
            string name = Path.GetFileNameWithoutExtension(assetPath);
            bool portrait = name.EndsWith("Portrait", StringComparison.Ordinal);
            bool uiSkin = name == "ButtonFrame" || name == "NumberBlock" || name == "WritingFrame";
            if (!jpeg)
            {
                importer.alphaSource = TextureImporterAlphaSource.FromInput;
                importer.alphaIsTransparency = true;
            }
            var platform = importer.GetPlatformTextureSettings("Android");
            platform.overridden = true;
            platform.maxTextureSize = jpeg ? 2048 : portrait ? 1024 : 512;
            platform.format = jpeg ? TextureImporterFormat.ETC2_RGB4 :
                uiSkin ? TextureImporterFormat.RGBA32 :
                portrait ? TextureImporterFormat.ETC2_RGBA8Crunched : TextureImporterFormat.ETC2_RGBA8;
            platform.crunchedCompression = portrait;
            platform.compressionQuality = 100;
            importer.SetPlatformTextureSettings(platform);
        }
    }
}
