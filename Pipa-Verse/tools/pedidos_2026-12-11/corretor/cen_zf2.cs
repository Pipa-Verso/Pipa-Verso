// z-fighting real: para cada triângulo dos submeshes de vidro (material contém "idro") dos renderers cujo nome contém ARG,
// procura triângulos de QUALQUER renderer perto (inclusive o próprio, outras submalhas) no mesmo plano (|n·n'|>0,999, distância < 1 cm)
// e sobrepostos (centro de um dentro do outro, no plano). Lista quem briga com quem.
using UnityEngine; using System.Linq; using System.Text; using System.Collections.Generic;
public static class Script {
  struct T { public Vector3 a, b, c, n; public float d; public Renderer r; public int s; }
  static List<T> Tris(Renderer r, System.Func<int, bool> filtro) { var l = new List<T>(); var mf = r.GetComponent<MeshFilter>(); if (!mf || !mf.sharedMesh || !mf.sharedMesh.isReadable) return l;
    var m = mf.sharedMesh; var v = m.vertices; var W = r.transform.localToWorldMatrix;
    for (int s = 0; s < m.subMeshCount; s++) { if (!filtro(s)) continue; var t = m.GetTriangles(s);
      for (int i = 0; i < t.Length; i += 3) { var A = W.MultiplyPoint3x4(v[t[i]]); var B = W.MultiplyPoint3x4(v[t[i + 1]]); var C = W.MultiplyPoint3x4(v[t[i + 2]]); var n = Vector3.Cross(B - A, C - A); if (n.sqrMagnitude < 1e-10f) continue; n.Normalize(); l.Add(new T { a = A, b = B, c = C, n = n, d = Vector3.Dot(n, A), r = r, s = s }); } }
    return l; }
  static bool Dentro(Vector3 p, T t) { var e0 = t.b - t.a; var e1 = t.c - t.a; var e2 = p - t.a; float d00 = Vector3.Dot(e0, e0), d01 = Vector3.Dot(e0, e1), d11 = Vector3.Dot(e1, e1), d20 = Vector3.Dot(e2, e0), d21 = Vector3.Dot(e2, e1); float den = d00 * d11 - d01 * d01; if (Mathf.Abs(den) < 1e-12f) return false; float v = (d11 * d20 - d01 * d21) / den, w = (d00 * d21 - d01 * d20) / den; return v > 0.01f && w > 0.01f && v + w < 0.99f; }
  public static string Run() { var sb = new StringBuilder(); var todos = Object.FindObjectsByType<Renderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
    foreach (var r in todos.Where(x => x.name.Contains("@ARG@"))) {
      var mats = r.sharedMaterials; var vidros = Tris(r, s => s < mats.Length && mats[s] && mats[s].name.Contains("idro"));
      if (vidros.Count == 0) continue; var cont = new Dictionary<string, int>();
      var b = r.bounds; b.Expand(0.2f);
      foreach (var o in todos) { if (!o.enabled || !o.bounds.Intersects(b)) continue; var om = o.sharedMaterials;
        var ts = Tris(o, s => !(o == r && s < mats.Length && mats[s] && mats[s].name.Contains("idro")));
        foreach (var t in ts) foreach (var g in vidros) { if (Mathf.Abs(Vector3.Dot(t.n, g.n)) < 0.999f) continue; float dd = Mathf.Abs(Vector3.Dot(g.n, t.a) - g.d); if (dd > 0.01f) continue;
          var ct = (t.a + t.b + t.c) / 3f; var cg = (g.a + g.b + g.c) / 3f; if (!Dentro(ct, g) && !Dentro(cg, t)) continue;
          string k = $"{o.transform.parent?.name}/{o.name}[{(t.s < om.Length && om[t.s] ? om[t.s].name : "-")}] d={dd:F3}"; cont[k] = cont.TryGetValue(k, out var q) ? q + 1 : 1; break; } }
      sb.Append($"[{r.transform.parent?.parent?.name}/{r.transform.parent?.name}/{r.name} vidros={vidros.Count}] " + string.Join(" ", cont.Select(x => x.Key + " ×" + x.Value)) + " || "); }
    return sb.ToString(); } }
