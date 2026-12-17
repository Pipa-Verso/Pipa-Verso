using UnityEngine; using System.Text;
public static class Script { public static string Run() {
  var sb = new StringBuilder(); int n = 0;
  foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
    if (t.name.StartsWith("carretel_latinha") || t.name.StartsWith("carretel_pet") || t.name.StartsWith("carretel_lata") || t.name.StartsWith("carretel(")) { if (t.parent && t.parent.name == "obj_carretel") continue; n++; if (n < 12) sb.Append($"{t.name}@{t.position:F1} ativo={t.gameObject.activeInHierarchy} pai={(t.parent ? t.parent.name : "-")}; "); }
  return $"n={n} {sb}"; } }
