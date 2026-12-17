// O12L (15/11): no Play — cada carro do trânsito (Motorista, colisores dele) contra os prédios LP_* carregados e as casas CasaNova_*
// (Physics.ComputePenetration). Acumula entre chamadas (AppDomain): pior penetração por carro×prédio. @ARG@ = "medir" | "total".
using UnityEngine; using System.Linq; using System.Text; using System.Collections.Generic;
public static class Script {
  const string CH = "o12l_carros";
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    var tot = System.AppDomain.CurrentDomain.GetData(CH) as Dictionary<string, float> ?? new Dictionary<string, float>();
    var n = (int[])(System.AppDomain.CurrentDomain.GetData(CH + "_n") ?? new int[3]);
    if ("@ARG@" == "total") { var s = new StringBuilder($"medições {n[0]}, carros vistos (soma) {n[1]}, prédios/casas (soma) {n[2]}; carro dentro de prédio/casa: {tot.Count}\n"); foreach (var kv in tot.OrderByDescending(k => k.Value)) s.Append($"{kv.Key}: {kv.Value:F2} m\n"); return s.ToString(); }
    var predios = new List<(string, Collider)>();
    foreach (var lg in Object.FindObjectsByType<LODGroup>(FindObjectsSortMode.None)) if (lg.name.StartsWith("LP_") && !lg.name.Contains("_medio") && !lg.name.Contains("LOD1")) { var b = lg.GetComponentInChildren<BoxCollider>(); if (b != null) predios.Add((lg.name, b)); }
    foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None)) if (t.name.StartsWith("CasaNova_")) foreach (var c in t.GetComponentsInChildren<Collider>()) { if (c.isTrigger) continue; var bb = c.bounds; if (bb.max.y - bb.min.y < 0.6f) continue; predios.Add((t.name, c)); }
    var carros = Object.FindObjectsByType<PipaVerse.Motorista>(FindObjectsSortMode.None).Where(m => m.isActiveAndEnabled).ToList();
    int novos = 0;
    foreach (var m in carros) foreach (var cc in m.GetComponentsInChildren<Collider>()) {
      if (cc.isTrigger) continue; var cb = cc.bounds;
      foreach (var (nome, pc) in predios) {
        if (!pc.bounds.Intersects(cb)) continue;
        if (pc is MeshCollider mc && !mc.convex) { if (!pc.bounds.Contains(cb.center)) continue; }
        if (Physics.ComputePenetration(cc, cc.transform.position, cc.transform.rotation, pc, pc.transform.position, pc.transform.rotation, out var dir, out var dist) && dist > 0.02f) {
          var k = m.name + " x " + nome; if (!tot.ContainsKey(k)) novos++; tot[k] = Mathf.Max(tot.TryGetValue(k, out var v) ? v : 0, dist); }
      }
    }
    n[0]++; n[1] += carros.Count; n[2] += predios.Count;
    System.AppDomain.CurrentDomain.SetData(CH, tot); System.AppDomain.CurrentDomain.SetData(CH + "_n", n);
    return $"carros {carros.Count}, prédios+casas {predios.Count}, dentro agora/novos {novos}, total {tot.Count}";
  }
}
