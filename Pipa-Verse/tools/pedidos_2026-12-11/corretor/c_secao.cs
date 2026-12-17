// Pedido 11/12 item 8: seção da rua LN_R1_Q2_4_LOD0 — triângulos cujo centro está a menos de 0,3 m do plano perpendicular ao eixo (23,2°)
// no ponto ARG "x;z": distância lateral, altura, submalha (material) e normal
using UnityEngine; using System.Linq; using System.Text; using System.Globalization;
public static class Script { public static string Run() { var ci = CultureInfo.InvariantCulture; var a = "@ARG@".Split(';').Select(s => float.Parse(s, ci)).ToArray(); var P = new Vector3(a[0], 0, a[1]);
  var D = new Vector3(Mathf.Cos(23.2f * Mathf.Deg2Rad), 0, Mathf.Sin(23.2f * Mathf.Deg2Rad)); var Wd = new Vector3(-D.z, 0, D.x);
  var go = Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None).First(x => x.name == "LN_R1_Q2_4_LOD0"); var m = go.GetComponent<MeshFilter>().sharedMesh; var W = go.transform.localToWorldMatrix; var w = m.vertices.Select(p => W.MultiplyPoint3x4(p)).ToArray();
  var sb = new StringBuilder(); var mats = go.sharedMaterials;
  for (int k = 0; k < m.subMeshCount; k++) { var t = m.GetTriangles(k); var lin = new System.Collections.Generic.List<string>();
    for (int i = 0; i < t.Length; i += 3) { var c = (w[t[i]] + w[t[i+1]] + w[t[i+2]]) / 3f; var d = c - P; d.y = 0; if (Mathf.Abs(Vector3.Dot(d, D)) > 0.3f) continue; float lat = Vector3.Dot(d, Wd); var n = Vector3.Cross(w[t[i+1]] - w[t[i]], w[t[i+2]] - w[t[i]]).normalized;
      float l0 = new[]{ w[t[i]], w[t[i+1]], w[t[i+2]] }.Min(q => Vector3.Dot(q - P, Wd)), l1 = new[]{ w[t[i]], w[t[i+1]], w[t[i+2]] }.Max(q => Vector3.Dot(q - P, Wd)); float y0 = new[]{ w[t[i]], w[t[i+1]], w[t[i+2]] }.Min(q => q.y), y1 = new[]{ w[t[i]], w[t[i+1]], w[t[i+2]] }.Max(q => q.y);
      lin.Add($"lat {l0:F2}..{l1:F2} y {y0:F2}..{y1:F2} n.y {n.y:F2}"); }
    sb.Append($"[{k} {mats[k].name}] " + string.Join(" | ", lin.Distinct().OrderBy(s => s).Take(14)) + "\n"); }
  return sb.ToString(); } }
