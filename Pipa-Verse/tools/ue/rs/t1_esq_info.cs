using UnityEngine; using System.Linq;
public static class Script { public static string Run() { var s = "";
  var go = GameObject.Find("Asfalto_ruas"); var r = go.GetComponent<MeshRenderer>(); var m = go.GetComponent<MeshFilter>().sharedMesh; string cam = go.name; for (var p = go.transform.parent; p; p = p.parent) cam = p.name + "/" + cam;
  s += cam + " bounds " + r.bounds + " v=" + m.vertexCount + " tris=" + m.triangles.Length / 3 + " readable " + m.isReadable + "\n";
  var V = m.vertices; var M = go.transform.localToWorldMatrix; var tr = m.triangles; int n = 0; Vector3 mn = Vector3.one * 1e9f, mx = -mn;
  for (int i = 0; i < tr.Length; i += 3) { var c = (M.MultiplyPoint3x4(V[tr[i]]) + M.MultiplyPoint3x4(V[tr[i + 1]]) + M.MultiplyPoint3x4(V[tr[i + 2]])) / 3; if (c.x > 950 && c.x < 960 && c.z > -50 && c.z < -35) { n++; for (int k = 0; k < 3; k++) { var w = M.MultiplyPoint3x4(V[tr[i + k]]); mn = Vector3.Min(mn, w); mx = Vector3.Max(mx, w); } } }
  s += $"tris na esquina {n} min {mn} max {mx}\n";
  // borda da Calcadas: vértices com x>954 na faixa z -48..-36
  var cg = GameObject.Find("ReeloCityBairros/MalhaViaria/Calcadas"); var cm = cg.GetComponent<MeshFilter>().sharedMesh; var cv = cm.vertices; var cr = cg.GetComponent<MeshRenderer>();
  for (int q = 0; q < cm.subMeshCount; q++) { var t2 = cm.GetTriangles(q); var pts = new System.Collections.Generic.HashSet<Vector3>(); for (int i = 0; i < t2.Length; i++) { var w = cv[t2[i]]; if (w.x > 953.5f && w.x < 957 && w.z > -48 && w.z < -36) pts.Add(w); }
    if (pts.Count > 0) s += "Calcadas sub " + q + " " + cr.sharedMaterials[q].name + ": " + string.Join(" ", pts.OrderBy(p => p.z).ThenBy(p => p.y).Select(p => $"({p.x:F2},{p.y:F2},{p.z:F2})")) + "\n"; }
  foreach (var nm in new[] { "Quarteirao_11", "Quarteirao_03" }) { var g = GameObject.Find(nm); var mm = g.GetComponent<MeshFilter>().sharedMesh; var vv = mm.vertices; var M2 = g.transform.localToWorldMatrix; var rr = g.GetComponent<MeshRenderer>();
    for (int q = 0; q < mm.subMeshCount; q++) { var t2 = mm.GetTriangles(q); var pts = new System.Collections.Generic.HashSet<Vector3>(); foreach (var i in t2) { var w = M2.MultiplyPoint3x4(vv[i]); if (w.x > 953.5f && w.x < 962 && w.z > -50 && w.z < -35) pts.Add(w); }
      if (pts.Count > 0) s += nm + " sub " + q + " " + (rr.sharedMaterials[q] ? rr.sharedMaterials[q].name : "null") + ": " + string.Join(" ", pts.OrderBy(p => p.x).ThenBy(p => p.y).Take(60).Select(p => $"({p.x:F2},{p.y:F2},{p.z:F2})")) + "\n"; } }
  return s; } }
