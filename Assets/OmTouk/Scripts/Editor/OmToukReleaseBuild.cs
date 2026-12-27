using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace OmTouk.GameplayEditor
{
    public static class OmToukReleaseBuild
    {
        const string Name = "Om Touk";
        const string Company = "Om Touk Team";
        const string Version = "1.0.0";
        const string IconPath = "Assets/OmTouk/UI/OmToukAppIcon.png";

        static readonly string[] Scenes =
        {
            "Assets/Scenes/MainMenu.unity",
            "Assets/Scenes/Racing.unity",
            "Assets/Scenes/PracticeTutorial.unity"
        };

        public static void Configure()
        {
            Texture2D icon = AssetDatabase.LoadAssetAtPath<Texture2D>(IconPath);
            if (icon == null || icon.width != icon.height)
                throw new InvalidOperationException("The release requires the square Om Touk icon.");

            PlayerSettings.productName = Name;
            PlayerSettings.companyName = Company;
            PlayerSettings.bundleVersion = Version;
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Standalone, "com.omtouk.game");
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone, ScriptingImplementation.Mono2x);
            PlayerSettings.SetArchitecture(NamedBuildTarget.Standalone, 2);
            PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any);

            EditorBuildSettings.scenes = Scenes.Select(path => new EditorBuildSettingsScene(path, true)).ToArray();
            AssetDatabase.SaveAssets();
            Debug.Log("[Om Touk release] Configured branding, universal macOS architecture and the three release scenes.");
        }

        public static void BuildMac() =>
            Build(BuildTarget.StandaloneOSX, "Builds/macOS/Om Touk.app", 2);

        public static void BuildWindows() =>
            Build(BuildTarget.StandaloneWindows64, "Builds/Windows/Om Touk/Om Touk.exe", 0);

        static void Build(BuildTarget target, string defaultPath, int architecture)
        {
            string[] scenes = EditorBuildSettings.scenes.Where(scene => scene.enabled).Select(scene => scene.path).ToArray();
            if (!scenes.SequenceEqual(Scenes))
                throw new InvalidOperationException("Release scene order must be MainMenu, Racing and PracticeTutorial.");
            if (PlayerSettings.productName != Name || PlayerSettings.companyName != Company ||
                PlayerSettings.bundleVersion != Version ||
                PlayerSettings.GetIcons(NamedBuildTarget.Unknown, IconKind.Any).All(icon => icon == null))
                throw new InvalidOperationException("Release branding is incomplete. Run OmToukReleaseBuild.Configure first.");
            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Standalone, target))
                throw new InvalidOperationException("The Unity build module is unavailable for " + target);

            string[] arguments = Environment.GetCommandLineArgs();
            int outputIndex = Array.IndexOf(arguments, "-buildOutput");
            string output = Path.GetFullPath(outputIndex >= 0 && outputIndex + 1 < arguments.Length
                ? arguments[outputIndex + 1] : defaultPath);
            Directory.CreateDirectory(Path.GetDirectoryName(output));

            int priorArchitecture = PlayerSettings.GetArchitecture(NamedBuildTarget.Standalone);
            try
            {
                PlayerSettings.SetArchitecture(NamedBuildTarget.Standalone, architecture);
                var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = scenes,
                    target = target,
                    subtarget = (int)StandaloneBuildSubtarget.Player,
                    locationPathName = output,
                    options = BuildOptions.StrictMode
                });
                var summary = report.summary;
                Debug.Log($"[Om Touk release] {target} {summary.result} | {summary.totalErrors} errors | " +
                    $"{summary.totalWarnings} warnings | {summary.totalSize} bytes | {summary.totalTime} | " +
                    $"flags={summary.options} | {summary.outputPath}");
                if (summary.result != BuildResult.Succeeded || (summary.options & BuildOptions.Development) != 0)
                    throw new InvalidOperationException("Standalone release build failed for " + target);
            }
            finally
            {
                PlayerSettings.SetArchitecture(NamedBuildTarget.Standalone, priorArchitecture);
            }
        }
    }
}
