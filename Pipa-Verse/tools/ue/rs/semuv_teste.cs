// 05/12/2026: confere na cópia PipaVerse-Web quais texturas a regra nova do WebStreamingMip (chãos sem UV) tira do streaming. Só lê.
using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic;
public static class Script { public static string Run() {
  string[] sh = { "PipaVerse/TerrenoMistura", "PipaVerse/ChaoNatural", "PipaVerse/ChaoTerraGrama", "PipaVerse/PisoPraca" };
  var r = new SortedSet<string>(); int mats = 0;
  foreach (var g in AssetDatabase.FindAssets("t:Material", new[] { "Assets" })) {
    var m = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(g));
    if (m == null || m.shader == null || !sh.Contains(m.shader.name)) continue; mats++;
    foreach (var n in m.GetTexturePropertyNames()) { var t = m.GetTexture(n); if (t == null) continue; var p = AssetDatabase.GetAssetPath(t);
      var ti = AssetImporter.GetAtPath(p) as TextureImporter; r.Add(p + " stream=" + (ti != null ? ti.streamingMipmaps.ToString() : "-")); }
  }
  return "materiais " + mats + "\n" + string.Join("\n", r);
} }
