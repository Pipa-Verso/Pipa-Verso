using UnityEngine; using System.Linq; using System.Text;
// 29/10 T31: SÓ LEITURA — caixas (colisores) dos objetos que encostam nos lotes 23, B116, B262
public static class Script { public static string Run() { var sb = new StringBuilder(); var c = GameObject.Find("ReeloCityBairros").transform.Find("Bairro_Centro");
  foreach (var n in new[] { "Palmeira_232", "Arvore_278", "Poste_042", "Arvore_231.001", "Palmeira_458", "Poste_037", "PrediosReais/Predio_Q11_098" }) {
    var t = c.Find(n); if (!t) { sb.Append("NAO " + n + ";"); continue; } var cs = t.GetComponentsInChildren<Collider>(); if (cs.Length == 0) { sb.Append(n + " semcol;"); continue; }
    var b = cs[0].bounds; foreach (var k in cs) b.Encapsulate(k.bounds); sb.Append($"{n}: x {b.min.x:F1}..{b.max.x:F1} y {b.min.y:F1}..{b.max.y:F1} z {b.min.z:F1}..{b.max.z:F1};"); }
  return sb.ToString(); } }
