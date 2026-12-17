// Pedido 11/12 item 11 (investigação): todos os renderizadores (qualquer nome) com face de chão (n.y > 0,8) sob os pontos ARG "x,z;x,z" ou a < 3 m: nome, material, y, distância.
using UnityEngine; using System.Linq;
public static class Script { public static string Run() { var ci = System.Globalization.CultureInfo.InvariantCulture; var pts = "@ARG@".Split(';').Select(s => { var a = s.Split(','); return new Vector2(float.Parse(a[0], ci), float.Parse(a[1], ci)); }).ToList(); string r = "";
  foreach (var p in pts) { r += $"## ({p.x:F1};{p.y:F1}): "; foreach (var mr in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None)) { var b = mr.bounds; if (p.x < b.min.x - 3 || p.x > b.max.x + 3 || p.y < b.min.z - 3 || p.y > b.max.z + 3) continue; var mf = mr.GetComponent<MeshFilter>(); if (!mf || !mf.sharedMesh || b.size.y > 8f) continue;
    var m = mf.sharedMesh; var W = mr.transform.localToWorldMatrix; var v = m.vertices; var best = new System.Collections.Generic.Dictionary<string, float>();
    for (int s = 0; s < m.subMeshCount; s++) { var t = m.GetTriangles(s); string mat = s < mr.sharedMaterials.Length && mr.sharedMaterials[s] ? mr.sharedMaterials[s].name : "?";
      for (int i = 0; i < t.Length; i += 3) { var A = W.MultiplyPoint3x4(v[t[i]]); var B = W.MultiplyPoint3x4(v[t[i+1]]); var C = W.MultiplyPoint3x4(v[t[i+2]]); if (Mathf.Abs(Vector3.Cross(B - A, C - A).normalized.y) < 0.8f) continue;
        float d = Mathf.Min((new Vector2(A.x, A.z) - p).magnitude, (new Vector2(B.x, B.z) - p).magnitude, (new Vector2(C.x, C.z) - p).magnitude, (new Vector2((A.x + B.x + C.x) / 3, (A.z + B.z + C.z) / 3) - p).magnitude);
        string k = $"{mr.name}/{mat} y{A.y:F2}"; if (d < 3f && (!best.ContainsKey(k) || best[k] > d)) best[k] = d; } }
    foreach (var kv in best.OrderBy(x => x.Value).Take(3)) r += $"[{kv.Key} d{kv.Value:F1}] "; } }
  return r; } }
