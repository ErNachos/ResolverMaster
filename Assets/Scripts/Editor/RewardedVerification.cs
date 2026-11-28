using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace ResolverMaster.Editor
{
    /// <summary>Local Android verification only: existing validator, debug signing, no upload or version changes.</summary>
    public static class RewardedVerification
    {
        public static void BuildAndroidBatch()
        {
            bool bundle = EditorUserBuildSettings.buildAppBundle;
            bool export = EditorUserBuildSettings.exportAsGoogleAndroidProject;
            bool custom = PlayerSettings.Android.useCustomKeystore;
            int exit = 6;
            try
            {
                if (!Validation.Validator.Run(log: true).Ok) return;
                EditorUserBuildSettings.buildAppBundle = false;
                EditorUserBuildSettings.exportAsGoogleAndroidProject = false;
                PlayerSettings.Android.useCustomKeystore = false;
                Directory.CreateDirectory("Builds/Rewarded06");
                var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray(),
                    target = BuildTarget.Android,
                    locationPathName = "Builds/Rewarded06/ResolverMaster-debug.apk",
                    options = BuildOptions.Development,
                });
                Debug.Log($"Rewarded06 build: {report.summary.result}; errors={report.summary.totalErrors}");
                exit = report.summary.result == BuildResult.Succeeded ? 0 : 6;
            }
            catch (Exception e) { Debug.LogException(e); }
            finally
            {
                EditorUserBuildSettings.buildAppBundle = bundle;
                EditorUserBuildSettings.exportAsGoogleAndroidProject = export;
                PlayerSettings.Android.useCustomKeystore = custom;
                AssetDatabase.SaveAssets();
                EditorApplication.Exit(exit);
            }
        }
    }
}
