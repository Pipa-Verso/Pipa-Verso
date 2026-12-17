using UnityEngine; using UnityEngine.Profiling; using System.Linq;
public static class Script { public static string Run() { if (!Application.isPlaying) return "fora";
  var rts = Resources.FindObjectsOfTypeAll<RenderTexture>();
  var g = rts.GroupBy(t => $"{t.width}x{t.height} {t.format} mip={t.useMipMap} {(t.name.Length > 24 ? t.name.Substring(0, 24) : t.name)}").Select(k => new { k.Key, n = k.Count(), mb = k.Sum(t => Profiler.GetRuntimeMemorySizeLong(t)) >> 20 }).OrderByDescending(x => x.mb).Take(8);
  return string.Join(" | ", g.Select(x => $"{x.Key}: {x.n} = {x.mb} MB")); } }
