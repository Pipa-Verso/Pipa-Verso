// agente X: LODs (renderers e materiais) de um LODGroup pelo nome (X_nome.txt)
using System.Text; using UnityEngine;
public static class Script {
  public static string Run() {
    var nome = System.IO.File.ReadAllText("D:/Pipa Verse/Pipa-Verse/tools/agentes_2026-11-05/X_setores/X_nome.txt").Trim();
    var sb = new StringBuilder();
    foreach (var g in Object.FindObjectsByType<LODGroup>(FindObjectsInactive.Include, FindObjectsSortMode.None)) {
      if (g.name != nome) continue;
      var l = g.GetLODs();
      for (int i = 0; i < l.Length; i++) { sb.Append($"LOD{i} h={l[i].screenRelativeTransitionHeight:F4}: ");
        foreach (var r in l[i].renderers) { if (!r) continue; var mf = r.GetComponent<MeshFilter>(); sb.Append($"{r.name}({(mf && mf.sharedMesh ? mf.sharedMesh.name : "-")})["); foreach (var m in r.sharedMaterials) sb.Append(m ? m.name + "," : "null,"); sb.Append("] "); }
        sb.Append("\n"); }
      break;
    }
    return sb.ToString();
  }
}
