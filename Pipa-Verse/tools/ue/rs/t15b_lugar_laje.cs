// T15 (21/10 noite): SÓ LEITURA — o lugar novo dos pés na laje (-25.707, 5.78, 51.555): chão por raio e o que está em volta
using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic;
public static class Script { public static string Run() {
  var l = new List<string>(); var p = new Vector3(-25.707f, 5.78f, 51.555f);
  if (Physics.Raycast(p + Vector3.up * 1.5f, Vector3.down, out var h, 3f)) l.Add("chao y=" + h.point.y.ToString("F3") + " em " + h.collider.name);
  foreach (var r in new[] { 0.25f, 0.4f })
    l.Add($"r={r}: " + string.Join(" | ", Physics.OverlapCapsule(p + Vector3.up * (0.3f), p + Vector3.up * 1.6f, r).Select(c => c.name + "@" + c.bounds.center.ToString("F2")).Distinct().Take(12)));
  var o = new Vector3(-21.70f, -0.08f, 46.70f);
  l.Add("oficina r=0.25: " + string.Join(" | ", Physics.OverlapCapsule(o + Vector3.up * 0.3f, o + Vector3.up * 1.6f, 0.25f).Select(c => c.name).Distinct().Take(12)));
  return string.Join("\n", l); } }
