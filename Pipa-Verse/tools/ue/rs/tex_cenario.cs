using UnityEngine; using UnityEngine.Profiling; using UnityEditor; using System.Linq;
public static class Script { public static string Run() {
  var ts = Resources.FindObjectsOfTypeAll<Texture2D>().Where(t => AssetDatabase.GetAssetPath(t).StartsWith("Assets/PipaVerse/Cenario/ReeloCity") || AssetDatabase.GetAssetPath(t).StartsWith("Assets/PipaVerse/Texturas")).Select(t => (t, m: Profiler.GetRuntimeMemorySizeLong(t))).OrderByDescending(x => x.m).Take(20);
  return string.Join(" | ", ts.Select(x => $"{System.IO.Path.GetFileName(AssetDatabase.GetAssetPath(x.t))}:{x.t.name}[{x.t.width}x{x.t.height} {x.t.format}] {x.m >> 20}MB")); } }
