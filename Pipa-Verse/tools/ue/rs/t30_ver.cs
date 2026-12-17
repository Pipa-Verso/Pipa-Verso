using UnityEngine; using System.Text; using System.Linq;
public static class Script { public static string Run() { var sb = new StringBuilder();
  foreach (var n in "@ARG@".Split('|')) { var g = GameObject.Find(n); if (!g) { sb.AppendLine("NAO " + n); continue; }
    sb.AppendLine("## " + n + " pos=" + g.transform.position.ToString("F2") + " rot=" + g.transform.eulerAngles.ToString("F1"));
    foreach (var r in g.GetComponentsInChildren<Renderer>(true)) { var b = r.bounds; var p = r.transform; string cam = ""; while (p && p != g.transform) { cam = p.name + "/" + cam; p = p.parent; }
      sb.AppendLine($"  R {cam} en={r.enabled} at={r.gameObject.activeInHierarchy} up={r.transform.up.y:F2} b=({b.min.x:F1},{b.min.y:F2},{b.min.z:F1})..({b.max.x:F1},{b.max.y:F2},{b.max.z:F1})"); }
    var lg = g.GetComponentInChildren<LODGroup>(); if (lg) { var lods = lg.GetLODs(); for (int i = 0; i < lods.Length; i++) sb.AppendLine($"  LOD{i} h={lods[i].screenRelativeTransitionHeight:F3} n={lods[i].renderers.Length} " + string.Join(",", lods[i].renderers.Where(x=>x).Take(3).Select(x=>x.name))); }
  }
  System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/agentes_29-10/predios/ver.txt", sb.ToString()); return "ok"; } }
