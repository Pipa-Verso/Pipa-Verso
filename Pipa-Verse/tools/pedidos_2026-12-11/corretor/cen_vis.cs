// ARG = "x0,z0,x1,z1,passo" : em cada ponto, TODAS as superfícies VISUAIS (malhas dos renderers) cortadas por uma vertical, de cima p/ baixo
using UnityEngine; using System.Linq; using System.Globalization; using System.Collections.Generic; using System.Text;
public static class Script {
  struct T { public Vector3 a, b, c; public string q; }
  public static string Run() { var a = "@ARG@".Split(',').Select(x => float.Parse(x, CultureInfo.InvariantCulture)).ToArray(); var sb = new StringBuilder();
    var p0 = new Vector2(a[0], a[1]); var p1 = new Vector2(a[2], a[3]); var mn = Vector2.Min(p0, p1) - Vector2.one; var mx = Vector2.Max(p0, p1) + Vector2.one;
    var box = new Bounds(); box.SetMinMax(new Vector3(mn.x, -2, mn.y), new Vector3(mx.x, 3, mx.y));
    var tris = new List<T>();
    foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)) { if (!r.enabled || !r.bounds.Intersects(box)) continue; if (r.name.StartsWith("Chao_grama") && "@ARG@".Length < 0) continue;
      var mf = r.GetComponent<MeshFilter>(); if (!mf || !mf.sharedMesh || !mf.sharedMesh.isReadable) continue; var m = mf.sharedMesh; var v = m.vertices; var W = r.transform.localToWorldMatrix; var ms = r.sharedMaterials;
      if (r.name.Contains("_LOD1") || r.name.Contains("_LOD2")) continue;
      for (int s = 0; s < m.subMeshCount; s++) { var t = m.GetTriangles(s); string q = r.name.Replace("Calcadas_Parque_beirarua", "CPB").Replace("Preenchimento_frestas", "PF") + "[" + (s < ms.Length && ms[s] ? ms[s].name : "-") + "]";
        for (int i = 0; i < t.Length; i += 3) { var A = W.MultiplyPoint3x4(v[t[i]]); var B = W.MultiplyPoint3x4(v[t[i + 1]]); var C = W.MultiplyPoint3x4(v[t[i + 2]]);
          if (Mathf.Max(A.x, Mathf.Max(B.x, C.x)) < mn.x || Mathf.Min(A.x, Mathf.Min(B.x, C.x)) > mx.x || Mathf.Max(A.z, Mathf.Max(B.z, C.z)) < mn.y || Mathf.Min(A.z, Mathf.Min(B.z, C.z)) > mx.y) continue;
          if (Mathf.Min(A.y, Mathf.Min(B.y, C.y)) > 3 || Mathf.Max(A.y, Mathf.Max(B.y, C.y)) < -2) continue; tris.Add(new T { a = A, b = B, c = C, q = q }); } } }
    int n = Mathf.CeilToInt((p1 - p0).magnitude / a[4]);
    for (int i = 0; i <= n; i++) { var p = Vector2.Lerp(p0, p1, i / (float)n); var hs = new List<(float y, string q)>();
      foreach (var t in tris) { var A = new Vector2(t.a.x, t.a.z); var B = new Vector2(t.b.x, t.b.z); var C = new Vector2(t.c.x, t.c.z); float d = (B.y - C.y) * (A.x - C.x) + (C.x - B.x) * (A.y - C.y); if (Mathf.Abs(d) < 1e-9f) continue;
        float l1 = ((B.y - C.y) * (p.x - C.x) + (C.x - B.x) * (p.y - C.y)) / d, l2 = ((C.y - A.y) * (p.x - C.x) + (A.x - C.x) * (p.y - C.y)) / d, l3 = 1 - l1 - l2; if (l1 < 0 || l2 < 0 || l3 < 0) continue;
        hs.Add((l1 * t.a.y + l2 * t.b.y + l3 * t.c.y, t.q)); }
      sb.Append($"({p.x:F2},{p.y:F2}) " + string.Join(" ", hs.OrderByDescending(h => h.y).Select(h => h.q + "@" + h.y.ToString("F3"))) + "\n"); }
    return sb.ToString(); } }
