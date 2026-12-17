using UnityEngine; using UnityEngine.Profiling; using System.Linq;
public static class Script { public static string Run() {
  var rts = Resources.FindObjectsOfTypeAll<RenderTexture>().Select(t => (t, m: Profiler.GetRuntimeMemorySizeLong(t))).ToList();
  return string.Join(" | ", rts.GroupBy(x => System.Text.RegularExpressions.Regex.Replace(x.t.name, @"[\d_]+$", "") + $"[{x.t.width}x{x.t.height}]").Select(g => (g.Key, mb: g.Sum(x => x.m) >> 20, n: g.Count())).OrderByDescending(x => x.mb).Take(15).Select(g => $"{g.Key} x{g.n} {g.mb}MB")); } }
