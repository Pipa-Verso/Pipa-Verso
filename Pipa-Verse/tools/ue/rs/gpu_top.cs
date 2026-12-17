using UnityEngine; using UnityEngine.Profiling; using System.Linq; using System.Collections.Generic;
public static class Script { public static string Run() {
  var mats = Resources.FindObjectsOfTypeAll<Material>(); var uso = new Dictionary<Texture, string>();
  foreach (var m in mats) foreach (var p in m.GetTexturePropertyNames()) { var t = m.GetTexture(p); if (t && !uso.ContainsKey(t)) uso[t] = m.name; }
  var l = Resources.FindObjectsOfTypeAll<Texture>().Select(t => (t, mb: Profiler.GetRuntimeMemorySizeLong(t) / 1048576f)).OrderByDescending(x => x.mb).Take(40);
  return string.Join("\n", l.Select(x => $"{x.mb:F0}MB '{x.t.name}' {x.t.GetType().Name} {x.t.width}x{x.t.height} {(x.t is Texture2D t2 ? t2.format.ToString() + " mips" + t2.mipmapCount + " str" + t2.streamingMipmaps : x.t is RenderTexture rt ? rt.format + " d" + rt.depth : "")} mat:{(uso.TryGetValue(x.t, out var m) ? m : "-")} hide:{x.t.hideFlags}"));
} }
