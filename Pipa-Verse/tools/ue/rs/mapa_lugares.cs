using UnityEngine; using UnityEditor; using System.Linq; using System.Text; using System.Text.RegularExpressions;
public static class Script { public static string Run() {
  var sb = new StringBuilder();
  var raiz = GameObject.Find("ReeloCityBairros");
  if (raiz) foreach (Transform b in raiz.transform) {
    var rs = b.GetComponentsInChildren<Renderer>(); if (rs.Length == 0) { sb.AppendLine(b.name + " (vazio)"); continue; }
    var bb = rs[0].bounds; foreach (var r in rs) bb.Encapsulate(r.bounds);
    sb.AppendLine($"{b.name} ativo={b.gameObject.activeInHierarchy} centro={bb.center.x:F0},{bb.center.z:F0} tam={bb.size.x:F0}x{bb.size.z:F0} filhos={string.Join("|", b.Cast<Transform>().Take(40).Select(t => t.name))}");
  }
  var rx = new Regex("estatua|lago|portao|portão|arena|campo|campão|igreja|mercado|escola|padaria|hospital|loja|oficina|bar_|quadra|pista|skate|palco|mirante|torre|ponte|praia|fonte|biruta|ponto_onibus|metro|estacao|shopping|feira", RegexOptions.IgnoreCase);
  int n = 0;
  foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)) {
    if (!rx.IsMatch(t.name)) continue; if (t.parent && rx.IsMatch(t.parent.name)) continue;
    if (++n > 220) break; sb.AppendLine($"  {t.name} @ {t.position.x:F0},{t.position.y:F0},{t.position.z:F0}  pai={(t.parent ? t.parent.name : "-")}");
  }
  System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/ue/mapa_lugares.txt", sb.ToString());
  return "ok " + n;
} }
