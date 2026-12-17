// 18/10/2026: mapa da laje da G125 (altura do raio e NavMesh a cada 0,5 m) e a parede da frente (raio vindo da rua, −Z… +Z).
using UnityEngine; using UnityEngine.AI; using System.Text;
public static class Script { public static string Run() {
  var s = new StringBuilder();
  for (float z = 55.5f; z >= 46.5f; z -= 0.5f) {
    s.Append(z.ToString("F1") + ": ");
    for (float x = -30f; x <= -18f; x += 0.5f) {
      char c = '.';
      if (Physics.Raycast(new Vector3(x, 12f, z), Vector3.down, out var h, 20f, ~0, QueryTriggerInteraction.Ignore)) {
        bool nav = NavMesh.SamplePosition(h.point, out var nh, 0.25f, NavMesh.AllAreas) && Mathf.Abs(nh.position.y - h.point.y) < 0.3f;
        c = h.point.y > 6.2f ? 'C' : h.point.y > 5.3f ? (nav ? 'L' : 'l') : h.point.y > 2.0f ? (nav ? 'M' : 'm') : (nav ? '_' : ',');
      }
      s.Append(c);
    }
    s.Append(" | ");
  }
  s.Append(" ALTURAS(x=-26,-24,-23): ");
  foreach (var x in new[] { -26f, -24f, -23f }) if (Physics.Raycast(new Vector3(x, 12f, 51f), Vector3.down, out var h2, 20f)) s.Append(h2.point.y.ToString("F3") + "(" + h2.collider.name + ") ");
  s.Append(" PAREDE: ");
  foreach (var x in new[] { -27f, -26f, -25f, -24f, -23.5f, -22f })
    if (Physics.Raycast(new Vector3(x, 1.5f, 60f), Vector3.back, out var h3, 10f, ~0, QueryTriggerInteraction.Ignore)) s.Append($"x{x}:z{h3.point.z:F3} n{h3.normal.ToString("F2")} {h3.collider.name}; ");
  return s.ToString(); } }
