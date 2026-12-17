// t25 (12/11): em Play, só leitura — por prédio do Centro: shaders e modo de culling dos materiais (LOD0 e LOD1)
using UnityEngine; using System.Linq; using System.Text; using System.Collections.Generic;
public static class Script { public static string Run() {
  var centro = GameObject.Find("ReeloCityBairros/Bairro_Centro"); if (centro == null) return "sem Bairro_Centro";
  var sb = new StringBuilder();
  string Cull(Material m) { foreach (var p in new[] { "_Cull", "_CullMode", "_Culling" }) if (m.HasProperty(p)) return p + "=" + m.GetFloat(p); return "?"; }
  void Um(Transform t) {
    var rs = t.GetComponentsInChildren<MeshRenderer>(true); if (rs.Length == 0) return;
    var d = new Dictionary<string, int>();
    foreach (var r in rs) foreach (var m in r.sharedMaterials) { if (!m) continue; var k = (r.name.EndsWith("_LOD1") ? "L1 " : "L0 ") + m.shader.name + " " + Cull(m); d[k] = d.TryGetValue(k, out var n) ? n + 1 : 1; }
    sb.AppendLine(t.name + "\t" + string.Join(" | ", d.Select(kv => kv.Key + " x" + kv.Value)));
  }
  foreach (Transform t in centro.transform) {
    if (t.name == "PrediosNovos" || t.name == "PrediosReais") foreach (Transform k in t) Um(k);
    else if (t.name.StartsWith("Predio") || t.name.StartsWith("Torre")) Um(t);
  }
  System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/agentes_12-11/t25_predios/mats.txt", sb.ToString()); return "ok";
} }
