using UnityEngine; using UnityEngine.Profiling; using System.Linq;
public static class Script { public static string Run() {
  long tex = 0; foreach (var t in Resources.FindObjectsOfTypeAll<Texture>()) tex += Profiler.GetRuntimeMemorySizeLong(t);
  long mesh = 0; int nm = 0; foreach (var m in Resources.FindObjectsOfTypeAll<Mesh>()) { mesh += Profiler.GetRuntimeMemorySizeLong(m); nm++; }
  var top = Resources.FindObjectsOfTypeAll<Texture>().OrderByDescending(t => Profiler.GetRuntimeMemorySizeLong(t)).Take(8).Select(t => $"{t.name} {Profiler.GetRuntimeMemorySizeLong(t) / 1048576}MB");
  return $"GPU {SystemInfo.graphicsDeviceName} VRAM {SystemInfo.graphicsMemorySize} MB api {SystemInfo.graphicsDeviceType}; texturas {tex / 1048576} MB; malhas {nm} = {mesh / 1048576} MB; maiores: {string.Join(", ", top)}";
} }
