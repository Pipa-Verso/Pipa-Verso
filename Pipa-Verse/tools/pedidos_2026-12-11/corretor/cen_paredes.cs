// faces quase verticais (|n.y|<0.3) baixas (y entre -0,3 e 0,5) que cruzam o segmento ARG = "x0,z0,x1,z1" no plano xz
using UnityEngine; using System.Linq; using System.Globalization; using System.Text;
public static class Script { public static string Run() { var a = "@ARG@".Split(',').Select(x => float.Parse(x, CultureInfo.InvariantCulture)).ToArray(); var P0 = new Vector2(a[0], a[1]); var P1 = new Vector2(a[2], a[3]); var sb = new StringBuilder();
  var box = new Bounds(); box.SetMinMax(new Vector3(Mathf.Min(a[0], a[2]) - 1, -0.5f, Mathf.Min(a[1], a[3]) - 1), new Vector3(Mathf.Max(a[0], a[2]) + 1, 0.6f, Mathf.Max(a[1], a[3]) + 1));
  bool Cruza(Vector2 p, Vector2 q, out float t) { t = 0; var r = P1 - P0; var s = q - p; float den = r.x * s.y - r.y * s.x; if (Mathf.Abs(den) < 1e-9f) return false; var d = p - P0; t = (d.x * s.y - d.y * s.x) / den; float u = (d.x * r.y - d.y * r.x) / den; return t >= 0 && t <= 1 && u >= 0 && u <= 1; }
  foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)) { if (!r.enabled || !r.bounds.Intersects(box)) continue; var mf = r.GetComponent<MeshFilter>(); if (!mf || !mf.sharedMesh || !mf.sharedMesh.isReadable) continue;
    var m = mf.sharedMesh; var v = m.vertices; var W = r.transform.localToWorldMatrix; var ms = r.sharedMaterials;
    for (int s = 0; s < m.subMeshCount; s++) { var t = m.GetTriangles(s);
      for (int i = 0; i < t.Length; i += 3) { var A = W.MultiplyPoint3x4(v[t[i]]); var B = W.MultiplyPoint3x4(v[t[i + 1]]); var C = W.MultiplyPoint3x4(v[t[i + 2]]); if (Mathf.Max(A.y, Mathf.Max(B.y, C.y)) < -0.3f || Mathf.Min(A.y, Mathf.Min(B.y, C.y)) > 0.5f) continue;
        var n = Vector3.Cross(B - A, C - A); if (n.sqrMagnitude < 1e-10f) continue; n.Normalize(); if (Mathf.Abs(n.y) > 0.3f) continue;
        var ps = new[] { A, B, C }; for (int e = 0; e < 3; e++) { var p = new Vector2(ps[e].x, ps[e].z); var q = new Vector2(ps[(e + 1) % 3].x, ps[(e + 1) % 3].z); if ((p - q).sqrMagnitude < 1e-6f) continue;
          if (Cruza(p, q, out float tt)) { var X = Vector2.Lerp(P0, P1, tt); sb.Append($"{r.name}[{(s < ms.Length && ms[s] ? ms[s].name : "-")}] em ({X.x:F2},{X.y:F2}) y {Mathf.Min(A.y, Mathf.Min(B.y, C.y)):F2}..{Mathf.Max(A.y, Mathf.Max(B.y, C.y)):F2} n=({n.x:F1},{n.z:F1}) | "); break; } } } } }
  return sb.ToString(); } }
