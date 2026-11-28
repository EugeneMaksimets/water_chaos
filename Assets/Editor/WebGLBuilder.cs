using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace WaterChaos.EditorTools
{
    /// <summary>
    /// Builds the game for the browser into Builds/WebGL: no Unity splash screen, the WaterChaos page template
    /// (fills the browser window, fullscreen button, no Unity logo) and compression that works on any web server.
    /// Menu: Water Chaos/Build WebGL. Batch mode: -executeMethod WaterChaos.EditorTools.WebGLBuilder.Build
    /// </summary>
    public static class WebGLBuilder
    {
        private const string OutputPath = "Builds/WebGL";
        private const string Template = "PROJECT:WaterChaos";

        [MenuItem("Water Chaos/Build WebGL")]
        public static void Build()
        {
            ApplySettings();

            BuildPlayerOptions options = new BuildPlayerOptions
            {
                scenes = EditorBuildSettings.scenes.Where(scene => scene.enabled).Select(scene => scene.path).ToArray(),
                locationPathName = OutputPath,
                target = BuildTarget.WebGL,
                targetGroup = BuildTargetGroup.WebGL,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            bool succeeded = report.summary.result == BuildResult.Succeeded;
            Debug.Log($"WebGL build {report.summary.result}: {OutputPath}, {report.summary.totalSize / (1024 * 1024)} MB.");

            if (Application.isBatchMode)
                EditorApplication.Exit(succeeded ? 0 : 1);
        }

        private static void ApplySettings()
        {
            PlayerSettings.SplashScreen.show = false;
            PlayerSettings.SplashScreen.showUnityLogo = false;
            PlayerSettings.runInBackground = true;

            PlayerSettings.WebGL.template = Template;
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
            // The loader unpacks the files itself, so the build runs on any server without extra headers.
            PlayerSettings.WebGL.decompressionFallback = true;
            PlayerSettings.WebGL.exceptionSupport = WebGLExceptionSupport.ExplicitlyThrownExceptionsOnly;
            PlayerSettings.WebGL.dataCaching = true;
            PlayerSettings.WebGL.powerPreference = WebGLPowerPreference.HighPerformance;

            AssetDatabase.SaveAssets();
        }
    }
}
