// 21/10/2026 T26: só leitura — depois: o que o raio acha na área do antigo Patio_Festival_Piso; vasos apoiados; nada mais com esse nome
using UnityEngine; using System.Linq; using System.Collections.Generic; using System.Text;
public static class Script { public static string Run() {
  Physics.SyncTransforms(); var sb = new StringBuilder(); var hits = new Dictionary<string, int>();
  sb.Append("Patio_Festival_Piso existe=" + (GameObject.Find("ReeloCityBairros/Bairro_LajeNova/Patio_Festival_Piso") != null) + "; ");
  for (float x = 7f; x <= 39f; x += 0.5f) for (float z = 322.6f; z <= 339.8f; z += 0.5f) {
    if (!Physics.Raycast(new Vector3(x, 9f, z), Vector3.down, out var h, 6f, ~0, QueryTriggerInteraction.Ignore)) { hits["(nada)"] = hits.TryGetValue("(nada)", out var q) ? q + 1 : 1; continue; }
    var k = h.collider.name; hits[k] = hits.TryGetValue(k, out var c) ? c + 1 : 1; }
  sb.Append("raios na área antiga: " + string.Join(", ", hits.OrderByDescending(k => k.Value).Select(k => k.Key + " " + k.Value)) + "; ");
  foreach (var n in new[] { "Vaso_008", "Vaso_009" }) { var g = GameObject.Find("ReeloCityBairros/Bairro_LajeNova/" + n); if (!g) continue; var b = g.GetComponentsInChildren<Renderer>().Select(r => r.bounds).Aggregate((a, c) => { a.Encapsulate(c); return a; });
    Physics.Raycast(new Vector3(b.center.x, b.min.y + 1f, b.center.z), Vector3.down, out var hv, 3f, ~0, QueryTriggerInteraction.Ignore);
    sb.Append($"{n}: base y={b.min.y:F3}, chão {hv.collider?.name} y={hv.point.y:F3}, folga={(b.min.y - hv.point.y) * 1000:F0} mm; "); }
  return sb.ToString(); } }
