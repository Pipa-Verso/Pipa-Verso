// [19/10/2026] Rede elétrica — levantamento dos nomes de postes/fios/trafos na cena (só lê).
using UnityEngine; using System.Linq;
public static class Script { public static string Run() {
  var play = Application.isPlaying ? "PLAY " : "EDIT ";
  var ts = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None);
  var nomes = ts.Where(t => { var l = t.name.ToLower(); return l.Contains("poste") || l.Contains("fio") || l.Contains("ramal") || l.Contains("cabo") || l.Contains("trafo") || l.Contains("energia") || l.Contains("torre_") || l.Contains("transmiss") || l.Contains("streetl") || l.Contains("lamp") || l.Contains("fiacao"); })
    .Select(t => (t.parent ? t.parent.name : "-") + "/" + System.Text.RegularExpressions.Regex.Replace(t.name, @"[\d\.\s_()]+$", "") + (t.gameObject.activeInHierarchy ? "" : "[off]"));
  return play + string.Join("\n", nomes.GroupBy(n => System.Text.RegularExpressions.Regex.Replace(n, @"^[^/]*?(\d+)", "#")).OrderByDescending(g => g.Count()).Take(80).Select(g => g.Key + " x" + g.Count())); } }
