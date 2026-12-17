using UnityEngine; using System.Linq;
public static class Script { public static string Run() {
  var casas = GameObject.Find("ReeloCityBairros").transform.Find("Bairro_Vila/Vila_Casas");
  return string.Join(" | ", Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None)
    .Where(t => t.name.Contains("G131") && t.parent != casas).Select(t => $"{t.name} ativo={t.gameObject.activeInHierarchy} pai={(t.parent ? t.parent.name : "-")}"));
} }
