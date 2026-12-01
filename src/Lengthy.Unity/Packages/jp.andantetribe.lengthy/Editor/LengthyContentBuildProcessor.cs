#nullable enable

using System.IO;
using Lengthy.Internal;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;

namespace Lengthy.Editor
{
    internal sealed class LengthyContentBuildProcessor : BuildPlayerProcessor
    {
        public override void PrepareForBuild(BuildPlayerContext context)
        {
            var player = context.BuildPlayerOptions;
            var output = $"Library/Lengthy/{player.target}/{player.subtarget}/{LengthyContent.DirectoryName}";
            Directory.CreateDirectory(output);
            var report = BuildPipeline.BuildContentDirectory(new BuildContentDirectoryParameters
            {
                outputPath = output,
                rootAssetPaths = new[] { LengthyContent.AssetPath },
                extraScriptingDefines = player.extraScriptingDefines,
                options = BuildContentOptions.UseArchive,
            });
            if (report == null || report.summary.result != BuildResult.Succeeded)
            {
                throw new BuildFailedException("Failed to build the Lengthy stylesheet content directory.");
            }

            context.AddAdditionalPathToStreamingAssets(output, LengthyContent.DirectoryName);
            if (BuildHistory.TryGetBuildReportDirectory(report.summary.buildSessionGuid, out var reportDirectory))
            {
                context.AddPreviousBuildReportDirectory(reportDirectory);
            }

            const string preloadFolder = "Library/PlayerDataCache/WebGLPreloadedStreamingAssets";
            const string manifest = preloadFolder + "/" + LengthyContent.DirectoryName + ".manifest";
            if (player.target == BuildTarget.WebGL)
            {
                Directory.CreateDirectory(preloadFolder);
                using var writer = new StreamWriter(manifest);
                foreach (var file in Directory.GetFiles(output, "*", SearchOption.AllDirectories))
                {
                    writer.WriteLine(LengthyContent.DirectoryName + "/" + Path.GetRelativePath(output, file).Replace('\\', '/'));
                }
            }
            else if (File.Exists(manifest))
            {
                File.Delete(manifest);
            }
        }
    }
}