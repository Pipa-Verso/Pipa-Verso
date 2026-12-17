using UnityEngine; using UnityEngine.Profiling; using UnityEditor; using System.Linq;
public static class Script { public static string Run() {
  var ts = Resources.FindObjectsOfTypeAll<Texture>().Select(t => (t, m: Profiler.GetRuntimeMemorySizeLong(t))).OrderByDescending(x => x.m).ToList();
  var grupos = ts.GroupBy(x => { var p = AssetDatabase.GetAssetPath(x.t); if (string.IsNullOrEmpty(p)) return x.t.name.Contains("AlbedoTransparency") || x.t.name.Contains("Normal") || x.t.name.Contains("MetallicSmoothness") || x.t.name.Contains("RGBAMask") || x.t.name.StartsWith("fosco_") || x.t.name.Contains("tecido") ? "Genies(runtime)" : (x.t is RenderTexture ? "RenderTexture" : "runtime:outros"); var parts = p.Split('/'); return string.Join("/", parts.Take(Mathf.Min(4, parts.Length - 1))); })
    .Select(g => (g.Key, mb: g.Sum(x => x.m) >> 20, n: g.Count())).OrderByDescending(x => x.mb).Take(14);
  return string.Join(" | ", grupos.Select(g => $"{g.Key}: {g.mb} MB ({g.n})")) + " ## maiores: " + string.Join(", ", ts.Take(10).Select(x => $"{x.t.name}[{x.t.width}x{x.t.height}] {x.m >> 20}MB"));
} }
