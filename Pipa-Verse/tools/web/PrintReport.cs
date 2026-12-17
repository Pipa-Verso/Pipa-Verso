#if UNITY_EDITOR
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditorInternal;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace PipaVerse.Web
{
    public static class PrintReport
    {
        public static void Run()
        {
            var r = InternalEditorUtility.LoadSerializedFileAndForget("Library/LastBuild.buildreport").OfType<BuildReport>().FirstOrDefault();
            if (r == null) { Debug.Log("No report"); return; }
            var sa1 = r.packedAssets.FirstOrDefault(p => p.shortPath.Contains("sharedassets1"));
            var res = r.packedAssets.FirstOrDefault(p => p.shortPath.Contains("resources.assets"));
            var sb = new StringBuilder();
            if (sa1 != null)
            {
                sb.AppendLine($"=== sharedassets1 total: {sa1.contents.Sum(c => (long)c.packedSize) / 1048576f:F1} MB in {sa1.contents.Length} items ===");
                foreach (var g in sa1.contents.GroupBy(c => c.type != null ? c.type.Name : "?").OrderByDescending(g => g.Sum(c => (long)c.packedSize)))
                    sb.AppendLine($"TIPO {g.Sum(c => (long)c.packedSize) / 1048576f,8:F1} MB  {g.Count(),6}  {g.Key}");
                foreach (var g in sa1.contents.GroupBy(c => string.Join("/", (c.sourceAssetPath ?? "").Split('/').Take(4))).OrderByDescending(g => g.Sum(c => (long)c.packedSize)).Take(25))
                    sb.AppendLine($"PASTA {g.Sum(c => (long)c.packedSize) / 1048576f,8:F1} MB  {g.Key}");
                foreach (var c in sa1.contents.OrderByDescending(c => c.packedSize).Take(35))
                    sb.AppendLine($"ITEM {c.packedSize / 1048576f,8:F2} MB  [{c.type?.Name}]  {c.sourceAssetPath}");
            }
            if (res != null)
            {
                sb.AppendLine();
                sb.AppendLine($"=== resources.assets total: {res.contents.Sum(c => (long)c.packedSize) / 1048576f:F1} MB in {res.contents.Length} items ===");
                foreach (var g in res.contents.GroupBy(c => c.type != null ? c.type.Name : "?").OrderByDescending(g => g.Sum(c => (long)c.packedSize)))
                    sb.AppendLine($"TIPO {g.Sum(c => (long)c.packedSize) / 1048576f,8:F1} MB  {g.Count(),6}  {g.Key}");
                foreach (var g in res.contents.GroupBy(c => string.Join("/", (c.sourceAssetPath ?? "").Split('/').Take(4))).OrderByDescending(g => g.Sum(c => (long)c.packedSize)).Take(25))
                    sb.AppendLine($"PASTA {g.Sum(c => (long)c.packedSize) / 1048576f,8:F1} MB  {g.Key}");
                foreach (var c in res.contents.OrderByDescending(c => c.packedSize).Take(35))
                    sb.AppendLine($"ITEM {c.packedSize / 1048576f,8:F2} MB  [{c.type?.Name}]  {c.sourceAssetPath}");
            }
            File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/web/detailed_report.txt", sb.ToString());
            Debug.Log("[WebReport] Done!");
        }
    }
}
#endif
