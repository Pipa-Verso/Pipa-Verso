using UnityEngine; using UnityEngine.Profiling; using UnityEditor; using System.Linq;
public static class Script { public static string Run() {
  var ms = Resources.FindObjectsOfTypeAll<Mesh>().Select(m => (m, s: Profiler.GetRuntimeMemorySizeLong(m))).OrderByDescending(x => x.s).ToList();
  var porPasta = ms.GroupBy(x => { var p = AssetDatabase.GetAssetPath(x.m); return string.IsNullOrEmpty(p) ? "(runtime/cena)" : System.IO.Path.GetDirectoryName(p); }).Select(g => (g.Key, g.Sum(x => x.s))).OrderByDescending(x => x.Item2).Take(10);
  var im = Resources.FindObjectsOfTypeAll<Texture>().First(t => t.name == "image_0");
  return string.Join(" | ", ms.Take(10).Select(x => $"{x.m.name} {x.s / 1048576}MB v{x.m.vertexCount}")) + " || pastas: " + string.Join(" | ", porPasta.Select(p => $"{p.Key} {p.Item2 / 1048576}MB")) + $" || image_0 {im.width}x{im.height} {AssetDatabase.GetAssetPath(im)}";
} }
