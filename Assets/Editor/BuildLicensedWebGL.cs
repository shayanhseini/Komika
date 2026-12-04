using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class BuildLicensedWebGL
{
    private const string Template = "PROJECT:DroneVision";

    [MenuItem("Komika/Build Licensed WebGL")]
    public static void PerformBuild()
    {
        string output = GetArgument("-buildOutput") ?? "Builds/LicensedWebGL";

        WebGLOptimizer.ApplyOptimizations();
        DroneVisionSceneSetup.SetupSceneQuiet();
        SetupPolishedCharacter.EnsureApplied();

        string[] scenes = EditorBuildSettings.scenes
            .Where(scene => scene.enabled && File.Exists(scene.path))
            .Select(scene => scene.path)
            .ToArray();

        if (scenes.Length == 0)
            throw new InvalidOperationException("No enabled scenes are available for the WebGL build.");

        string previousTemplate = PlayerSettings.WebGL.template;
        try
        {
            PlayerSettings.WebGL.template = Template;
            string fullOutput = Path.GetFullPath(output);
            Directory.CreateDirectory(fullOutput);

            BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = fullOutput,
                target = BuildTarget.WebGL,
                options = BuildOptions.None
            });

            if (report.summary.result != BuildResult.Succeeded)
                throw new InvalidOperationException($"Licensed WebGL build failed with {report.summary.totalErrors} error(s).");

            File.WriteAllText(Path.Combine(fullOutput, ".nojekyll"), string.Empty);
            Debug.Log($"[BuildLicensedWebGL] Build completed: {fullOutput}");
        }
        finally
        {
            PlayerSettings.WebGL.template = previousTemplate;
        }
    }

    private static string GetArgument(string name)
    {
        string[] args = Environment.GetCommandLineArgs();
        for (int i = 0; i < args.Length - 1; i++)
        {
            if (string.Equals(args[i], name, StringComparison.OrdinalIgnoreCase))
                return args[i + 1];
        }
        return null;
    }
}
