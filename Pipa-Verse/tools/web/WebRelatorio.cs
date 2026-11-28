#if UNITY_EDITOR
using System.Collections.Generic; using System.IO; using System.Linq; using System.Text; using UnityEditor; using UnityEditor.Build.Reporting; using UnityEditorInternal; using UnityEngine;
namespace PipaVerse.Web
{
    /// <summary>Lê Library/LastBuild.buildreport: o que entrou no build Web, por tipo, pasta e item.</summary>
    public static class WebRelatorio
    {
        public static void Ler()
        {
            var r = InternalEditorUtility.LoadSerializedFileAndForget("Library/LastBuild.buildreport").OfType<BuildReport>().FirstOrDefault();
            var sb = new StringBuilder();
            if (r == null) { sb.AppendLine("sem relatório"); }
            else
            {
                var itens = r.packedAssets.SelectMany(p => p.contents.Select(c => (arq: p.shortPath, c.sourceAssetPath, tipo: c.type != null ? c.type.Name : "?", tam: (long)c.packedSize))).ToList();
                sb.AppendLine($"total {itens.Sum(x => x.tam) / 1048576f:F0} MB em {itens.Count} objetos");
                foreach (var g in itens.GroupBy(x => x.arq).OrderByDescending(g => g.Sum(x => x.tam))) sb.AppendLine($"ARQ {g.Sum(x => x.tam) / 1048576f,8:F0} MB  {g.Key}");
                foreach (var g in itens.GroupBy(x => x.tipo).OrderByDescending(g => g.Sum(x => x.tam)).Take(12)) sb.AppendLine($"TIPO {g.Sum(x => x.tam) / 1048576f,8:F0} MB  {g.Count(),6}  {g.Key}");
                foreach (var g in itens.GroupBy(x => string.Join("/", (x.sourceAssetPath ?? "").Split('/').Take(4))).OrderByDescending(g => g.Sum(x => x.tam)).Take(30)) sb.AppendLine($"PASTA {g.Sum(x => x.tam) / 1048576f,8:F0} MB  {g.Key}");
                foreach (var g in itens.Where(x => x.tipo == "Mesh").GroupBy(x => string.Join("/", (x.sourceAssetPath ?? "").Split('/').Take(5))).OrderByDescending(g => g.Sum(x => x.tam)).Take(40)) sb.AppendLine($"MALHA {g.Sum(x => x.tam) / 1048576f,8:F0} MB  {g.Count(),6}  {g.Key}");
                sb.AppendLine($"MALHA por tamanho: " + string.Join("  ", new long[] { 10000, 100000, 1000000, 10000000, long.MaxValue }.Select((lim, i) => { long ini = i == 0 ? 0 : new long[] { 0, 10000, 100000, 1000000, 10000000 }[i]; var q = itens.Where(x => x.tipo == "Mesh" && x.tam >= ini && x.tam < lim); return $"<{lim / 1000}KB: {q.Count()} = {q.Sum(x => x.tam) / 1048576f:F0} MB"; })));
                foreach (var g in itens.Where(x => x.tipo == "Texture2D").GroupBy(x => string.Join("/", (x.sourceAssetPath ?? "").Split('/').Take(5))).OrderByDescending(g => g.Sum(x => x.tam)).Take(25)) sb.AppendLine($"TEXPASTA {g.Sum(x => x.tam) / 1048576f,8:F0} MB  {g.Count(),6}  {g.Key}");
                foreach (var g in itens.Where(x => x.tipo == "Texture2D").GroupBy(x => x.sourceAssetPath).OrderByDescending(g => g.Sum(x => x.tam)).Take(30)) sb.AppendLine($"TEX {g.Sum(x => x.tam) / 1048576f,8:F1} MB  {g.Count(),4}  {g.Key}");
                foreach (var g in itens.Where(x => x.tipo == "Mesh").GroupBy(x => string.Join("/", (x.sourceAssetPath ?? "").Split('/').Take(5))).OrderByDescending(g => g.Sum(x => x.tam)).Take(30)) sb.AppendLine($"MALHAPASTA {g.Sum(x => x.tam) / 1048576f,8:F0} MB  {g.Count(),6}  {g.Key}");
                foreach (var g in itens.GroupBy(x => x.sourceAssetPath + " [" + x.tipo + "]").OrderByDescending(g => g.Sum(x => x.tam)).Take(60)) sb.AppendLine($"ITEM {g.Sum(x => x.tam) / 1048576f,8:F1} MB  {g.Key}");
            }
            File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/web/relatorio_conteudo.txt", sb.ToString());
        }
    }
}
#endif
