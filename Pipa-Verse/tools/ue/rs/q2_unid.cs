using UnityEngine; using System.Linq; using System.Text;
public static class Script { public static string Run() {
  var sb = new StringBuilder();
  foreach (var n in System.IO.File.ReadAllLines("D:/Pipa Verse/Pipa-Verse/tools/agentes_2026-11-05/Q_casas_flutuando/unid.txt")) {
    var g = GameObject.Find(n); if (!g) { sb.AppendLine("?? " + n); continue; }
    var rs = g.GetComponentsInChildren<Renderer>(true);
    sb.AppendLine($"== {n} pos={g.transform.position} renderers={rs.Length} lodgroups={g.GetComponentsInChildren<LODGroup>(true).Length}");
    foreach (var r in rs.OrderBy(r => r.bounds.min.y).Take(6)) sb.AppendLine($"   {r.name} pai={r.transform.parent.name} ativo={r.gameObject.activeInHierarchy}/{r.enabled} y={r.bounds.min.y:F3}..{r.bounds.max.y:F3} tam={r.bounds.size}");
  }
  return sb.ToString();
} }
