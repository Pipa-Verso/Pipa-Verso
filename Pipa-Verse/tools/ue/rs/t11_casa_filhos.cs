// T11 SÓ LEITURA: filhos e materiais das casas-modelo Vila_Casa1/2/3 (para achar a frente/porta)
using UnityEngine; using System.Linq; using System;
public static class Script { public static string Run() { var sb = new System.Text.StringBuilder();
  var cn = GameObject.Find("ReeloCityBairros/CasasNovas");
  foreach (var nome in new[] { "Vila_Casa3" }) {
    var t = cn.GetComponentsInChildren<Transform>().First(x => x.parent && x.parent.parent == cn.transform && x.name.EndsWith(nome) || x.parent && x.parent.parent == cn.transform && x.name.Contains(nome + "_"));
    sb.Append($"{t.name} rot {t.eulerAngles} esc {t.localScale}: ");
    foreach (var r in t.GetComponentsInChildren<Renderer>()) { var c = t.InverseTransformPoint(r.bounds.center); var s = r.bounds.size; sb.Append(FormattableString.Invariant($"[{r.name} c({c.x:F1} {c.y:F1} {c.z:F1}) s({s.x:F1} {s.y:F1} {s.z:F1})] ")); }
    sb.Append("\n"); }
  return sb.ToString(); } }
