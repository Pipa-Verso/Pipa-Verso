using UnityEngine; using UnityEditor; using System.Linq;
public static class Script { public static string Run() {
  var s = ""; var vistos = new System.Collections.Generic.HashSet<string>();
  foreach (var g in AssetDatabase.FindAssets("t:Texture2D")) { var p = AssetDatabase.GUIDToAssetPath(g); if (!(p.EndsWith(".glb") || p.EndsWith(".gltf"))) continue; if (!vistos.Add(p)) continue;
    var ts = AssetDatabase.LoadAllAssetsAtPath(p).OfType<Texture2D>().ToList(); var imp = AssetImporter.GetAtPath(p);
    long tot = ts.Sum(t => (long)t.width * t.height * 4); s += $"{p} [{imp?.GetType().Name}] tex {ts.Count} maior {ts.Max(t => t.width)} fmt {ts.First().format} ~{tot * 4 / 3 / 1048576}MB\n"; }
  return s;
} }
