using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace SpineApp.EditorTools
{
    public static class SpineTestBuild
    {
        private const string ScenePath = "Assets/Scenes/Workout.unity";
        private const string OutputRelativePath = "TempTest/SpineTest.exe";

        public static void BuildWindowsTestBatch()
        {
            try
            {
                string projectRoot = Directory.GetParent(Application.dataPath).FullName;
                string sceneFullPath = Path.Combine(projectRoot, ScenePath.Replace('/', Path.DirectorySeparatorChar));
                if (!File.Exists(sceneFullPath))
                {
                    throw new FileNotFoundException("Сцена не найдена: " + sceneFullPath);
                }

                string outputPath = Path.Combine(projectRoot, OutputRelativePath.Replace('/', Path.DirectorySeparatorChar));
                Directory.CreateDirectory(Path.GetDirectoryName(outputPath));

                if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.StandaloneWindows64)
                {
                    EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Standalone, BuildTarget.StandaloneWindows64);
                }

                var options = new BuildPlayerOptions
                {
                    scenes = new[] { ScenePath },
                    locationPathName = outputPath,
                    target = BuildTarget.StandaloneWindows64,
                    options = BuildOptions.Development
                };

                BuildReport report = BuildPipeline.BuildPlayer(options);
                if (report.summary.result != BuildResult.Succeeded)
                {
                    throw new InvalidOperationException("Windows test build failed: " + report.summary.result);
                }

                Debug.Log("[SpineTestBuild] " + outputPath);
            }
            catch (Exception exception)
            {
                Debug.LogError("[SpineTestBuild] " + exception);
                Debug.LogException(exception);
                EditorApplication.Exit(1);
            }
        }
    }
}
