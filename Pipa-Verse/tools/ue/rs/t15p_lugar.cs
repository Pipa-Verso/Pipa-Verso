// T15_anim_pipas (21/10): SÓ LEITURA — chão e obstáculos onde o jogador fica agachado (oficina lado +X do engradado; laje lado +X da pipa)
using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic;
public static class Script { public static string Run() {
  string N(Transform t) { var s = t.name; while (t.parent) { t = t.parent; s = t.name + "/" + s; } return s; }
  var l = new List<string>();
  foreach (var (nome, c) in new[] { ("oficina", new Vector3(-21.62f, 0f, 46.94f)), ("laje", new Vector3(-24.62f, 5.78f, 51.40f)), ("bancada_seda", new Vector3(-26.43f, 0f, 46.30f)) }) {
    l.Add("== " + nome);
    for (float dx = -0.6f; dx <= 0.61f; dx += 0.3f) for (float dz = -0.6f; dz <= 0.61f; dz += 0.3f) {
      var o = c + new Vector3(dx, 2.2f, dz);
      if (Physics.Raycast(o, Vector3.down, out var h, 4f)) l.Add($"  ({dx:F1},{dz:F1}) y={h.point.y:F3} {h.collider.name}");
    }
    // obstáculos de 0,05 a 1,6 m acima do chão num raio de 0,8 m
    var cs = Physics.OverlapCapsule(c + Vector3.up * 0.15f, c + Vector3.up * 1.6f, 0.8f);
    foreach (var co in cs) l.Add("  COL " + N(co.transform) + " b=" + co.bounds.center.ToString("F3") + "/" + co.bounds.size.ToString("F3"));
  }
  return string.Join("\n", l); } }
