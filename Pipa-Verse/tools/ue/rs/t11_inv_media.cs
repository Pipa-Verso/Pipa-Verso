// T11 (20/10/2026) SÓ LEITURA: corredor da rua curvada da Laje Nova (Rua_do_Patio + Rampa_Direita, eixo suave em
// agentes_20-10/T11/eixo_xz.json). Mede a altura do asfalto em cada ponto do eixo (grava corredor.json) e lista todo objeto
// (malha, por vértice) que entra a < 5 m do eixo (3,5 m de meia pista + 1,5 m de calçada) na faixa de altura da rua.
using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic; using Newtonsoft.Json.Linq;
public static class Script {
  static string Cam(Transform t) { string c = t.name; for (var p = t.parent; p; p = p.parent) c = p.name + "/" + c; return c; }
  static readonly string[] Grupos = { "CasasNovas/LajeNova", "CasasNovas/LajeNova_mais", "ReeloCityBairros/Bairro_LajeNova", "RE_Postes", "RE_Fiacao", "RE_Rabiolas", "PlacasTransito_GTA4", "Moradores", "TrafegoCidade" };
  static Transform Raiz(Transform t) {
    for (var x = t; x; x = x.parent) { if (!x.parent) return x; var cp = Cam(x.parent); if (Grupos.Any(g => cp.EndsWith(g))) return x; }
    return t;
  }
  public static string Run() {
    var D = "D:/Pipa Verse/Pipa-Verse/tools/agentes_20-10/T11/";
    var arg = "@ARG@"; float meia = 6.5f; string sufixo = "_media" + (arg == "depois" ? "_depois" : "");
    var J = JObject.Parse(System.IO.File.ReadAllText(D + "eixo_media_xz.json"));
    var P = ((JArray)J["pts"]).Select(q => new Vector2((float)q[0], (float)q[1])).ToList();
    var Y = new List<float>();
    foreach (var p in P) {
      float y = float.NaN;
      foreach (var h in Physics.RaycastAll(new Vector3(p.x, 40, p.y), Vector3.down, 80, ~0, QueryTriggerInteraction.Ignore).OrderBy(h => h.distance)) {
        var c = Cam(h.collider.transform); if (c.Contains("Asfalto") || c.Contains("Calcada") || c.Contains("Patamar") || c.Contains("Chao")) { y = h.point.y; if (c.Contains("Asfalto")) break; } }
      Y.Add(y);
    }
    // preenche buracos (sem asfalto) por interpolação
    for (int i = 0; i < Y.Count; i++) if (float.IsNaN(Y[i])) { int a = i - 1; while (a >= 0 && float.IsNaN(Y[a])) a--; int b = i + 1; while (b < Y.Count && float.IsNaN(Y[b])) b++;
      Y[i] = a < 0 ? Y[b] : b >= Y.Count ? Y[a] : Mathf.Lerp(Y[a], Y[b], (i - a) / (float)(b - a)); }
    if (false) {
      var cor = new JObject { ["autor"] = "T11", ["data"] = "2026-10-20", ["rua"] = "Rua curvada da Laje Nova = Rua_do_Patio + Rampa_Direita (malha_viaria.json), eixo suavizado (Chaikin 6x, passo 0,5 m, raio mín. ~9,4 m)",
        ["sistema"] = "mundo Unity: x, y (altura do asfalto atual medida por raio), z",
        ["pista_m"] = 7.0, ["calcada_m"] = 1.5, ["meia_largura_corredor_m"] = 5.0, ["pista_meia_m"] = 3.5,
        ["inicio"] = "junta da LN_Rua_Media (8,0; 336,65)", ["fim"] = "junta com LN_Rua_Direita / Rua_do_Muro (99,05; 306,8)",
        ["pts"] = new JArray(P.Select((p, i) => new JArray(System.Math.Round(p.x, 3), System.Math.Round(Y[i], 3), System.Math.Round(p.y, 3)))) };
      System.IO.File.WriteAllText(D + "corredor.json", cor.ToString());
    }
    float Dist(Vector2 q, out int idx) { float bd = 1e9f; idx = 0; for (int i = 1; i < P.Count; i++) { var ab = P[i] - P[i - 1]; float t = Mathf.Clamp01(Vector2.Dot(q - P[i - 1], ab) / Mathf.Max(ab.sqrMagnitude, 1e-6f)); float d = (P[i - 1] + ab * t - q).magnitude; if (d < bd) { bd = d; idx = i; } } return bd; }
    var mn = new Vector2(P.Min(p => p.x) - 8, P.Min(p => p.y) - 8); var mx = new Vector2(P.Max(p => p.x) + 8, P.Max(p => p.y) + 8);
    var porRaiz = new Dictionary<Transform, (float d, int idx, float yv, int n, string parte)>();
    foreach (var mr in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None)) {
      var b = mr.bounds; if (b.max.x < mn.x || b.min.x > mx.x || b.max.z < mn.y || b.min.z > mx.y) continue;
      var c = Cam(mr.transform); if (c.Contains("MalhaViaria") || c.Contains("Patamar_") || c.Contains("Chao_") || c.Contains("Chao_grama") || c.Contains("/Asfalto") || c.Contains("/Calcadas") || c.Contains("Fios") || c.Contains("Fiacao") || c.Contains("Ramal") || c.Contains("Rabiola")) continue;
      if (!mr.enabled || !mr.gameObject.activeInHierarchy) continue;
      var mf = mr.GetComponent<MeshFilter>(); if (!mf || !mf.sharedMesh) continue; Vector3[] V; try { V = mf.sharedMesh.vertices; } catch { continue; }
      int passo = Mathf.Max(1, V.Length / 6000); var R = Raiz(mr.transform);
      for (int i = 0; i < V.Length; i += passo) { var w = mr.transform.TransformPoint(V[i]); var d = Dist(new Vector2(w.x, w.z), out var k); if (d >= meia) continue;
        float yr = Y[Mathf.Clamp(k, 0, Y.Count - 1)]; if (w.y < yr - 0.3f || w.y > yr + 8f) continue;  // abaixo do asfalto (fundação) ou muito acima (fio) não conta
        if (!porRaiz.TryGetValue(R, out var o) || d < o.d) porRaiz[R] = (d, k, w.y, (porRaiz.TryGetValue(R, out var o2) ? o2.n : 0) + 1, mr.name);
        else porRaiz[R] = (o.d, o.idx, o.yv, o.n + 1, o.parte); }
    }
    var sb = new System.Text.StringBuilder("raiz\tdist_min\tidx_eixo\ty_vert\tn_vert\tparte\tpos\trotY\n");
    foreach (var kv in porRaiz.OrderBy(k => k.Value.idx)) sb.Append($"{Cam(kv.Key)}\t{kv.Value.d:F2}\t{kv.Value.idx}\t{kv.Value.yv:F2}\t{kv.Value.n}\t{kv.Value.parte}\t{kv.Key.position.x:F2};{kv.Key.position.y:F2};{kv.Key.position.z:F2}\t{kv.Key.eulerAngles.y:F1}\n");
    System.IO.File.WriteAllText(D + "invasores" + sufixo + ".tsv", sb.ToString());
    return $"eixo {P.Count} pts, y {Y.Min():F2}..{Y.Max():F2}; invasores {porRaiz.Count}";
  }
}
