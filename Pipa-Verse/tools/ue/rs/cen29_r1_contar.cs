// 29/10/2026 (T25): SÓ LEITURA — vértices atuais de cada quarteirão LN_R1 (LOD0/1/2 e colisor)
using UnityEngine; using System.Text; using System.Linq;
public static class Script { public static string Run() { var sb = new StringBuilder(); var pai = GameObject.Find("MalhaViaria/LN_R1_Ruas"); if (!pai) return "sem LN_R1_Ruas";
  foreach (Transform q in pai.transform) { sb.Append(q.name + ";");
    for (int l = 0; l < 3; l++) { var t = q.Find(q.name + "_LOD" + l); var mf = t ? t.GetComponent<MeshFilter>() : null; sb.Append((mf && mf.sharedMesh ? mf.sharedMesh.vertexCount : -1) + ";"); }
    var mc = q.GetComponent<MeshCollider>() ?? q.GetComponentInChildren<MeshCollider>(); sb.AppendLine("" + (mc && mc.sharedMesh ? mc.sharedMesh.vertexCount : -1)); }
  return sb.ToString(); } }
