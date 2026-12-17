using UnityEngine; using System.Linq;
public static class Script { public static string Run() {
  var s = new System.Text.StringBuilder();
  var raiz = GameObject.Find("ReeloCityBairros");
  if (raiz != null) foreach (Transform b in raiz.transform) {
    var rs = b.GetComponentsInChildren<Renderer>().Where(r => r.enabled && r.bounds.size.magnitude < 600).ToArray(); if (rs.Length == 0) continue;
    var bb = rs[0].bounds; foreach (var r in rs) bb.Encapsulate(r.bounds);
    s.Append($"{b.name}: x {bb.min.x:F0}..{bb.max.x:F0} z {bb.min.z:F0}..{bb.max.z:F0} pos {b.position:F1}\n");
  }
  foreach (var nome in new[] { "ReeloCity", "ChaoIrregular", "Vila", "Bairro_Vila", "MapaVila" }) {
    var g = GameObject.Find(nome); if (g == null) continue;
    var rs = g.GetComponentsInChildren<Renderer>().Where(r => r.enabled && r.bounds.size.magnitude < 900).ToArray(); if (rs.Length == 0) continue;
    var bb = rs[0].bounds; foreach (var r in rs) bb.Encapsulate(r.bounds);
    s.Append($"{nome}: x {bb.min.x:F0}..{bb.max.x:F0} z {bb.min.z:F0}..{bb.max.z:F0} ({rs.Length} renderers)\n");
  }
  return s.ToString();
} }
