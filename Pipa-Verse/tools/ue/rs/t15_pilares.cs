// T15: pilares perto das junções (leitura): componentes ~0,4x0,4 em Guarda_corpos e Guarda_corpos_T15_bordas
using UnityEngine; using System.Linq; using System.Text; using System.Collections.Generic;
public static class Script {
  static Vector3Int K(Vector3 p) => new Vector3Int(Mathf.RoundToInt(p.x * 1000), Mathf.RoundToInt(p.y * 1000), Mathf.RoundToInt(p.z * 1000));
  public static List<(Bounds b, string o)> Pecas(Transform t) { var m = t.GetComponent<MeshFilter>().sharedMesh; var V = m.vertices; var W = V.Select(v => t.TransformPoint(v)).ToArray();
    var us = Enumerable.Range(0, m.subMeshCount).SelectMany(s => m.GetTriangles(s)).ToArray(); var par = Enumerable.Range(0, V.Length).ToArray();
    int F(int x) { while (par[x] != x) { par[x] = par[par[x]]; x = par[x]; } return x; }
    var pk = new Dictionary<Vector3Int, int>(); foreach (var i in us.Distinct()) { var k = K(V[i]); if (pk.TryGetValue(k, out var j)) par[F(i)] = F(j); else pk[k] = i; }
    for (int i = 0; i < us.Length; i += 3) { par[F(us[i + 1])] = F(us[i]); par[F(us[i + 2])] = F(us[i]); }
    return us.Distinct().GroupBy(i => F(i)).Select(x => { var b = new Bounds(W[x.First()], Vector3.zero); foreach (var i in x) b.Encapsulate(W[i]); return (b, t.name); }).ToList(); }
  public static string Run() { var r = GameObject.Find("ReeloCityBairros/Bairro_LajeNova").transform; var sb = new StringBuilder();
    var todas = Pecas(r.Find("Guarda_corpos")).Concat(Pecas(r.Find("Guarda_corpos_T15_bordas"))).ToList();
    foreach (var c in new[] { new Vector3(86.4f, 12.4f, 357.8f), new Vector3(100.9f, 12.4f, 372.6f), new Vector3(105f, 12.3f, 375f), new Vector3(-118.4f, 12.4f, 357.9f), new Vector3(-112.6f, 12.4f, 357.5f), new Vector3(-122.3f,12.4f,363.6f), new Vector3(-101f,12.4f,357.5f) }) {
      sb.Append($"junção {c:F1}:\n");
      foreach (var p in todas.Where(p => Vector2.Distance(new Vector2(p.b.center.x, p.b.center.z), new Vector2(c.x, c.z)) < 1.6f && p.b.size.y > 1.0f).OrderBy(p => p.b.center.x))
        sb.Append($"   {p.o} centro {p.b.center:F2} tam {p.b.size:F2}\n"); }
    return sb.ToString(); } }
