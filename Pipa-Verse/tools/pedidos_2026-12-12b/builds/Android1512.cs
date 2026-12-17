#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace PipaVerse.Web
{
    public static class CodexAndroidBuildOnly
    {
        public static void Build()
        {
            int exitCode = 1;
            try
            {
                if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android &&
                    !EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android))
                    throw new InvalidOperationException("Could not switch to Android target.");
                WebOtimizar.ConfigurarAndroid();
                UnityEditor.AddressableAssets.Settings.AddressableAssetSettings.BuildPlayerContent(out var conteudo);
                if (conteudo == null || !string.IsNullOrEmpty(conteudo.Error))
                    throw new InvalidOperationException("Addressables Android: " + conteudo?.Error);
                Debug.Log("Cidade Android gerada: " + conteudo.OutputPath);
                Directory.CreateDirectory("Build/Android");
                var scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
                var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = scenes,
                    target = BuildTarget.Android,
                    targetGroup = BuildTargetGroup.Android,
                    locationPathName = "Build/Android/PipaVerse.apk",
                    options = BuildOptions.None
                });
                var summary = report.summary;
                File.WriteAllText("Build/Android/build_report_codex.txt",
                    $"Result: {summary.result}\nErrors: {summary.totalErrors}\nWarnings: {summary.totalWarnings}\nSize: {summary.totalSize}\nDuration: {summary.totalTime}\n");
                Debug.Log($"[CodexAndroidBuildOnly] result={summary.result} errors={summary.totalErrors} warnings={summary.totalWarnings} size={summary.totalSize}");
                exitCode = summary.result == BuildResult.Succeeded ? 0 : 1;
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                File.WriteAllText("Build/Android/build_report_codex.txt", "Result: Failed\n" + e);
            }
            if (Application.isBatchMode) EditorApplication.Exit(exitCode);
        }
    }
}
#endif