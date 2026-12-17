// 05/11/2026 agente Z — SÓ LEITURA. Sonda vertical: em cada ponto de Z_casas/sonda.txt ("x z" por linha), lista todas as
// superfícies de malha (qualquer renderer ativo cuja caixa contém o ponto em xz) e os colisores atravessados.
using UnityEngine; using System.Text; using System.Linq; using System.Globalization;
public static class Script {
  public static string Run() {
    var ci = CultureInfo.InvariantCulture; var sb = new StringBuilder();
    var rs = Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).Where(r => r.enabled).ToArray();
    foreach (var l in System.IO.File.ReadAllLines("D:/Pipa Verse/Pipa-Verse/tools/agentes_2026-11-05/Z_casas/sonda.txt")) {
      var a = l.Trim().Split(' '); if (a.Length < 2) continue; float x = float.Parse(a[0], ci), z = float.Parse(a[1], ci);
      sb.AppendLine($"== ({x},{z})");
      foreach (var h in Physics.RaycastAll(new Vector3(x, 300, z), Vector3.down, 400, ~0, QueryTriggerInteraction.Ignore).OrderBy(h => h.distance)) sb.AppendLine($"  COL y={h.point.y:F3} {h.collider.transform.parent?.name}/{h.collider.name}");
      foreach (var r in rs) { var b = r.bounds; if (x < b.min.x || x > b.max.x || z < b.min.z || z > b.max.z) continue; var mf = r.GetComponent<MeshFilter>(); if (!mf || !mf.sharedMesh) continue;
        Vector3[] vs; int[] ts; try { vs = mf.sharedMesh.vertices; ts = mf.sharedMesh.triangles; } catch { continue; } var M = r.transform.localToWorldMatrix;
        var ys = new System.Collections.Generic.List<float>();
        for (int k = 0; k + 2 < ts.Length; k += 3) { Vector3 p0 = M.MultiplyPoint3x4(vs[ts[k]]), p1 = M.MultiplyPoint3x4(vs[ts[k + 1]]), p2 = M.MultiplyPoint3x4(vs[ts[k + 2]]);
          float d = (p1.z - p2.z) * (p0.x - p2.x) + (p2.x - p1.x) * (p0.z - p2.z); if (Mathf.Abs(d) < 1e-9f) continue;
          float w1 = ((p1.z - p2.z) * (x - p2.x) + (p2.x - p1.x) * (z - p2.z)) / d, w2 = ((p2.z - p0.z) * (x - p2.x) + (p0.x - p2.x) * (z - p2.z)) / d, w3 = 1 - w1 - w2;
          if (w1 < -1e-4f || w2 < -1e-4f || w3 < -1e-4f) continue; ys.Add(w1 * p0.y + w2 * p1.y + w3 * p2.y); }
        if (ys.Count > 0) sb.AppendLine($"  MALHA {r.transform.parent?.name}/{r.name} y=[{string.Join(",", ys.Distinct().OrderByDescending(y => y).Take(6).Select(y => y.ToString("F3", ci)))}] lod={(r.transform.parent && r.transform.parent.name=="Longe")}"); }
    }
    return sb.ToString();
  }
}
