// T07 v3: leitura pura do estado atual (casas por grupo/região/tipo, Vila na Praça, áreas livres)
using UnityEngine; using UnityEditor; using System.Linq; using System.Text; using System.Collections.Generic; using System.Text.RegularExpressions;
public static class Script {
  static string Cam(Transform t){ string s=t.name; for(var p=t.parent;p;p=p.parent) s=p.name+"/"+s; return s; }
  public static string Run() {
    var sb = new StringBuilder(); var cn = GameObject.Find("ReeloCityBairros").transform.Find("CasasNovas");
    bool NaPraca(Vector3 c) => c.x > 575 && c.x < 990 && c.z > -140 && c.z < 180;
    foreach (Transform g in cn) { sb.Append($"{g.name}: {g.childCount}");
      var tps = g.Cast<Transform>().Where(t=>NaPraca(t.position)).GroupBy(t => Regex.Match(t.name, @"(Praca_Casa\d|Vila_Casa\d|[A-Za-z]+_Casa\d*)").Value).Select(x=>x.Key+"×"+x.Count());
      sb.AppendLine("  naPraca: " + string.Join(",", tps)); }
    // qualquer objeto com Vila_Casa no nome na Praça (fora de CasasNovas também)
    var vila = Object.FindObjectsByType<LODGroup>(FindObjectsSortMode.None).Where(l => Regex.IsMatch(l.name, "Vila_Casa") && NaPraca(l.transform.position)).ToList();
    sb.AppendLine("Vila_Casa na Praça (qualquer grupo): " + vila.Count); foreach (var v in vila.Take(40)) sb.AppendLine("  " + Cam(v.transform) + " @" + v.transform.position.ToString("F1"));
    // Pracas_novas e quarteiroes da praça
    foreach (var c in Object.FindObjectsByType<Collider>(FindObjectsSortMode.None)) { var cm = Cam(c.transform); var b=c.bounds; if (!(b.center.x>560&&b.center.x<1000&&b.center.z>-150&&b.center.z<190)) continue;
      if (cm.Contains("Pracas_novas") || cm.Contains("Quarteirao_") || cm.Contains("Quadras_novas_lotes")) sb.AppendLine($"C {cm} b={b.min.x:F1},{b.min.z:F1}..{b.max.x:F1},{b.max.z:F1} y={b.max.y:F2} tipo={c.GetType().Name}"); }
    // exemplos Praca_Casa1 variantes
    foreach (var g in cn.Find("Praca").Cast<Transform>().GroupBy(t=>Regex.Replace(t.name,@"^CasaNova_[A-Za-z]+_\d+_",""))) { var t=g.First(); sb.AppendLine($"var {g.Key} n={g.Count()} ex={t.name} rot={t.eulerAngles.y:F0} pos={t.position:F1}"); }
    return sb.ToString();
  }
}
