// 16/10/2026: o que existe perto da porta usada como casa (−11,9; 55) e onde ficam as portas/objetos da G129 e da oficina
using UnityEngine; using System.Linq;
public static class Script { public static string Run() {
  var s = "";
  var todos = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None);
  foreach (var t in todos.Where(t => t.name.Contains("G129") || t.name.ToLower().Contains("oficina")).Take(40))
    s += $"{t.name} @ {t.position} pai={(t.parent ? t.parent.name : "-")} | ";
  return s; } }
