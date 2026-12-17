using UnityEngine; using UnityEngine.Profiling; using System.Linq; using System.Text;
public static class Script { public static string Run() { if (!Application.isPlaying) return "fora";
  var av = Object.FindObjectsByType<PipaVerse.Avatares.AvatarJogador>(FindObjectsSortMode.None).First(a => a.Pronto && a.name.StartsWith("Morador da cidade"));
  var sb = new StringBuilder(av.name + ": ");
  foreach (var r in av.Raiz.GetComponentsInChildren<Renderer>(true)) foreach (var m in r.sharedMaterials) { if (m == null) continue;
    foreach (var p in m.GetTexturePropertyNames()) { var t = m.GetTexture(p); if (t is RenderTexture rt) sb.Append($"[{r.name}/{m.shader.name}/{p}: {rt.dimension} {rt.width}x{rt.height}x{rt.volumeDepth} {rt.graphicsFormat} mips {rt.mipmapCount} {Profiler.GetRuntimeMemorySizeLong(rt) >> 10}KB] "); } }
  return sb.ToString(); } }
