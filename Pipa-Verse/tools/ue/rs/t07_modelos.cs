using UnityEngine; using UnityEditor; using System.Linq; using System.Text; using System.Text.RegularExpressions;
public static class Script { public static string Run() {
  var sb = new StringBuilder(); var cn = GameObject.Find("ReeloCityBairros").transform.Find("CasasNovas");
  foreach (Transform g in cn) {
    var grupos = g.Cast<Transform>().GroupBy(t => Regex.Replace(t.name, @"^CasaNova_[A-Za-z]+_\d+_", "")).OrderBy(x=>x.Key);
    sb.AppendLine(g.name + ": " + string.Join(", ", grupos.Select(x => x.Key + "×" + x.Count())));
  }
  var t0 = cn.Find("Quadras").GetChild(0); sb.AppendLine("ex: " + t0.name + " comps=" + string.Join(",", t0.GetComponents<Component>().Select(c=>c.GetType().Name)) + " filhos=" + string.Join(",", t0.Cast<Transform>().Select(c=>c.name + "[" + string.Join("/", c.GetComponents<Component>().Select(k=>k.GetType().Name)) + "]")));
  return sb.ToString();
}}
