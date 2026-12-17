using UnityEngine; using UnityEditor; using System.Linq; using System.Text.RegularExpressions;
public static class Script { public static string Run() {
  var s = "";
  foreach (var r in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects()) {
    s += $"[{r.name}] ativo={r.activeSelf} filhos={r.transform.childCount}\n";
    if (!r.name.StartsWith("ReeloCity")) continue;
    var grupos = r.transform.Cast<Transform>().GroupBy(c => Regex.Replace(c.name, @"_\d+$", "")).Select(g => $"{g.Key} x{g.Count()} ativo={g.First().gameObject.activeSelf}");
    s += "   " + string.Join(" | ", grupos) + "\n";
    foreach (Transform c in r.transform) if (c.name.StartsWith("Bairro_") || c.name.StartsWith("Ruas") || c.name.StartsWith("Chao")) {
      s += $"   {c.name} pos={c.position} ativo={c.gameObject.activeSelf}: " + string.Join(", ", c.Cast<Transform>().GroupBy(g => Regex.Replace(g.name, @"[_.]?\d+$", "")).Select(g => g.Key + (g.Count() > 1 ? "x" + g.Count() : ""))) + "\n";
    }
  }
  return s;
} }
