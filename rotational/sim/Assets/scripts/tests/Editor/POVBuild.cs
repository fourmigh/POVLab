#if UNITY_EDITOR
using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace POVLab.Editor
{
    /// <summary>Builds the standalone Windows player used for parameter tuning.</summary>
    public static class POVBuild
    {
        [MenuItem("POVLab/Build Windows Player")]
        public static void BuildWindows()
        {
            const string output = "Builds/Windows/POVLab.exe";
            string dir = Path.GetDirectoryName(output);
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);

            var options = new BuildPlayerOptions
            {
                scenes = new[] { "Assets/scenes/Main.scene" },
                locationPathName = output,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            if (report.summary.result != BuildResult.Succeeded)
            {
                throw new Exception("POV Windows build failed: " + report.summary.result);
            }

            Debug.Log("POV Windows build succeeded: " + Path.GetFullPath(output));
        }
    }
}
#endif
