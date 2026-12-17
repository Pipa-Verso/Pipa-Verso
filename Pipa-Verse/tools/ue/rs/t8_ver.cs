using UnityEngine; using UnityEditor; using System.Linq;
public static class Script { public static string Run() {
  var p = "Assets/PipaVerse/PipasModelos/FonteGlb/Raia_chevron_LOD1.glb"; var q = "Assets/PipaVerse/PipasModelos/FonteGlb/Raia_chevron_LOD0.glb";
  var a = AssetDatabase.LoadAllAssetsAtPath(p); var b = AssetDatabase.LoadAllAssetsAtPath(q);
  return $"LOD1: main={AssetDatabase.LoadMainAssetAtPath(p)} imp={AssetImporter.GetAtPath(p)?.GetType().Name} n={a.Length} [{string.Join(",", a.Take(8).Select(x => x.GetType().Name + ":" + x.name))}] | LOD0: main={AssetDatabase.LoadMainAssetAtPath(q)} n={b.Length}";
} }
