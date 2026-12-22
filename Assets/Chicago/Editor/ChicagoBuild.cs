using System;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Chicago.EditorTools
{
    /// <summary>The Windows build, from the menu or with -executeMethod Chicago.EditorTools.ChicagoBuild.Windows.</summary>
    public static class ChicagoBuild
    {
        const string Folder = "Builds/Chicago1932";

        [MenuItem("Chicago/Build for Windows")]
        public static void Windows() => Build(Folder, BuildOptions.None);

        /// <summary>The same game with the profiler's counters, for measuring.</summary>
        [MenuItem("Chicago/Build for profiling")]
        public static void Profiling() => Build(Folder + "-profiling", BuildOptions.Development);

        static void Build(string folder, BuildOptions options)
        {
            string target = folder + "/Chicago1932.exe";
            PlayerSettings.enableFrameTimingStats = true;
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { ChicagoSetup.Scene, ChicagoSetup.Studio }, locationPathName = target, target = BuildTarget.StandaloneWindows64, options = options
            });
            var s = report.summary;
            Debug.Log($"Chicago build: {s.result}, {s.totalSize / 1048576} MB, {s.totalTime.TotalSeconds:0} s, {s.totalErrors} errors -> {target}");
            if (s.result == BuildResult.Succeeded)
            {
                System.IO.File.WriteAllText(folder + "/Developer panel.bat", "@start \"\" \"%~dp0Chicago1932.exe\" -dev\r\n");
                return;
            }
            if (Application.isBatchMode) EditorApplication.Exit(1);
            else throw new Exception("The build failed; see the console.");
        }
    }
}
