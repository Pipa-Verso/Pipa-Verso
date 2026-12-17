// 18/10/2026: a frente da parede da G125 (z máximo) em cada faixa de 42 cm onde o cartaz pode ir, de y 1,0 a 1,7 m acima do chão.
using UnityEngine; using System.Text;
public static class Script { public static string Run() {
  var s = new StringBuilder();
  float chao = Physics.Raycast(new Vector3(-25f, 4f, 55.3f), Vector3.down, out var hc, 10f) ? hc.point.y : 0f; s.Append($"chão {chao:F3}; ");
  foreach (var cx in new[] { -27.5f, -26.5f, -26f, -25.5f, -24.6f, -24.2f, -23.7f }) {
    float zmax = -999f, zmin = 999f; int n = 0, falta = 0;
    for (float x = cx - 0.23f; x <= cx + 0.23f; x += 0.02f)
      for (float y = chao + 0.95f; y <= chao + 1.7f; y += 0.02f) {
        if (Physics.Raycast(new Vector3(x, y, 58f), Vector3.back, out var h, 6f, ~0, QueryTriggerInteraction.Ignore)) { zmax = Mathf.Max(zmax, h.point.z); zmin = Mathf.Min(zmin, h.point.z); n++; } else falta++; }
    s.Append($"x{cx}: z {zmin:F3}..{zmax:F3} ({n} raios, {falta} sem parede); ");
  }
  return s.ToString(); } }
