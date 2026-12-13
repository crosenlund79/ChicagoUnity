using System;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Chicago.EditorTools
{
    /// <summary>The Windows build, from the menu or with -executeMethod Chicago.EditorTools.ChicagoBuild.Windows.</summary>
    public static class ChicagoBuild
    {
        const string Target = "Builds/Chicago1932/Chicago1932.exe";

        [MenuItem("Chicago/Build for Windows")]
        public static void Windows()
        {
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { ChicagoSetup.Scene }, locationPathName = Target, target = BuildTarget.StandaloneWindows64, options = BuildOptions.None
            });
            var s = report.summary;
            Debug.Log($"Chicago build: {s.result}, {s.totalSize / 1048576} MB, {s.totalTime.TotalSeconds:0} s, {s.totalErrors} errors -> {Target}");
            if (s.result == BuildResult.Succeeded) return;
            if (Application.isBatchMode) EditorApplication.Exit(1);
            else throw new Exception("The build failed; see the console.");
        }
    }
}
