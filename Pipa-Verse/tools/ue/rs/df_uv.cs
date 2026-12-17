using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic;
public static class Script { public static string Run() {
  var o = new System.Text.StringBuilder();
  void Med(MeshRenderer r, string mat) {
    var mf = r.GetComponent<MeshFilter>(); var m = mf.sharedMesh; var ms = r.sharedMaterials; var v = m.vertices; var uv = m.uv; var M = r.transform.localToWorldMatrix;
    for (int s = 0; s < m.subMeshCount && s < ms.Length; s++) { if (!ms[s] || ms[s].name != mat) continue;
      var t = m.GetTriangles(s); double aw = 0, au = 0; int n = 0;
      for (int i = 0; i < t.Length; i += 3) { var a = M.MultiplyPoint(v[t[i]]); var b = M.MultiplyPoint(v[t[i+1]]); var c = M.MultiplyPoint(v[t[i+2]]);
        aw += Vector3.Cross(b - a, c - a).magnitude / 2; if (uv.Length > 0) { var p = uv[t[i]]; var q = uv[t[i+1]]; var w = uv[t[i+2]]; au += Mathf.Abs((q.x-p.x)*(w.y-p.y)-(w.x-p.x)*(q.y-p.y)) / 2; } n++; }
      o.AppendLine($"{r.name} sub{s} {mat} tris={n} areaMundo={aw:F0}m2 metros_por_repeticao={(au > 0 ? System.Math.Sqrt(aw / au) : -1):F2} uvs={uv.Length} readable={m.isReadable}"); }
  }
  int k = 0;
  foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None)) {
    var ns = r.sharedMaterials.Where(x => x).Select(x => x.name).ToArray();
    if (ns.Contains("LN_piso_escuro")) Med(r, "LN_piso_escuro");
    if (ns.Contains("Rua_Calcada_LajeNova") && k++ < 4) Med(r, "Rua_Calcada_LajeNova");
  }
  return o.ToString();
}}
