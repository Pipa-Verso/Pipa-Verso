using UnityEngine; using System.Linq; using System.Text.RegularExpressions;
public static class Script { public static string Run() {
  var raiz = GameObject.Find("ReeloCityBairros").transform; var s = "";
  var re = new Regex("rua|asfalt|calcad|calçad|passeio|meio.?fio|guia|faixa|tracej|zebra|pista|canteiro|avenida|bulevar|anel|rampa|ciclo", RegexOptions.IgnoreCase);
  foreach (Transform b in raiz) {
    if (!b.name.StartsWith("Bairro_") && !b.name.StartsWith("Rampas")) continue;
    var hits = b.GetComponentsInChildren<MeshRenderer>(true).Where(r => re.IsMatch(r.name) || (r.transform.parent && re.IsMatch(r.transform.parent.name)))
      .GroupBy(r => Regex.Replace(r.name, @"[_.]?\d+$", "")).Select(g => { var bb = g.First().bounds; foreach (var r in g) bb.Encapsulate(r.bounds); return $"{g.Key} x{g.Count()} y{bb.min.y:F2}..{bb.max.y:F2} [{bb.min.x:F0}..{bb.max.x:F0},{bb.min.z:F0}..{bb.max.z:F0}]"; });
    s += b.name + ": " + string.Join(" | ", hits) + "\n";
  }
  return s;
} }
