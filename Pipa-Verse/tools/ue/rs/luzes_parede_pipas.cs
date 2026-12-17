// 19/10/2026 (chuva 2c) — SÓ LEITURA: luzes e emissivos perto da parede de pipas da Reelo Pipas (x 29,7, y ~2, z 53,4).
using UnityEngine; using System.Text;
public static class Script { public static string Run() {
  var p = new Vector3(29.6f, 2.0f, 53.4f); var sb = new StringBuilder();
  foreach (var l in Object.FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None)) {
    float d = Vector3.Distance(l.transform.position, p); if (d > 8f) continue;
    sb.Append($"[{l.name} {l.type} I={l.intensity:0.00} alc={l.range:0.0} d={d:0.0} pos={l.transform.position} ativa={l.isActiveAndEnabled} sombra={l.shadows}] "); }
  foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None)) {
    if ((r.bounds.center - p).sqrMagnitude > 4f * 4f) continue;
    foreach (var m in r.sharedMaterials) if (m != null && m.IsKeywordEnabled("_EMISSION")) sb.Append($"<emissivo {r.name}:{m.name} {m.GetColor("_EmissionColor")}> "); }
  return sb.ToString(); } }
