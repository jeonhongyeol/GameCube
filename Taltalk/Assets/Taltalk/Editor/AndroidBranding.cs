using System;
using Taltalk.Core;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;
#if UNITY_ANDROID
using UnityEditor.Android;
#endif

namespace Taltalk.Editor
{
    internal static class AndroidBranding
    {
        internal const string Icons = "Assets/Taltalk/Branding/";
        internal const string Opening = "Assets/Taltalk/Resources/Taltalk/Launch.jpg";
        internal static readonly Color32 StartingBackground = new Color32(255, 242, 213, 255);

        internal static void Apply()
        {
            PlayerSettings.productName = AppIdentity.DisplayName;
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, AppIdentity.AndroidPackage);
            PlayerSettings.SplashScreen.background = Require<Sprite>(Opening);
            PlayerSettings.SplashScreen.blurBackgroundImage = false;
            PlayerSettings.SplashScreen.backgroundColor = StartingBackground;
            PlayerSettings.SplashScreen.animationMode = PlayerSettings.SplashScreen.AnimationMode.Static;
            Require<Texture2D>("Assets/Taltalk/Resources/Taltalk/MoriPortrait.png");
            Require<Texture2D>("Assets/Taltalk/Resources/Taltalk/PandaPortrait.png");

#if UNITY_ANDROID
#if !UNITY_6000_0_OR_NEWER
            SetIcons(AndroidPlatformIconKind.Legacy, Require<Texture2D>(Icons + "Legacy.png"));
            SetIcons(AndroidPlatformIconKind.Round, Require<Texture2D>(Icons + "Round.png"));
#endif
            var background = Require<Texture2D>(Icons + "AdaptiveBackground.png");
            var foreground = Require<Texture2D>(Icons + "AdaptiveForeground.png");
            // Android uses the foreground's alpha for the optional themed (monochrome) layer.
            SetIcons(AndroidPlatformIconKind.Adaptive, background, foreground, foreground);
#else
            throw new BuildFailedException("Switch the active build target to Android before applying Android branding.");
#endif
        }

        private static T Require<T>(string path) where T : UnityEngine.Object
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset == null) throw new BuildFailedException($"Missing Android branding asset: {path}");
            return asset;
        }

#if UNITY_ANDROID
        private static void SetIcons(PlatformIconKind kind, params Texture2D[] layers)
        {
            PlatformIcon[] slots = PlayerSettings.GetPlatformIcons(NamedBuildTarget.Android, kind);
            if (slots.Length == 0) throw new BuildFailedException($"No Android icon sizes are available for {kind}.");
            foreach (PlatformIcon slot in slots)
            {
                if (layers.Length < slot.minLayerCount)
                    throw new BuildFailedException($"Android icon {kind} needs {slot.minLayerCount} layers, but only {layers.Length} are available.");
                int count = Math.Min(layers.Length, slot.maxLayerCount);
                var textures = new Texture2D[count];
                Array.Copy(layers, textures, count);
                slot.SetTextures(textures);
            }
            PlayerSettings.SetPlatformIcons(NamedBuildTarget.Android, kind, slots);
        }
#endif
    }
}
