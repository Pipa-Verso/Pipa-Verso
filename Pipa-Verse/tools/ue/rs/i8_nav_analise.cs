// 11/11/2026 (item 8): FORA do Play. Põe os NavMesh dos bairros (Resources/NavMeshBairros) por um instante e mede, pela área dos
// triângulos, em cima de quê o NavMesh está (pista, calçada, outro — telhado, muro…), quanto dele não tem chão embaixo (objeto que
// sumiu do mapa depois do bake) e lista os objetos de faixa de pedestre da cena. Tira tudo no fim.
using System.Collections.Generic; using System.Linq; using UnityEngine; using UnityEngine.AI;
public static class Script {
  static string Piso(Collider c) { if (c == null) return "nada"; var n = c.name.ToLowerInvariant();
    if (n.Contains("arvore") || n.Contains("tracejado")) return "outro";
    if (n.Contains("calc") || n.Contains("passeio") || n.Contains("alameda")) return "calcada";
    if (n.StartsWith("rua") || n.Contains("asfalt") || n.Contains("avenida") || n.Contains("estrada")) return "rua";
    return "outro"; }
  public static string Run() {
    if (Application.isPlaying) return "em Play";
    var inst = new List<NavMeshDataInstance>();
    foreach (var d in Resources.LoadAll<NavMeshData>("NavMeshBairros")) inst.Add(NavMesh.AddNavMeshData(d));
    var sb = new System.Text.StringBuilder();
    try {
      var tri = NavMesh.CalculateTriangulation(); var v = tri.vertices; var ix = tri.indices; int n = ix.Length / 3;
      var area = new Dictionary<string, float>(); var nomes = new Dictionary<string, float>(); float tot = 0f, semChao = 0f, alto = 0f;
      var exSem = new List<string>();
      // faixas do trânsito (para medir quanto da "rua" do NavMesh fica longe de onde os carros andam = viela/beco)
      var seg = new List<Vector4>();
      var js = Newtonsoft.Json.Linq.JObject.Parse(Resources.Load<TextAsset>("Trafego/rede_trafego").text);
      foreach (var f in js["faixas"]) { var pts = f["pts"]; for (int k = 0; k + 1 < pts.Count(); k++) seg.Add(new Vector4((float)pts[k][0], (float)pts[k][1], (float)pts[k + 1][0], (float)pts[k + 1][1])); }
      var grade = new Dictionary<long, List<int>>(); System.Func<int,int,long> ch = (x, z) => ((long)x << 32) ^ (uint)z;
      for (int k = 0; k < seg.Count; k++) { var s4 = seg[k]; int x0 = Mathf.FloorToInt(Mathf.Min(s4.x, s4.z) / 20f) - 1, x1 = Mathf.FloorToInt(Mathf.Max(s4.x, s4.z) / 20f) + 1, z0 = Mathf.FloorToInt(Mathf.Min(s4.y, s4.w) / 20f) - 1, z1 = Mathf.FloorToInt(Mathf.Max(s4.y, s4.w) / 20f) + 1;
        for (int x = x0; x <= x1; x++) for (int z = z0; z <= z1; z++) { var kk = ch(x, z); if (!grade.TryGetValue(kk, out var l)) grade[kk] = l = new List<int>(); l.Add(k); } }
      System.Func<Vector3, float> distFaixa = q => { float best = 99f; if (!grade.TryGetValue(ch(Mathf.FloorToInt(q.x / 20f), Mathf.FloorToInt(q.z / 20f)), out var l)) return best;
        foreach (var k in l) { var s4 = seg[k]; var a2 = new Vector2(s4.x, s4.y); var b2 = new Vector2(s4.z, s4.w); var p2 = new Vector2(q.x, q.z); var ab = b2 - a2; float t = Mathf.Clamp01(Vector2.Dot(p2 - a2, ab) / Mathf.Max(1e-4f, ab.sqrMagnitude)); best = Mathf.Min(best, (a2 + ab * t - p2).magnitude); } return best; };
      var ruaDist = new float[5]; var ruaNomes = new Dictionary<string, float>();
      for (int i = 0; i < n; i++) {
        var a = v[ix[3 * i]]; var b = v[ix[3 * i + 1]]; var c = v[ix[3 * i + 2]]; float ar = Vector3.Cross(b - a, c - a).magnitude * 0.5f; if (ar < 0.01f) continue;
        var m = (a + b + c) / 3f; tot += ar; string k;
        if (Physics.Raycast(m + Vector3.up * 0.6f, Vector3.down, out var h, 1.4f, PipaVerse.Tri.MascaraCenario, QueryTriggerInteraction.Ignore)) {
          k = Piso(h.collider); if (k == "outro") { var nm = h.collider.name; nm = nm.Length > 28 ? nm.Substring(0, 28) : nm; nomes[nm] = nomes.TryGetValue(nm, out var q) ? q + ar : ar; }
          if (m.y > 2.2f && k == "outro") alto += ar;
          if (k == "rua") { float dd = distFaixa(m); ruaDist[dd < 4f ? 0 : dd < 7f ? 1 : dd < 10f ? 2 : dd < 15f ? 3 : 4] += ar; if (dd >= 10f) { var nm = h.collider.name; nm = nm.Length > 28 ? nm.Substring(0, 28) : nm; ruaNomes[nm] = ruaNomes.TryGetValue(nm, out var q2) ? q2 + ar : ar; } }
        } else { k = "SEM CHÃO"; semChao += ar; if (exSem.Count < 15 && ar > 2f) exSem.Add($"{m:F0} {ar:F0}m²"); }
        area[k] = area.TryGetValue(k, out var w) ? w + ar : ar;
      }
      sb.AppendLine($"NavMesh bairros: {n} triângulos, {tot:F0} m²");
      foreach (var kv in area.OrderByDescending(x => x.Value)) sb.AppendLine($"  {kv.Key}: {kv.Value:F0} m² ({100f * kv.Value / tot:F1}%)");
      sb.AppendLine($"  'outro' acima de y=2,2 m (telhado/laje/marquise): {alto:F0} m²");
      sb.AppendLine("  'outro' por colisor: " + string.Join(", ", nomes.OrderByDescending(x => x.Value).Take(25).Select(x => $"{x.Key} {x.Value:F0}")));
      sb.AppendLine($"  'rua' por distância da faixa de carro mais perto: <4 m {ruaDist[0]:F0} | 4-7 {ruaDist[1]:F0} | 7-10 {ruaDist[2]:F0} | 10-15 {ruaDist[3]:F0} | >15 {ruaDist[4]:F0} m²");
      sb.AppendLine("  'rua' a >10 m de faixa de carro, por colisor: " + string.Join(", ", ruaNomes.OrderByDescending(x => x.Value).Take(20).Select(x => $"{x.Key} {x.Value:F0}")));
      sb.AppendLine("  sem chão (exemplos): " + string.Join(" | ", exSem));
    } finally { foreach (var i in inst) NavMesh.RemoveNavMeshData(i); }
    // faixas de pedestre na cena
    var fx = new List<string>();
    foreach (var mf in Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Include, FindObjectsSortMode.None)) {
      var nm = mf.name.ToLowerInvariant(); if (!(nm.Contains("faixa") || nm.Contains("zebra"))) continue;
      var r = mf.GetComponent<Renderer>(); var bb = r != null ? r.bounds : new Bounds();
      fx.Add($"{mf.name} [{(mf.transform.parent != null ? mf.transform.parent.name : "-")}] v={(mf.sharedMesh != null ? mf.sharedMesh.vertexCount : 0)} centro={bb.center:F0} tam={bb.size:F0} mat={(r != null && r.sharedMaterial != null ? r.sharedMaterial.name : "-")}");
    }
    sb.AppendLine($"objetos 'faixa' na cena: {fx.Count}"); foreach (var f in fx.Take(60)) sb.AppendLine("  " + f);
    var surf = Object.FindObjectsByType<Unity.AI.Navigation.NavMeshSurface>(FindObjectsInactive.Include, FindObjectsSortMode.None);
    foreach (var s in surf) sb.AppendLine($"NavMeshSurface {s.name}: dados={(s.navMeshData != null ? s.navMeshData.name : "-")} centro={s.center} tam={s.size} coleta={s.collectObjects} camadas={s.layerMask.value}");
    return sb.ToString(); } }
