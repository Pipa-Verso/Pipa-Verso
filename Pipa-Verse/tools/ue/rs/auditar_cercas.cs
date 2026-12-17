// [07/10/2026] Item 10 (malha entrando em outra — cerca/portão): pares portão x cerca/pilar/muro cujas caixas se cruzam com
// volume > 2 dm³ (um atravessa o outro) e pilares/postes duplicados (mesma posição). Lista para foto e correção.
using UnityEngine; using System.Linq; using System.Collections.Generic;
public static class Script { public static string Run() {
  var rs = Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None).Where(r => { var n = r.name.ToLower(); return n.Contains("portao") || n.Contains("portão") || n.Contains("cerca") || n.Contains("grade") || n.Contains("pilar") || n.Contains("muro") || n.Contains("alambrado") || n.Contains("gradil"); }).ToList();
  var s = $"peças {rs.Count}; "; var pares = new List<string>();
  var port = rs.Where(r => r.name.ToLower().Contains("portao") || r.name.ToLower().Contains("portão")).ToList();
  foreach (var p in port) foreach (var o in rs) { if (o == p || o.transform.IsChildOf(p.transform.parent) && o.transform.parent == p.transform.parent) continue;
      var a = p.bounds; var b = o.bounds; if (!a.Intersects(b)) continue;
      var mn = Vector3.Max(a.min, b.min); var mx = Vector3.Min(a.max, b.max); var d = mx - mn; float vol = d.x * d.y * d.z;
      if (vol > 0.002f && Mathf.Min(d.x, d.z) > 0.05f) pares.Add($"{p.transform.parent?.name}/{p.name} x {o.transform.parent?.name}/{o.name} ({d.x:F2}x{d.y:F2}x{d.z:F2}) @{(mn + mx) / 2:F1}"); }
  int dup = 0; var dupEx = new List<string>();
  for (int i = 0; i < rs.Count; i++) for (int j = i + 1; j < rs.Count; j++) if ((rs[i].bounds.center - rs[j].bounds.center).magnitude < 0.05f && (rs[i].bounds.size - rs[j].bounds.size).magnitude < 0.05f) { dup++; if (dupEx.Count < 10) dupEx.Add(rs[i].name + "=" + rs[j].name + "@" + rs[i].bounds.center.ToString("F0")); }
  return s + $"portão atravessando: {pares.Count} | " + string.Join(" | ", pares.Take(25)) + $" || duplicados {dup}: " + string.Join(", ", dupEx);
} }
