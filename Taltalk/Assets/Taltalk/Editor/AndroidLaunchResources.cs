#if UNITY_ANDROID
using System.IO;
using System.Linq;
using System.Xml.Linq;
using UnityEditor.Android;
using UnityEditor.Build;
using UnityEngine;

namespace Taltalk.Editor
{
    public sealed class AndroidLaunchResources : IPostGenerateGradleAndroidProject
    {
        private static readonly XNamespace Android = "http://schemas.android.com/apk/res/android";
        private const string Icon = "@mipmap/taltalk_launcher";
        private const string RoundIcon = "@mipmap/taltalk_launcher_round";
        private const string Background = "@mipmap/taltalk_icon_background";
        private const string Foreground = "@mipmap/taltalk_icon_foreground";
        private const string Theme = "TaltalkStartingTheme";
        private const string BaseTheme = "TaltalkStartingBase";

        public int callbackOrder => 0;

        public void OnPostGenerateGradleAndroidProject(string path)
        {
            string assets = Path.Combine(Application.dataPath, "..", AndroidBranding.Icons);
            string library = Path.Combine(path, "src", "main");
            string launcher = Path.Combine(path, "..", "launcher", "src", "main");
            string libraryManifestPath = Path.Combine(library, "AndroidManifest.xml");
            string launcherManifestPath = Path.Combine(launcher, "AndroidManifest.xml");
            XDocument libraryManifest = XDocument.Load(libraryManifestPath);
            XDocument launcherManifest = XDocument.Load(launcherManifestPath);
            XElement libraryApp = libraryManifest.Root?.Element("application");
            XElement launcherApp = launcherManifest.Root?.Element("application");
            XElement activity = FindLauncherActivity(launcherApp) ?? FindLauncherActivity(libraryApp);
            if (launcherApp == null || activity == null)
                throw new BuildFailedException("Could not find the Android application and its launcher activity in Unity's Gradle export.");

            // Set both manifests to the same value when Unity already supplies a library icon.
            ReplaceIcon(libraryApp, "icon", Icon);
            ReplaceIcon(libraryApp, "roundIcon", RoundIcon);
            launcherApp.SetAttributeValue(Android + "icon", Icon);
            launcherApp.SetAttributeValue(Android + "roundIcon", RoundIcon);
            // Progress and caregiver settings are local to this offline game. Keep the
            // generated library and launcher consistent on repeat Gradle exports.
            foreach (var app in new[] { launcherApp, libraryApp })
            {
                if (app == null) continue;
                app.SetAttributeValue(Android + "allowBackup", "false");
                app.SetAttributeValue(Android + "usesCleartextTraffic", "false");
            }
            ReplaceIcon(activity, "icon", Icon);
            ReplaceIcon(activity, "roundIcon", RoundIcon);

            string resources = Path.Combine(library, "res");
            string unityTheme = (string)activity.Attribute(Android + "theme")
                ?? (string)launcherApp.Attribute(Android + "theme")
                ?? (string)libraryApp?.Attribute(Android + "theme")
                ?? "@style/UnityThemeSelector";
            // Unity can regenerate an export in place. Preserve the original parent on a repeat pass.
            if (unityTheme != "@style/" + Theme)
                WriteStartingTheme(resources, unityTheme);
            activity.SetAttributeValue(Android + "theme", "@style/" + Theme);

            string density = Path.Combine(resources, "mipmap-xxxhdpi");
            Directory.CreateDirectory(density);
            File.Copy(Path.Combine(assets, "AdaptiveBackground.png"), Path.Combine(density, "taltalk_icon_background.png"), true);
            File.Copy(Path.Combine(assets, "AdaptiveForeground.png"), Path.Combine(density, "taltalk_icon_foreground.png"), true);
            File.Copy(Path.Combine(assets, "Legacy.png"), Path.Combine(density, "taltalk_launcher.png"), true);
            File.Copy(Path.Combine(assets, "Round.png"), Path.Combine(density, "taltalk_launcher_round.png"), true);
            foreach (string name in new[] { "taltalk_launcher.xml", "taltalk_launcher_round.xml" })
            {
                WriteAdaptiveIcon(resources, "mipmap-anydpi-v26", name, themed: false);
                WriteAdaptiveIcon(resources, "mipmap-anydpi-v33", name, themed: true);
            }

            libraryManifest.Save(libraryManifestPath);
            launcherManifest.Save(launcherManifestPath);
        }

        private static XElement FindLauncherActivity(XElement application)
        {
            return application?.Elements("activity").FirstOrDefault(activity => activity.Elements("intent-filter").Any(filter =>
                filter.Elements("action").Any(action => (string)action.Attribute(Android + "name") == "android.intent.action.MAIN") &&
                filter.Elements("category").Any(category => (string)category.Attribute(Android + "name") == "android.intent.category.LAUNCHER")));
        }

        private static void ReplaceIcon(XElement element, string key, string icon)
        {
            if (element?.Attribute(Android + key) != null)
                element.SetAttributeValue(Android + key, icon);
        }

        private static void WriteAdaptiveIcon(string resources, string folder, string filename, bool themed)
        {
            WriteResource(resources, folder, filename, new XElement("adaptive-icon",
                new XAttribute(XNamespace.Xmlns + "android", Android.NamespaceName),
                new XElement("background", new XAttribute(Android + "drawable", Background)),
                new XElement("foreground", new XAttribute(Android + "drawable", Foreground)),
                themed ? new XElement("monochrome", new XAttribute(Android + "drawable", Foreground)) : null));
        }

        private static void WriteStartingTheme(string resources, string unityTheme)
        {
            const string startingWindow = "@drawable/taltalk_starting_window";
            const string cream = "@color/taltalk_starting_background";
            WriteResource(resources, "values", "taltalk_start.xml", new XElement("resources",
                new XElement("color", new XAttribute("name", "taltalk_starting_background"),
                    "#" + ColorUtility.ToHtmlStringRGB(AndroidBranding.StartingBackground)),
                new XElement("style", new XAttribute("name", BaseTheme), new XAttribute("parent", unityTheme),
                    Item("android:windowBackground", startingWindow)),
                new XElement("style", new XAttribute("name", Theme), new XAttribute("parent", "@style/" + BaseTheme))));
            WriteResource(resources, "values-v31", "taltalk_start.xml", new XElement("resources",
                new XElement("style", new XAttribute("name", Theme), new XAttribute("parent", "@style/" + BaseTheme),
                    Item("android:windowSplashScreenBackground", cream),
                    Item("android:windowSplashScreenIconBackgroundColor", cream),
                    Item("android:windowSplashScreenAnimatedIcon", Foreground))));
            WriteResource(resources, "drawable", "taltalk_starting_window.xml", new XElement("layer-list",
                new XAttribute(XNamespace.Xmlns + "android", Android.NamespaceName),
                new XElement("item", new XAttribute(Android + "drawable", cream)),
                new XElement("item", new XAttribute(Android + "drawable", Foreground),
                    new XAttribute(Android + "width", "168dp"), new XAttribute(Android + "height", "168dp"),
                    new XAttribute(Android + "gravity", "center"))));
        }

        private static XElement Item(string name, string value) => new XElement("item", new XAttribute("name", name), value);

        private static void WriteResource(string resources, string folder, string filename, XElement element)
        {
            string directory = Path.Combine(resources, folder);
            Directory.CreateDirectory(directory);
            new XDocument(element).Save(Path.Combine(directory, filename));
        }
    }
}
#endif
