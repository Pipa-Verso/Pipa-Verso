// 21/10/2026 T26: só leitura — posição de objetos por nome
using UnityEngine; using System.Linq;
public static class Script { public static string Run() {
  var s = ""; foreach (var g in Object.FindObjectsByType<Transform>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).Where(t => { var n = t.name.ToLower(); return (n.Contains("skate") || n.Contains("bicicletaria") || n.StartsWith("pf_shop")) && t.parent && !t.parent.name.ToLower().Contains("skate"); }).Take(40))
    s += g.name + " @" + g.position.ToString("F1") + " | "; return s; } }
