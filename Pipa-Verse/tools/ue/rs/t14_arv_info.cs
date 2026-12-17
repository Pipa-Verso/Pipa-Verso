using UnityEngine; using System.Linq; using System.Text;
public static class Script { public static string Run() {
  var sb = new StringBuilder();
  foreach (var n in new[]{"ReeloCityBairros/Bairro_Centro/Palmeira_362","ReeloCityBairros/Bairro_Centro/Arvore_278"}) {
    var g = GameObject.Find(n); if (!g) { sb.Append("SEM " + n + " | "); continue; }
    sb.Append($"{n} pos={g.transform.position:F3} rot={g.transform.eulerAngles:F1} filhos={g.transform.childCount} comps={string.Join(",", g.GetComponents<Component>().Select(c => c.GetType().Name))} static={g.isStatic} | ");
    foreach (Transform c in g.transform) sb.Append($"   {c.name} {c.localPosition:F2} | ");
  }
  return sb.ToString();
}}
