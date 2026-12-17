using UnityEngine; using System.Linq;
public static class Script { public static string Run() {
  var ds = Object.FindObjectsByType<PipaVerse.Avatares.DigoNovoVisual>(FindObjectsInactive.Include, FindObjectsSortMode.None);
  return string.Join(" | ", ds.Select(d => $"{d.name} ativo={d.gameObject.activeInHierarchy} visual={(d.Visual != null)} motor={(d.Motor ? d.Motor.name : "-")}")) + $" t={Time.time:F1}";
} }
