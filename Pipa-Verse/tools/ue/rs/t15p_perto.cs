// T15_anim_pipas (21/10): SÓ LEITURA — objetos com malha perto da oficina (conserto/seda) e do ponto da pipa na laje
using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic;
public static class Script { public static string Run() {
  string N(Transform t) { var s = t.name; while (t.parent) { t = t.parent; s = t.name + "/" + s; } return s; }
  var l = new List<string>();
  var alvos = new[] { ("conserto", new Vector3(-22.28f, 0.333f, 47.0f), 2.2f), ("seda", new Vector3(-26.43f, 0.9f, 46.85f), 1.5f), ("laje", new Vector3(-25.25f, 5.78f, 51.45f), 1.6f) };
  foreach (var (nome, c, r) in alvos) {
    l.Add("== " + nome);
    foreach (var rd in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None)) { var b = rd.bounds;
      if (b.size.x > 25 || b.size.z > 25) continue;
      var q = b.ClosestPoint(c); if ((q - c).magnitude > r) continue;
      l.Add(N(rd.transform) + " c=" + b.center.ToString("F3") + " s=" + b.size.ToString("F3") + " rot=" + rd.transform.eulerAngles.ToString("F0")); }
    foreach (var co in Physics.OverlapSphere(c, r)) l.Add("  COL " + N(co.transform) + " " + co.GetType().Name + " b=" + co.bounds.center.ToString("F3") + "/" + co.bounds.size.ToString("F3"));
    if (Physics.Raycast(c + Vector3.up * 1.5f, Vector3.down, out var h, 4f)) l.Add("  raio_baixo y=" + h.point.y.ToString("F3") + " " + N(h.collider.transform));
    if (Physics.Raycast(c + new Vector3(0, 1.5f, -0.9f), Vector3.down, out var h2, 4f)) l.Add("  chao_jogador(-0.9z) y=" + h2.point.y.ToString("F3") + " " + N(h2.collider.transform));
  }
  return string.Join("\n", l.Take(150)); } }
