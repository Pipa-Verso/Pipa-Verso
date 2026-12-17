// Pedido 11/12 item 9 (investigação): no Play, todos os MeshRenderers ativos cujas faces passam a < 0,25 m (em xz) dos pontos do ARG "x,z;x,z",
// com malha, material da submalha, altura e normal das faces achadas (malhas combinadas pelo static batching também: vértices já no mundo).
using UnityEngine; using System.Linq; using System.Collections.Generic;
public static class Script { public static string Run() { var ci = System.Globalization.CultureInfo.InvariantCulture;
  var pts = "@ARG@".Split(';').Select(s => { var a = s.Split(','); return new Vector2(float.Parse(a[0], ci), float.Parse(a[1], ci)); }).ToList(); string r = "";
  foreach (var mr in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None)) { if (!mr.enabled || !mr.gameObject.activeInHierarchy) continue; var b = mr.bounds;
    if (!pts.Any(p => p.x > b.min.x - 0.3f && p.x < b.max.x + 0.3f && p.y > b.min.z - 0.3f && p.y < b.max.z + 0.3f)) continue;
    var mf = mr.GetComponent<MeshFilter>(); if (!mf || !mf.sharedMesh) continue; var m = mf.sharedMesh; if (!m.isReadable) { r += $"[{mr.name}: malha {m.name} não legível] "; continue; }
    bool comb = mr.isPartOfStaticBatch; var W = comb ? Matrix4x4.identity : mr.transform.localToWorldMatrix; var v = m.vertices;
    var subs = comb ? Enumerable.Range(0, mr.sharedMaterials.Length).Select(i => i + GetStart(mr)).ToArray() : Enumerable.Range(0, m.subMeshCount).ToArray();
    for (int si = 0; si < subs.Length; si++) { int s = subs[si]; if (s >= m.subMeshCount) continue; var t = m.GetTriangles(s); int n = 0; string info = "";
      for (int i = 0; i < t.Length; i += 3) { var A = W.MultiplyPoint3x4(v[t[i]]); var B = W.MultiplyPoint3x4(v[t[i+1]]); var C = W.MultiplyPoint3x4(v[t[i+2]]); var q = (A + B + C) / 3f;
        foreach (var p in pts) { if (DistTri(p, A, B, C) < 0.25f) { var nn = Vector3.Cross(B - A, C - A).normalized; n++; if (n <= 6) info += $"<{q.x:F2};{q.y:F3};{q.z:F2} n({nn.x:F1},{nn.y:F1},{nn.z:F1}) lado {Mathf.Max((A-B).magnitude,(B-C).magnitude,(A-C).magnitude):F2}>"; break; } } }
      if (n > 0) r += $"[{mr.name} | {m.name} | {(si < mr.sharedMaterials.Length && mr.sharedMaterials[si] ? mr.sharedMaterials[si].name : "?")} | {n} faces {info}] "; } }
  return r; }
  static int GetStart(MeshRenderer mr) { var p = typeof(Renderer).GetProperty("staticBatchIndex", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public); return p != null ? (int)p.GetValue(mr) : 0; }
  static float DistTri(Vector2 p, Vector3 A, Vector3 B, Vector3 C) { Vector2 a = new Vector2(A.x, A.z), b = new Vector2(B.x, B.z), c = new Vector2(C.x, C.z);
    float d1 = (p.x - b.x) * (a.y - b.y) - (a.x - b.x) * (p.y - b.y), d2 = (p.x - c.x) * (b.y - c.y) - (b.x - c.x) * (p.y - c.y), d3 = (p.x - a.x) * (c.y - a.y) - (c.x - a.x) * (p.y - a.y);
    bool neg = d1 < 0 || d2 < 0 || d3 < 0, pos = d1 > 0 || d2 > 0 || d3 > 0; if (!(neg && pos)) return 0;
    float Seg(Vector2 u, Vector2 w) { var d = w - u; float t = Mathf.Clamp01(Vector2.Dot(p - u, d) / Mathf.Max(1e-9f, d.sqrMagnitude)); return (u + d * t - p).magnitude; }
    return Mathf.Min(Seg(a, b), Seg(b, c), Seg(c, a)); } }
