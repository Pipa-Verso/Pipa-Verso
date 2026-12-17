// 11/11/2026 (pipa-verse-db): só lê — o que o importador gerou para os glb do réu
using UnityEditor; using UnityEngine;
public static class Script { public static string Run() {
  string s = "";
  foreach (var p in new[] { "Assets/PipaVerse/Resources/Reu/reu_pedra.glb", "Assets/PipaVerse/Resources/PipaRealista/Pipa_quadrada_fina_LOD0.glb" }) {
    var main = AssetDatabase.LoadMainAssetAtPath(p);
    var imp = AssetImporter.GetAtPath(p);
    s += $"{p}: main={(main ? main.GetType().Name + ":" + main.name : "NULL")} importer={(imp ? imp.GetType().FullName : "null")} subs=";
    foreach (var o in AssetDatabase.LoadAllAssetsAtPath(p)) s += (o ? o.GetType().Name + ":" + o.name : "null") + ",";
    s += " | ";
  }
  return s;
} }
