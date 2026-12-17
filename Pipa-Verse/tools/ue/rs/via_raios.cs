// diagnóstico: o que o raio vertical acerta na via z=134 (x 668..905), "fora do asfalto" no teste do trânsito
using UnityEngine; using System.Linq;
public static class Script { public static string Run() { var sb = new System.Text.StringBuilder();
  foreach (var x in new[] { 720f, 840f }) foreach (var z in new[] { 134.5f, 135f, 135.5f, 136f, 136.5f }) {
    var hs = Physics.RaycastAll(new Vector3(x, 60, z), Vector3.down, 120, ~0, QueryTriggerInteraction.Ignore).OrderBy(h => h.distance).Take(3);
    sb.Append($"({x},{z}): " + string.Join(", ", hs.Select(h => $"{h.collider.name}@{h.point.y:F2}")) + " | "); }
  return sb.ToString(); } }
