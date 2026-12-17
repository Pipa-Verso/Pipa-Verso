using UnityEngine; using UnityEngine.Profiling; using System.Linq;
public static class Script { public static string Run() { if (!Application.isPlaying) return "fora";
  var rts = Resources.FindObjectsOfTypeAll<RenderTexture>(); long rt = rts.Sum(t => Profiler.GetRuntimeMemorySizeLong(t));
  var grandes = Resources.FindObjectsOfTypeAll<Texture2D>().OrderByDescending(t => Profiler.GetRuntimeMemorySizeLong(t)).Take(6).Select(t => $"{t.name} {t.width}x{t.height} {Profiler.GetRuntimeMemorySizeLong(t) >> 20}MB");
  return $"placa {SystemInfo.graphicsDeviceName} {SystemInfo.graphicsMemorySize} MB | driver {Profiler.GetAllocatedMemoryForGraphicsDriver() >> 20} MB | RenderTextures {rts.Length} = {rt >> 20} MB | quadro {Time.smoothDeltaTime * 1000:F0} ms | maiores: " + string.Join("; ", grandes); } }
