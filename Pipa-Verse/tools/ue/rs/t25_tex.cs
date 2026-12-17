// t25 (12/11): em Play, só leitura — por prédio do Centro: nomes dos materiais/texturas principais (para achar o de tijolo com venezianas)
using UnityEngine; using System.Linq; using System.Text; using System.Collections.Generic;
public static class Script { public static string Run() {
  var centro = GameObject.Find("ReeloCityBairros/Bairro_Centro"); if (centro == null) return "sem Bairro_Centro";
  var sb = new StringBuilder();
  void Um(Transform t) {
    var rs = t.GetComponentsInChildren<MeshRenderer>(true).Where(r => !r.name.EndsWith("_LOD1")).ToArray(); if (rs.Length == 0) return;
    var d = new HashSet<string>();
    foreach (var r in rs) foreach (var m in r.sharedMaterials) { if (!m) continue; Texture tx = null;
      foreach (var p in new[] { "baseColorTexture", "_BaseMap", "_MainTex" }) if (m.HasProperty(p) && m.GetTexture(p)) { tx = m.GetTexture(p); break; }
      d.Add(m.name + (tx ? "[" + tx.name + "]" : "")); if (d.Count > 12) break; }
    sb.AppendLine(t.name + "\t" + string.Join(" , ", d));
  }
  foreach (Transform t in centro.transform) {
    if (t.name == "PrediosNovos" || t.name == "PrediosReais") foreach (Transform k in t) Um(k);
    else if (t.name.StartsWith("Predio") || t.name.StartsWith("Torre")) Um(t);
  }
  System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/agentes_12-11/t25_predios/tex.txt", sb.ToString()); return "ok";
} }
