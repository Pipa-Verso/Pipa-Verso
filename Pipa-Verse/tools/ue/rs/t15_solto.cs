// T15: peças da balaustrada (Guarda_corpos) soltas no ar perto das áreas mexidas (leitura)
using UnityEngine; using System.Linq; using System.Collections.Generic;
public static class Script {
  static Vector3Int K(Vector3 p) => new Vector3Int(Mathf.RoundToInt(p.x * 1000), Mathf.RoundToInt(p.y * 1000), Mathf.RoundToInt(p.z * 1000));
  public static string Run() {
    var t = GameObject.Find("ReeloCityBairros/Bairro_LajeNova/Guarda_corpos").transform; var m = t.GetComponent<MeshFilter>().sharedMesh; var V = m.vertices; var W = V.Select(v => t.TransformPoint(v)).ToArray();
    var us = Enumerable.Range(0, m.subMeshCount).SelectMany(s => m.GetTriangles(s)).ToArray(); var par = Enumerable.Range(0, V.Length).ToArray();
    int F(int x) { while (par[x] != x) { par[x] = par[par[x]]; x = par[x]; } return x; }
    var pk = new Dictionary<Vector3Int, int>(); foreach (var i in us.Distinct()) { var k = K(V[i]); if (pk.TryGetValue(k, out var j)) par[F(i)] = F(j); else pk[k] = i; }
    for (int i = 0; i < us.Length; i += 3) { par[F(us[i + 1])] = F(us[i]); par[F(us[i + 2])] = F(us[i]); }
    var g = us.Distinct().GroupBy(i => F(i)).Select(x => { var b = new Bounds(W[x.First()], Vector3.zero); foreach (var i in x) b.Encapsulate(W[i]); return b; }).ToList();
    var areas = new[] { new Bounds(new Vector3(-111, 12, 361), new Vector3(30, 6, 16)), new Bounds(new Vector3(-73, 6, 320), new Vector3(42, 8, 24)), new Bounds(new Vector3(96, 12, 370), new Vector3(26, 6, 36)) };
    int soltas = 0; string ex = "";
    foreach (var b in g) { if (!areas.Any(a => a.Intersects(b))) continue;
      bool chao = Physics.RaycastAll(new Vector3(b.center.x, b.min.y + 0.3f, b.center.z), Vector3.down, 0.6f).Any(h => !h.collider.name.Contains("Guarda_corpos"));
      bool apoio = chao || g.Any(o => o != b && o.max.y <= b.min.y + 0.03f && o.max.y >= b.min.y - 0.08f && o.min.x <= b.max.x && o.max.x >= b.min.x && o.min.z <= b.max.z && o.max.z >= b.min.z);
      if (!apoio) { soltas++; if (soltas <= 8) ex += b.center.ToString("F1") + " "; } }
    return $"peças nas áreas: {g.Count(b => areas.Any(a => a.Intersects(b)))}, soltas no ar: {soltas} {ex}"; } }
