#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Rendering;
using UnityEngine;
using UnityEngine.Rendering;

namespace PipaVerse.Web
{
    /// <summary>
    /// Conta e poda as variantes de shader na compilação Web (27/10/2026): tira lightmap assado, probe volumes, decals,
    /// camadas de luz e modos de depuração que o jogo não usa, garantindo que nenhum passe fique com 0 variantes.
    /// </summary>
    public class WebVariantes : IPreprocessShaders
    {
        public int callbackOrder => 0;

        static readonly string[] PalavrasCortadas =
        {
            "LIGHTMAP_ON", "DIRLIGHTMAP_COMBINED", "DYNAMICLIGHTMAP_ON", "LIGHTMAP_SHADOW_MIXING", "SHADOWS_SHADOWMASK",
            "_DBUFFER_MRT1", "_DBUFFER_MRT2", "_DBUFFER_MRT3",
            "_LIGHT_LAYERS", "PROBE_VOLUMES_L1", "PROBE_VOLUMES_L2",
            "_WRITE_RENDERING_LAYERS", "DEBUG_DISPLAY",
            "STEREO_INSTANCING_ON", "STEREO_MULTIVIEW_ON", "UNITY_SINGLE_PASS_STEREO"
        };

        public void OnProcessShader(Shader shader, ShaderSnippetData snippet, IList<ShaderCompilerData> data)
        {
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.WebGL || data.Count <= 1) return;
            for (int k = 0; k < PalavrasCortadas.Length; k++)
            {
                var kw = new ShaderKeyword(PalavrasCortadas[k]);
                int restam = 0;
                for (int i = 0; i < data.Count; i++)
                    if (!data[i].shaderKeywordSet.IsEnabled(kw)) restam++;
                // Segurança absoluta: só remove variantes com a keyword se sobrarem variantes sem ela neste passe
                if (restam == 0 || restam == data.Count) continue;
                for (int i = data.Count - 1; i >= 0; i--)
                    if (data[i].shaderKeywordSet.IsEnabled(kw))
                        data.RemoveAt(i);
            }
        }

        public static void Contar()
        {
            var cenas = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToList();
            cenas.AddRange(AssetDatabase.GetAllAssetPaths().Where(p => p.Contains("/Resources/") && !Directory.Exists(p)));
            var dep = AssetDatabase.GetDependencies(cenas.ToArray(), true);
            var shaders = dep.Select(p => AssetDatabase.LoadAllAssetsAtPath(p).OfType<Shader>()).SelectMany(x => x).Distinct().ToList();
            var gv = typeof(ShaderUtil).GetMethod("GetVariantCount", BindingFlags.NonPublic | BindingFlags.Static);
            var sb = new StringBuilder();
            foreach (var s in shaders.Select(s => (s, n: (ulong)gv.Invoke(null, new object[] { s, false }))).OrderByDescending(x => x.n))
                sb.AppendLine($"{s.n,16}  {s.s.name}  {AssetDatabase.GetAssetPath(s.s)}");
            File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/web/variantes.txt", sb.ToString());
        }
    }
}
#endif
