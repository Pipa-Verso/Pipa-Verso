using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic;
// 21/10/2026: onde o R1_Concreto_aparente é piso (face para cima) — área por objeto
public static class Script { public static string Run() {
  string P(Transform t) { var s = t.name; while (t.parent) { t = t.parent; s = t.name + "/" + s; } return s; }
  var o = new System.Text.StringBuilder();
  foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None)) {
    var ms = r.sharedMaterials; for (int s = 0; s < ms.Length; s++) { if (!ms[s] || !(ms[s].name.Contains("Concreto_aparente"))) continue;
      var mf = r.GetComponent<MeshFilter>(); if (!mf || !mf.sharedMesh || s >= mf.sharedMesh.subMeshCount) continue; var m = mf.sharedMesh; var v = m.vertices; var t = m.GetTriangles(s); var M = r.transform.localToWorldMatrix;
      double a = 0; Vector3 c = Vector3.zero;
      for (int i = 0; i < t.Length; i += 3) { var p0 = M.MultiplyPoint(v[t[i]]); var n = Vector3.Cross(M.MultiplyPoint(v[t[i+1]]) - p0, M.MultiplyPoint(v[t[i+2]]) - p0); if (n.magnitude < 1e-6f || n.normalized.y < 0.9f) continue; a += n.magnitude / 2; c += p0 * (n.magnitude / 2); }
      if (a > 2) o.AppendLine(a.ToString("F0") + " m² @" + (c / (float)a).ToString("F0") + " " + P(r.transform) + " [" + ms[s].name + " slot " + s + "]"); }
  }
  return o.ToString(); }}
