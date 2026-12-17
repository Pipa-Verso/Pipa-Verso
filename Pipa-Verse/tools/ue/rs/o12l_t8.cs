// O12L (15/11): só lê. T8_Recepcao: colisores e renderers (caixas) e o asfalto em volta.
using UnityEngine; using UnityEditor; using System.Linq; using System.Text;
public static class Script { public static string Run() { var sb = new StringBuilder();
  foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None).Where(t => t.name.StartsWith("T8_"))) {
    var c = t.GetComponent<Collider>(); var r = t.GetComponent<Renderer>();
    sb.Append($"{t.name} pai {t.parent?.name} ativo {t.gameObject.activeInHierarchy} col {(c ? c.GetType().Name + " " + c.bounds.min.ToString("F2") + ".." + c.bounds.max.ToString("F2") : "-")} rend {(r ? r.bounds.min.ToString("F2") + ".." + r.bounds.max.ToString("F2") : "-")}\n"); }
  return sb.ToString(); } }
