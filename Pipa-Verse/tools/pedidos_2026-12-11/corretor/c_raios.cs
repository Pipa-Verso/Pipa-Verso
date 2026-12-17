// raio máximo por ângulo (bins de 15°) de cada submalha da LN_R1_Q2_4_LOD0 em volta do centro da ponta redonda
using UnityEngine; using System.Linq; using System.Text;
public static class Script { public static string Run() { var go = Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None).First(r => r.name == "LN_R1_Q2_4_LOD0");
  var m = go.GetComponent<MeshFilter>().sharedMesh; var W = go.transform.localToWorldMatrix; var v = m.vertices.Select(p => W.MultiplyPoint3x4(p)).ToArray();
  var cu = m.GetIndices(1).Distinct().Select(i => v[i]).Where(p => p.x > 148).ToList(); float zmin = cu.Min(p => p.z), zmax = cu.Max(p => p.z), xmax = cu.Max(p => p.x);
  var C = new Vector2(xmax - (zmax - zmin) / 2f, (zmin + zmax) / 2f); var sb = new StringBuilder($"guia z {zmin:F2}..{zmax:F2} xmax {xmax:F2} centro {C} | ");
  for (int s = 0; s < 4; s++) { var ps = m.GetIndices(s).Distinct().Select(i => v[i]).Where(p => p.x > C.x).ToList(); sb.Append($"s{s}: ");
    for (int b = -6; b < 6; b++) { float a0 = b * 15f, a1 = a0 + 15f; var r = ps.Select(p => new Vector2(p.x - C.x, p.z - C.y)).Where(d => { float ang = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg; return ang >= a0 && ang < a1; }).Select(d => d.magnitude).DefaultIfEmpty(0).Max(); sb.Append($"{a0:0}:{r:F1} "); } sb.Append("| "); }
  return sb.ToString(); } }
