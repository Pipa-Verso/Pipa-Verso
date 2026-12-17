// Pedido 11/12 item 9 (investigação): ARG "x,z;x,z": todas as faces da guia velha (MalhaViaria/Calcadas), das Calcada_quadra_* e do asfalto (Asfalto*)
// que passam a < 8 cm (em xz) de cada ponto: malha, submalha/material, normal, y mín–máx e tamanho.
using UnityEngine; using System.Linq; using System.Collections.Generic;
public static class Script { public static string Run() { var ci = System.Globalization.CultureInfo.InvariantCulture;
  var pts = "@ARG@".Split(';').Select(s => { var a = s.Split(','); return new Vector2(float.Parse(a[0], ci), float.Parse(a[1], ci)); }).ToList();
  var mrs = Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None).Where(m => m.name == "Calcadas" || m.name.StartsWith("Calcada_quadra_") || m.name.StartsWith("Asfalto")).ToList(); string r = "";
  foreach (var p in pts) { r += $"## ({p.x:F2};{p.y:F2}): ";
    foreach (var mr in mrs) { var b = mr.bounds; if (p.x < b.min.x - 0.1f || p.x > b.max.x + 0.1f || p.y < b.min.z - 0.1f || p.y > b.max.z + 0.1f) continue; var mf = mr.GetComponent<MeshFilter>(); if (!mf || !mf.sharedMesh) continue;
      var m = mf.sharedMesh; var W = mr.transform.localToWorldMatrix; var v = m.vertices;
      for (int s = 0; s < m.subMeshCount; s++) { var t = m.GetTriangles(s); for (int i = 0; i < t.Length; i += 3) { var A = W.MultiplyPoint3x4(v[t[i]]); var B = W.MultiplyPoint3x4(v[t[i+1]]); var C = W.MultiplyPoint3x4(v[t[i+2]]);
        if (D(p, A, B, C) > 0.08f) continue; var n = Vector3.Cross(B - A, C - A).normalized;
        r += $"[{mr.name}/{(s < mr.sharedMaterials.Length && mr.sharedMaterials[s] ? mr.sharedMaterials[s].name : "?")} n({n.x:F2},{n.y:F2},{n.z:F2}) y {Mathf.Min(A.y, B.y, C.y):F3}–{Mathf.Max(A.y, B.y, C.y):F3} lado {Mathf.Max((A - B).magnitude, (B - C).magnitude, (C - A).magnitude):F2}] "; } } } }
  return r; }
  static float D(Vector2 p, Vector3 A, Vector3 B, Vector3 C) { Vector2 a = new Vector2(A.x, A.z), b = new Vector2(B.x, B.z), c = new Vector2(C.x, C.z);
    float d1 = (p.x - b.x) * (a.y - b.y) - (a.x - b.x) * (p.y - b.y), d2 = (p.x - c.x) * (b.y - c.y) - (b.x - c.x) * (p.y - c.y), d3 = (p.x - a.x) * (c.y - a.y) - (c.x - a.x) * (p.y - a.y);
    if (!((d1 < 0 || d2 < 0 || d3 < 0) && (d1 > 0 || d2 > 0 || d3 > 0))) return 0;
    float S(Vector2 u, Vector2 w) { var d = w - u; float t = Mathf.Clamp01(Vector2.Dot(p - u, d) / Mathf.Max(1e-9f, d.sqrMagnitude)); return (u + d * t - p).magnitude; }
    return Mathf.Min(S(a, b), S(b, c), S(c, a)); } }
