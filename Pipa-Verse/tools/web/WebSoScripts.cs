using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace PipaVerse.Web
{
    /// <summary>
    /// 05/11/2026: build Windows só dos scripts (BuildOptions.BuildScriptsOnly) por cima de Build/Windows já gerada pelo
    /// pipeline completo (WebOtimizar.Windows). Serve para trocar código sem refazer texturas, malhas e cenas (~1 h).
    /// </summary>
    public static class WebSoScripts
    {
        public static void Windows()
        {
            int codigo = 0;
            try
            {
                var cenas = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
                var r = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = cenas,
                    locationPathName = Path.Combine("Build/Windows", "PipaVerse.exe"),
                    target = BuildTarget.StandaloneWindows64,
                    targetGroup = BuildTargetGroup.Standalone,
                    options = BuildOptions.BuildScriptsOnly,
                });
                Debug.Log($"[SoScripts] {r.summary.result} · {r.summary.totalTime.TotalMinutes:F1} min · erros {r.summary.totalErrors} · cenas {string.Join(", ", cenas)}");
                if (r.summary.result != BuildResult.Succeeded) codigo = 1;
            }
            catch (System.Exception e) { Debug.LogError("[SoScripts] " + e); codigo = 1; }
            if (Application.isBatchMode) EditorApplication.Exit(codigo);
        }
    }
}
