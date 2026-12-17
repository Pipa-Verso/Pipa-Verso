// 05/11/2026 agente Z — SÓ LEITURA: para uma unidade, lista as malhas LOD0 e os triângulos mais baixos perto de cada lado da caixa.
using UnityEngine; using System.Text; using System.Linq;
public static class Script {
  public static string Run() {
    var go = GameObject.Find(System.IO.File.ReadAllText("D:/Pipa Verse/Pipa-Verse/tools/agentes_2026-11-05/Z_casas/bordas.txt").Trim()); if (!go) return "nao achou";
    var sb = new StringBuilder(); var rr = go.GetComponentsInChildren<MeshRenderer>(false).Where(r => r.enabled).ToArray(); var b = rr[0].bounds; foreach (var r in rr) b.Encapsulate(r.bounds);
    sb.AppendLine("caixa " + b.min.ToString("F2") + " " + b.max.ToString("F2"));
    foreach (var r in rr) { var mf = r.GetComponent<MeshFilter>(); if (!mf || !mf.sharedMesh) continue; var M = r.transform.localToWorldMatrix; var vs = mf.sharedMesh.vertices.Select(v => M.MultiplyPoint3x4(v)).ToArray(); var ts = mf.sharedMesh.triangles;
      int vert = 0, hor = 0; float ymin = vs.Min(v => v.y);
      for (int k = 0; k + 2 < ts.Length; k += 3) { var n = Vector3.Cross(vs[ts[k+1]] - vs[ts[k]], vs[ts[k+2]] - vs[ts[k]]).normalized; if (Mathf.Min(vs[ts[k]].y, vs[ts[k+1]].y, vs[ts[k+2]].y) > ymin + 0.05f) continue; if (Mathf.Abs(n.y) < 0.3f) vert++; else hor++; }
      sb.AppendLine($"{r.transform.parent?.name}/{r.name} ymin={ymin:F3} caixa={r.bounds.min.ToString("F2")}..{r.bounds.max.ToString("F2")} tri_baixos vert={vert} hor={hor}"); }
    return sb.ToString();
  }
}
