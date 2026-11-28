using System.Text;
using UnityEditor;
using UnityEngine;

namespace PipaVerse.Editor
{
    /// <summary>
    /// Deixa o download da versão Web leve (navegador e celular): texturas no
    /// máximo 1024 px com compressão "crunch" (DXT/ETC comprimido de novo para
    /// o download) e lista o que ainda pesa.
    /// </summary>
    public static class OtimizarWeb
    {
        [MenuItem("Pipa Verse/Otimizar texturas para Web")]
        public static void Otimizar()
        {
            int n = 0;
            foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/PipaVerse" }))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                var imp = AssetImporter.GetAtPath(path) as TextureImporter;
                if (imp == null) continue;
                if (path.Contains("/Capturas/")) continue;
                bool icone = path.Contains("/icones/");
                bool ceu = path.EndsWith(".exr");
                int max = icone ? 128 : ceu ? 2048 : 1024;
                bool mudou = false;
                if (imp.maxTextureSize != max) { imp.maxTextureSize = max; mudou = true; }
                if (!ceu && !imp.crunchedCompression) { imp.crunchedCompression = true; imp.compressionQuality = 60; mudou = true; }
                if (imp.textureCompression != TextureImporterCompression.Compressed && !icone) { imp.textureCompression = TextureImporterCompression.Compressed; mudou = true; }
                if (mudou) { imp.SaveAndReimport(); n++; }
            }
            Debug.Log($"Texturas otimizadas: {n}");
        }

        [MenuItem("Pipa Verse/Relatório de tamanho")]
        public static string Relatorio()
        {
            var sb = new StringBuilder();
            var lista = new System.Collections.Generic.List<(long, string)>();
            foreach (var guid in AssetDatabase.FindAssets("", new[] { "Assets/PipaVerse" }))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                if (AssetDatabase.IsValidFolder(path)) continue;
                foreach (var o in AssetDatabase.LoadAllAssetsAtPath(path))
                {
                    if (o == null) continue;
                    long s = UnityEngine.Profiling.Profiler.GetRuntimeMemorySizeLong(o);
                    if (o is Texture || o is Mesh || o is AnimationClip) lista.Add((s, path + " :: " + o.GetType().Name + " " + o.name));
                }
            }
            lista.Sort((a, b) => b.Item1.CompareTo(a.Item1));
            long total = 0;
            foreach (var (s, _) in lista) total += s;
            sb.Append($"total {total / 1e6:F1} MB em memória | ");
            for (int i = 0; i < Mathf.Min(25, lista.Count); i++) sb.Append($"{lista[i].Item1 / 1e6:F2} {lista[i].Item2} | ");
            return sb.ToString();
        }
    }
}
