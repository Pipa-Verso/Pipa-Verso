// Pedido 11/12 item 9 (investigação): vãos da guia velha (MalhaViaria/Calcadas, sub 4). Encadeia as arestas de cima (y ≈ topo) das paredes; pontas soltas;
// pares de pontas a < 2 m com as duas linhas apontando uma para a outra (< 35°). Lista os materiais da malha.
using UnityEngine; using System.Linq; using System.Collections.Generic;
public static class Script { public static string Run() {
  var mv = GameObject.Find("MalhaViaria/Calcadas"); var mm = mv.GetComponent<MeshFilter>().sharedMesh; var W = mv.transform.localToWorldMatrix; var v = mm.vertices.Select(p => W.MultiplyPoint3x4(p)).ToArray();
  string r = "materiais: " + string.Join(",", mv.GetComponent<MeshRenderer>().sharedMaterials.Select((m, i) => i + "=" + (m ? m.name : "?"))) + " | ";
  var t = mm.GetTriangles(4); var seg = new List<(Vector3 a, Vector3 b)>(); float ytop = -9; 
  for (int i = 0; i < t.Length; i += 3) foreach (var j in new[]{ t[i], t[i+1], t[i+2] }) ytop = Mathf.Max(ytop, v[j].y);
  for (int i = 0; i < t.Length; i += 3) { var P = new[]{ v[t[i]], v[t[i+1]], v[t[i+2]] }; var n = Vector3.Cross(P[1] - P[0], P[2] - P[0]); if (n.sqrMagnitude < 1e-12f || Mathf.Abs(n.normalized.y) > 0.3f) continue;
    for (int e = 0; e < 3; e++) { var a = P[e]; var b = P[(e + 1) % 3]; if (a.y > 0.1f && b.y > 0.1f && new Vector2(a.x - b.x, a.z - b.z).magnitude > 1e-3f) seg.Add((a, b)); } }
  var pts = new List<Vector3>(); int Id(Vector3 p) { for (int i = 0; i < pts.Count; i++) if (new Vector2(pts[i].x - p.x, pts[i].z - p.z).sqrMagnitude < 4e-4f) return i; pts.Add(p); return pts.Count - 1; }
  var adj = new Dictionary<int, HashSet<int>>(); foreach (var s in seg) { int a = Id(s.a), b = Id(s.b); if (a == b) continue; if (!adj.ContainsKey(a)) adj[a] = new HashSet<int>(); if (!adj.ContainsKey(b)) adj[b] = new HashSet<int>(); adj[a].Add(b); adj[b].Add(a); }
  var pontas = adj.Where(kv => kv.Value.Count == 1).Select(kv => kv.Key).ToList(); r += $"topo y {ytop:F3}; arestas {seg.Count}; pontas {pontas.Count} | vãos: ";
  Vector3 Dir(int p) { int o = adj[p].First(); var d = pts[p] - pts[o]; d.y = 0; return d.normalized; }   /* sentido para fora da ponta */
  var usados = new HashSet<int>(); int nv = 0;
  foreach (var a in pontas) { if (usados.Contains(a)) continue; int melhor = -1; float md = 2f;
    foreach (var b in pontas) { if (b == a || usados.Contains(b)) continue; var ab = pts[b] - pts[a]; ab.y = 0; float d = ab.magnitude; if (d >= md || d < 0.01f) continue;
      if (Vector3.Angle(Dir(a), ab) < 35f && Vector3.Angle(Dir(b), -ab) < 35f) { melhor = b; md = d; } }
    if (melhor >= 0) { usados.Add(a); usados.Add(melhor); nv++; r += $"({pts[a].x:F2};{pts[a].z:F2})→({pts[melhor].x:F2};{pts[melhor].z:F2}) {md:F2} m; "; } }
  return r + $"total {nv}"; } }
