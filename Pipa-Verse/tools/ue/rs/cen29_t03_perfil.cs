// 29/10/2026 (cenário T03): SÓ LEITURA — perfil de altura atravessando a calçada do antigo obj5 (degraus entre peças)
using UnityEngine; using System.Text; using System.Linq;
public static class Script { public static string Run() { var sb = new StringBuilder();
  foreach (float x in new[] { 58.5f, 61f, 63.3f, 65.2f, 68f }) { sb.Append($"x={x}: "); string ult = ""; float yu = 0;
    for (float z = 72.80f; z <= 74.30f; z += 0.01f) { if (!Physics.Raycast(new Vector3(x, 1.5f, z), Vector3.down, out var h, 3f, ~0, QueryTriggerInteraction.Ignore)) { sb.Append($"[{z:F2} nada] "); continue; }
      string q = h.collider.name; float y = h.point.y; if (q != ult || Mathf.Abs(y - yu) > 0.0015f) { sb.Append($"[{z:F2} {q} {y:F4}] "); ult = q; yu = y; } }
    sb.AppendLine(); }
  return sb.ToString(); } }
