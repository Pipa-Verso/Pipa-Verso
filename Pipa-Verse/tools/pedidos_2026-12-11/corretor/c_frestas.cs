// Pedido 11/12 item 9 (investigação): ao longo da aresta de cima das paredes da guia velha na esquina da img07, testa pontos 2, 5 e 9 cm para o lado da calçada:
// algum topo (n.y > 0,9, y > 0,1) da guia velha, das quadras ou da faixa nova cobre o ponto? Lista os descobertos (frestas).
using UnityEngine; using System.Linq; using System.Collections.Generic;
public static class Script { public static string Run() {
  var tops = new List<(Vector2 a, Vector2 b, Vector2 c)>(); var paredes = new List<(Vector3 a, Vector3 b)>();
  foreach (var mr in new[]{ GameObject.Find("MalhaViaria/Calcadas").GetComponent<MeshRenderer>() }.Concat(GameObject.Find("ReeloCityBairros/Bairro_Centro").GetComponentsInChildren<MeshRenderer>().Where(x => x.name.StartsWith("Calcada_quadra_")))) {
    var m = mr.GetComponent<MeshFilter>().sharedMesh; var W = mr.transform.localToWorldMatrix; var v = m.vertices.Select(p => W.MultiplyPoint3x4(p)).ToArray(); bool velha = mr.name == "Calcadas";
    for (int s = 0; s < m.subMeshCount; s++) { var t = m.GetTriangles(s); for (int i = 0; i < t.Length; i += 3) { var A = v[t[i]]; var B = v[t[i+1]]; var C = v[t[i+2]]; var c = (A + B + C) / 3f; if (c.x < 260 || c.x > 294 || c.z < 460 || c.z > 494) continue;
      var n = Vector3.Cross(B - A, C - A); if (n.sqrMagnitude < 1e-12f) continue; n.Normalize();
      if (Mathf.Abs(n.y) > 0.9f && c.y > 0.1f) tops.Add((new Vector2(A.x, A.z), new Vector2(B.x, B.z), new Vector2(C.x, C.z)));
      if (velha && s == 4 && Mathf.Abs(n.y) < 0.3f) foreach (var (a, b) in new[]{ (A, B), (B, C), (C, A) }) if (a.y > 0.1f && b.y > 0.1f && (a - b).magnitude > 1e-3f) paredes.Add((a, b)); } } }
  bool Coberto(Vector2 p) => tops.Any(t => { float d1 = (p.x - t.b.x) * (t.a.y - t.b.y) - (t.a.x - t.b.x) * (p.y - t.b.y), d2 = (p.x - t.c.x) * (t.b.y - t.c.y) - (t.b.x - t.c.x) * (p.y - t.c.y), d3 = (p.x - t.a.x) * (t.c.y - t.a.y) - (t.c.x - t.a.x) * (p.y - t.a.y); return !((d1 < -1e-7f || d2 < -1e-7f || d3 < -1e-7f) && (d1 > 1e-7f || d2 > 1e-7f || d3 > 1e-7f)); });
  float Alt(Vector3 p) => Physics.Raycast(new Vector3(p.x, 5f, p.z), Vector3.down, out var hh, 10f) ? hh.point.y : -9f;
  var desc = new List<string>(); int testados = 0;
  foreach (var (a, b) in paredes) { if (a.x < 262 || a.x > 292 || a.z < 462 || a.z > 492) continue; var d = b - a; d.y = 0; var pp = new Vector3(-d.z, 0, d.x).normalized;
    for (float f = 0.1f; f < 1f; f += 0.4f) { var q = Vector3.Lerp(a, b, f); var cal = Alt(q + pp * 0.25f) > Alt(q - pp * 0.25f) ? pp : -pp;
      foreach (var off in new[]{ 0.02f, 0.05f, 0.09f }) { testados++; var x = q + cal * off; if (!Coberto(new Vector2(x.x, x.z))) { desc.Add($"({x.x:F2};{x.z:F2} +{off * 100:F0}cm)"); } } } }
  return $"pontos testados {testados}, descobertos {desc.Count}: " + string.Join(" ", desc.Take(60)); } }
