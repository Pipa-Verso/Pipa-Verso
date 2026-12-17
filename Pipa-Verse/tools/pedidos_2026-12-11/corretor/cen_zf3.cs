// z-fighting no térreo dos prédios (filhos diretos de ARG): pares de triângulos grandes (>=0,3 m²), centro y<6, no mesmo plano (<=1 cm,
// normais paralelas, mesmo sentido OU opostos) e sobrepostos, de renderers/submalhas diferentes OU da mesma submalha. Lista por prédio.
using UnityEngine; using System.Linq; using System.Text; using System.Collections.Generic;
public static class Script {
  struct T { public Vector3 a, b, c, n, cen; public float d; public string q; }
  static bool Dentro(Vector3 p, T t) { var e0 = t.b - t.a; var e1 = t.c - t.a; var e2 = p - t.a; float d00 = Vector3.Dot(e0, e0), d01 = Vector3.Dot(e0, e1), d11 = Vector3.Dot(e1, e1), d20 = Vector3.Dot(e2, e0), d21 = Vector3.Dot(e2, e1); float den = d00 * d11 - d01 * d01; if (Mathf.Abs(den) < 1e-12f) return false; float v = (d11 * d20 - d01 * d21) / den, w = (d00 * d21 - d01 * d20) / den; return v > 0.02f && w > 0.02f && v + w < 0.98f; }
  public static string Run() { var sb = new StringBuilder(); var raiz = GameObject.Find("@ARG@"); if (!raiz) return "nao achei";
    foreach (Transform pr in raiz.transform) { var l = new List<T>(); int ilegiveis = 0;
      foreach (var r in pr.GetComponentsInChildren<Renderer>()) { if (!r.enabled || !r.gameObject.activeInHierarchy) continue; if (r.name.Contains("LOD1") || r.name.Contains("LOD2") || r.transform.parent && (r.transform.parent.name == "LOD1" || r.transform.parent.name == "LOD2")) continue;
        var mf = r.GetComponent<MeshFilter>(); if (!mf || !mf.sharedMesh) continue; var m = mf.sharedMesh; if (!m.isReadable) { ilegiveis++; continue; }
        var v = m.vertices; var W = r.transform.localToWorldMatrix; var ms = r.sharedMaterials;
        for (int s = 0; s < m.subMeshCount; s++) { var t = m.GetTriangles(s);
          for (int i = 0; i < t.Length; i += 3) { var A = W.MultiplyPoint3x4(v[t[i]]); var B = W.MultiplyPoint3x4(v[t[i + 1]]); var C = W.MultiplyPoint3x4(v[t[i + 2]]); var n = Vector3.Cross(B - A, C - A); float ar = n.magnitude * 0.5f; if (ar < 0.3f) continue; var cen = (A + B + C) / 3f; if (cen.y > 6f) continue; n /= (2 * ar);
            l.Add(new T { a = A, b = B, c = C, n = n, cen = cen, d = Vector3.Dot(n, A), q = r.name + "[" + (s < ms.Length && ms[s] ? ms[s].name : "-") + "]" }); } } }
      var pares = new Dictionary<string, int>();
      for (int i = 0; i < l.Count; i++) for (int j = i + 1; j < l.Count; j++) { var x = l[i]; var y = l[j]; float dot = Vector3.Dot(x.n, y.n); if (Mathf.Abs(dot) < 0.999f) continue;
        float dd = Mathf.Abs(Vector3.Dot(x.n, y.a) - x.d); if (dd > 0.01f) continue; if (!Dentro(y.cen, x) && !Dentro(x.cen, y)) continue;
        string k = x.q + " x " + y.q + (dot < 0 ? " (opostos)" : " (mesmo lado)"); pares[k] = pares.TryGetValue(k, out var c) ? c + 1 : 1; }
      if (pares.Count > 0 || ilegiveis > 0) sb.Append($"[{pr.name}@{pr.position.x:F0},{pr.position.z:F0} ilegiveis={ilegiveis}] " + string.Join(" ; ", pares.Select(p => p.Key + " ×" + p.Value)) + " || "); }
    return sb.ToString(); } }
