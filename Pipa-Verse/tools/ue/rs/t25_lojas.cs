using UnityEngine; using UnityEditor; using System.Linq;
public static class Script { public static string Run() {
  var s = "";
  foreach (var g in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None).Where(t => t.name.StartsWith("PF_loja_") || t.name.StartsWith("PF_pista_")))
    s += g.name + " " + g.position + " rotY " + g.eulerAngles.y + " ativo " + g.gameObject.activeInHierarchy + "\n";
  return s;
}}
