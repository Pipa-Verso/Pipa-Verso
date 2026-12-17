using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace PipaVerse.Web
{
    /// <summary>
    /// 06/11/2026 (agente RR): igual ao WebSoScripts (BuildOptions.BuildScriptsOnly), mas para a pasta de medição do RR
    /// (D:/Pipa Verse/RR_medir/Windows_rr, cópia da build 06/11h), para não trocar o GameAssembly da Build/Windows que os
    /// outros agentes estão rodando. Arquivo temporário: sai da cópia depois da build.
    /// </summary>
    public static class RRSoScripts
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
                    locationPathName = "D:/Pipa Verse/RR_medir/Windows_rr/PipaVerse.exe",
                    target = BuildTarget.StandaloneWindows64,
                    targetGroup = BuildTargetGroup.Standalone,
                    options = BuildOptions.BuildScriptsOnly,
                });
                Debug.Log($"[RRSoScripts] {r.summary.result} · {r.summary.totalTime.TotalMinutes:F1} min · erros {r.summary.totalErrors}");
                if (r.summary.result != BuildResult.Succeeded) codigo = 1;
            }
            catch (System.Exception e) { Debug.LogError("[RRSoScripts] " + e); codigo = 1; }
            if (Application.isBatchMode) EditorApplication.Exit(codigo);
        }
    }
}
