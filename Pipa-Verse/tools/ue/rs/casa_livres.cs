// 16/10/2026: portas de casas perto do Digo (G125) e o que já está ocupado (pontos do mapa, placas, moradores com loja)
using UnityEngine; using System.Linq; using System.Collections.Generic;
public static class Script { public static string Run() {
  var todos = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None);
  var digo = new Vector3(-22.7f, 0, 52.3f);
  var pois = todos.Where(t => t.parent != null && (t.parent.name == "Pois" || t.parent.name == "Pontos")).Select(t => t.name + "@" + new Vector2(t.position.x, t.position.z)).Distinct().ToList();
  var portas = todos.Where(t => t.name.StartsWith("Casa_G") && t.name.Contains("_Porta")).ToList();
  var s = "PORTAS: ";
  foreach (var g in portas.GroupBy(t => t.name.Split('_')[1]).OrderBy(g => Vector3.Distance(Flat(g.First().position), digo)).Take(16)) {
    var p = g.First().position; var placa = todos.Any(t => t.name.StartsWith("Casa_" + g.Key + "_Placa"));
    s += $"{g.Key} porta({p.x:0.0};{p.z:0.0}) d={Vector3.Distance(Flat(p), digo):0} placa={placa} n={g.Count()} | ";
  }
  return s + " POIS: " + string.Join(", ", pois.Where(x => { var a = x.Split('@')[1].Trim('(', ')').Split(','); float px = float.Parse(a[0], System.Globalization.CultureInfo.InvariantCulture), pz = float.Parse(a[1], System.Globalization.CultureInfo.InvariantCulture); return Vector2.Distance(new Vector2(px, pz), new Vector2(digo.x, digo.z)) < 70; }));
  } static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0, v.z); }
