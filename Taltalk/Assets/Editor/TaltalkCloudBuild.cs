namespace Taltalk.Editor
{
    public static class TaltalkCloudBuild
    {
        // Build Automation calls this before exporting the Android player or Gradle project.
        public static void PrepareAndroid() => AndroidBuild.Configure();
    }
}
