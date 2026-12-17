// 29/10/2026 (cenário T25): SÓ LEITURA — gore Rua Média x Rua do Muro (Laje Nova, x 68..98 z 303..322): inclinação do piso,
// degraus/emendas entre peças, buracos, e as rampas de travessia (rebaixo NBR 9050) perto das faixas de pedestre.
using UnityEngine; using System.Text; using System.Linq; using System.Collections.Generic;
public static class Script {
  const float X0 = 68f, X1 = 98f, Z0 = 303f, Z1 = 322f, P = 0.05f;
  public static string Run() {
    var sb = new StringBuilder();
    int NX = (int)((X1 - X0) / P) + 1, NZ = (int)((Z1 - Z0) / P) + 1; var Y = new float[NX, NZ]; var Nn = new float[NX, NZ]; var Q = new string[NX, NZ];
    int nada = 0, baixo = 0;
    for (int i = 0; i < NX; i++) for (int k = 0; k < NZ; k++) { var o = new Vector3(X0 + i * P, 12f, Z0 + k * P);
      if (Physics.Raycast(o, Vector3.down, out var h, 20f, ~0, QueryTriggerInteraction.Ignore)) { Y[i, k] = h.point.y; Nn[i, k] = h.normal.y; Q[i, k] = h.collider.name; if (h.point.y < -0.3f) baixo++; }
      else { Y[i, k] = float.NaN; nada++; } }
    sb.AppendLine($"grade {NX}x{NZ} a 5 cm: sem nada embaixo={nada}, abaixo de -0,30 m (buraco até a grama/terreno)={baixo}");
    // inclinação por peça (só piso: normal.y>0.85), percentis
    var incl = new Dictionary<string, List<float>>();
    for (int i = 1; i < NX - 1; i++) for (int k = 1; k < NZ - 1; k++) { if (float.IsNaN(Y[i, k]) || Nn[i, k] < 0.85f) continue;
      bool ok = true; foreach (var (a, b) in new[] { (i - 1, k), (i + 1, k), (i, k - 1), (i, k + 1) }) if (float.IsNaN(Y[a, b]) || Q[a, b] != Q[i, k] || Nn[a, b] < 0.85f) ok = false; if (!ok) continue;
      float gx = (Y[i + 1, k] - Y[i - 1, k]) / (2 * P), gz = (Y[i, k + 1] - Y[i, k - 1]) / (2 * P); float g = Mathf.Sqrt(gx * gx + gz * gz);
      var key = Q[i, k] + (Y[i, k] > 0 ? "" : ""); if (!incl.TryGetValue(key, out var l)) incl[key] = l = new List<float>(); l.Add(g); }
    foreach (var kv in incl.OrderByDescending(kv => kv.Value.Count)) { var l = kv.Value; l.Sort();
      sb.AppendLine($"  {kv.Key}: {l.Count * P * P:F1} m² de piso; inclinação mediana {100 * l[l.Count / 2]:F1}% p95 {100 * l[(int)(l.Count * 0.95f)]:F1}% máx {100 * l[l.Count - 1]:F1}%; acima de 8,33%: {l.Count(v => v > 0.0833f) * P * P:F1} m²; acima de 12%: {l.Count(v => v > 0.12f) * P * P:F1} m²"); }
    // degraus pequenos entre amostras vizinhas de PISO (1 a 12 cm) = emenda/serrilhado; agrupa por célula de 0,5 m
    var deg = new Dictionary<Vector2Int, (int n, float max, string q)>();
    for (int i = 0; i < NX - 1; i++) for (int k = 0; k < NZ - 1; k++) foreach (var (a, b) in new[] { (i + 1, k), (i, k + 1) }) {
      if (float.IsNaN(Y[i, k]) || float.IsNaN(Y[a, b]) || Nn[i, k] < 0.9f || Nn[a, b] < 0.9f) continue; float d = Mathf.Abs(Y[i, k] - Y[a, b]);
      if (d < 0.010f || d > 0.12f) continue; var c = new Vector2Int((int)(i * P / 0.5f), (int)(k * P / 0.5f));
      deg[c] = deg.TryGetValue(c, out var t) ? (t.n + 1, Mathf.Max(t.max, d), t.q) : (1, d, Q[i, k] + "|" + Q[a, b]); }
    sb.AppendLine($"degraus de 1 a 12 cm entre pisos vizinhos (5 cm): {deg.Values.Sum(v => v.n)} em {deg.Count} células de 0,5 m");
    foreach (var kv in deg.OrderByDescending(kv => kv.Value.n).Take(25)) sb.AppendLine($"   ({X0 + kv.Key.x * 0.5f:F1};{Z0 + kv.Key.y * 0.5f:F1}) n={kv.Value.n} máx {100 * kv.Value.max:F1} cm {kv.Value.q}");
    // faixas de pedestre na área (objetos de pintura) e o perfil da rampa de travessia: da rua até a calçada, perpendicular
    foreach (var mf in Object.FindObjectsByType<MeshFilter>(FindObjectsSortMode.None).Where(m => m.name.Contains("Faixa_branca") || m.name.Contains("Faixa_pedestre"))) {
      var b = mf.GetComponent<Renderer>().bounds; if (b.max.x < X0 - 20 || b.min.x > X1 + 20 || b.max.z < Z0 - 20 || b.min.z > Z1 + 20) continue; sb.AppendLine($"faixa: {mf.name} b=({b.min.x:F1},{b.min.z:F1})..({b.max.x:F1},{b.max.z:F1})"); }
    return sb.ToString();
  }
}
