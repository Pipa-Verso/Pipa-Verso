using UnityEngine; using System.IO; using System.Linq;
public static class Script { public static string Run() {
  var raizes = new[] { Application.persistentDataPath, Application.temporaryCachePath, Path.Combine(Application.persistentDataPath, ".."), Caching.currentCacheForWriting.path };
  var s = "persistent " + Application.persistentDataPath + " | ";
  foreach (var r in raizes.Distinct()) { if (!Directory.Exists(r)) continue;
    var achados = Directory.EnumerateFiles(r, "*", SearchOption.AllDirectories).Where(f => f.Contains("0167") || f.ToLower().Contains("malehair")).Take(8);
    foreach (var f in achados) s += f.Replace(r, "…") + $" ({new FileInfo(f).Length / 1024} KB); "; }
  return s; } }
