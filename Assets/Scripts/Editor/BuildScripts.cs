using System;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace SanAndreasUnity.Editor
{
    /// <summary>
    /// The entry point the Android workflow calls.
    /// It only builds the player; it does not touch the game's content.
    /// </summary>
    public static class BuildScripts
    {
        const string StartupScene = "Assets/Scenes/Startup.unity";
        const string OutputPath = "build/Android/SanAndreasUnityAccessible.apk";

        public static void BuildAndroid()
        {
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel24;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevel34;
            PlayerSettings.SetScriptingBackend(BuildTargetGroup.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64 | AndroidArchitecture.ARMv7;

            var options = new BuildPlayerOptions
            {
                scenes = new[] { StartupScene },
                locationPathName = OutputPath,
                target = BuildTarget.Android,
                options = BuildOptions.None,
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            BuildSummary summary = report.summary;

            if (summary.result == BuildResult.Succeeded)
            {
                Debug.Log("Android build succeeded: " + OutputPath + " (" + summary.totalSize + " bytes)");
                return;
            }

            Debug.LogError("Android build failed: " + summary.result + ", errors: " + summary.totalErrors);
            if (Application.isBatchMode)
                EditorApplication.Exit(1);
        }
    }
}
