using UnityEngine; using System.Linq; using System.Text;
public static class Script { public static string Run() {
  var sb = new StringBuilder(); var c = GameObject.Find("ReeloCityBairros/Bairro_Centro"); if (!c) return "sem Bairro_Centro";
  var t3 = c.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name.StartsWith("Torre_T3"));
  sb.AppendLine("T3: " + (t3 ? t3.name + " pai=" + t3.parent.name + " filhos=" + string.Join(" | ", t3.GetComponentsInChildren<Transform>(true).Select(t => t.name + (t.GetComponent<MeshFilter>() ? "[" + t.GetComponent<MeshFilter>().sharedMesh?.name + "; " + string.Join(",", t.GetComponent<MeshRenderer>().sharedMaterials.Select(m => m ? m.name : "-")) + "; col=" + (t.GetComponent<Collider>()?.GetType().Name ?? "-") + "]" : ""))) : "?"));
  var esc = c.GetComponentsInChildren<Transform>(true).Where(t => t.name.StartsWith("EscadaMao")).ToList();
  sb.AppendLine("EscadaMao no Centro: " + esc.Count + " ex: " + string.Join(", ", esc.Take(5).Select(t => t.name + "@" + t.position + " pai=" + t.parent.name)));
  sb.AppendLine("torres: " + string.Join(", ", c.GetComponentsInChildren<Transform>(true).Where(t => t.name.StartsWith("Torre_T")).Select(t => t.name + "@" + t.position)));
  return sb.ToString();
} }
