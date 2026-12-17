// t18: SÓ LÊ — o que há embaixo de cada ponto (raio para baixo) ao longo de x, em z=0 e z=-60
using UnityEngine; using System.Text;
public static class Script { public static string Run() { var sb = new StringBuilder();
  foreach (var z in new[] { 0f, -60f }) for (float x = 556; x <= 640; x += 4) { if (Physics.Raycast(new Vector3(x, 30, z), Vector3.down, out var h, 60, ~0, QueryTriggerInteraction.Ignore)) sb.Append($"z{z} x{x}:{h.collider.name}@{h.point.y:0.0} | "); }
  return sb.ToString(); } }
