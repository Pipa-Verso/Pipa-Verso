#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace PipaVerse.Web
{
    public static class ModosBuild
    {
        public static void Build()
        {
            int exitCode = 1;
            try
            {
                if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.StandaloneWindows64 &&
                    !EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Standalone, BuildTarget.StandaloneWindows64))
                    throw new InvalidOperationException("Could not switch to Windows target.");
                if(PipaVerse.EditorTools.BuildWindows.GeniesInstalado()) throw new InvalidOperationException(); PipaVerse.EditorTools.BuildWindows.CidadeEnderecavel=true; PipaVerse.EditorTools.BuildWindows.Configurar();
                PipaVerse.EditorTools.OtimizacaoAntesDoBuild.ExigirOuFalhar();
                Debug.Log("Avatar PC pronto");
                Directory.CreateDirectory("Build/Windows-Online1512");
                var scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
                var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = scenes,
                    target = BuildTarget.StandaloneWindows64,
                    targetGroup = BuildTargetGroup.Standalone,
                    locationPathName = "Build/Windows-Online1512/PipaVerse.exe",
                    options = BuildOptions.None
                });
                var summary = report.summary;
                File.WriteAllText("Build/Windows-Online1512/build_report_codex.txt",
                    $"Result: {summary.result}\nErrors: {summary.totalErrors}\nWarnings: {summary.totalWarnings}\nSize: {summary.totalSize}\nDuration: {summary.totalTime}\n");
                Debug.Log($"[ModosBuild] result={summary.result} errors={summary.totalErrors} warnings={summary.totalWarnings} size={summary.totalSize}");
                exitCode = summary.result == BuildResult.Succeeded ? 0 : 1;
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                File.WriteAllText("Build/Windows-Online1512/build_report_codex.txt", "Result: Failed\n" + e);
            }
            if (Application.isBatchMode) EditorApplication.Exit(exitCode);
        }
    }
}
#endif