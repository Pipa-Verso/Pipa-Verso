// O12G (13/11) — postes de dentro_das_pegadas.json: cada um vai para a CALÇADA mais perto, fora do prédio, sem entrar em nada
// (raio para baixo acha calçada; cápsula do poste livre; fora de toda pegada LP_). Postes da rede (Poste_RE_*): os vãos
// Fios_RE_<a>_<b> e o Ramal_RE_<id> ligados nele são deformados (cada vértice anda o deslocamento da ponta, proporcional à posição
// ao longo do vão), viram malha nova em LowPoly_Predios/Fios e são conferidos contra prédios. ARG: "lista" (só calcula) | "aplicar".
using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic; using Newtonsoft.Json.Linq;
public static class Script {
  const string ARG = "lista"; const string PF = "Assets/PipaVerse/Cenario/LowPoly_Predios/Fios";
  static bool Calcada(string n) { n = n.ToLowerInvariant(); return n.Contains("calc") || n.Contains("passeio") || n.Contains("alameda"); }
  public static string Run() {
    if (EditorApplication.isPlaying) return "ERRO: em Play";
    bool aplicar = ARG == "aplicar"; int mask = PipaVerse.Tri.MascaraCenario;
    var lista = JArray.Parse(System.IO.File.ReadAllText("D:/Pipa Verse/Pipa-Verse/tools/agentes_2026-11-12/o12g/exportar/dentro_das_pegadas.json"));
    var integ = JObject.Parse(System.IO.File.ReadAllText("D:/Pipa Verse/Pipa-Verse/tools/agentes_2026-11-12/o12g/exportar/integracao_lp.json"));
    var lps = Object.FindObjectsByType<LODGroup>(FindObjectsInactive.Include, FindObjectsSortMode.None).Where(l => l.name.StartsWith("LP_")).Select(l => l.transform).ToList();
    var peg = lps.ToDictionary(t => t, t => integ[t.name.Substring(3)]["pegada_m"].ToObject<float[]>());
    var tipoLP = lps.ToDictionary(t => t, t => (string)integ[t.name.Substring(3)]["tipo"]);
    var corpo = lps.ToDictionary(t => t, t => t.GetComponent<BoxCollider>());
    // fio x prédio: dentro do CORPO (caixa do colisor) = cruza; na faixa de marquise/sacada só cruza abaixo de 5,8 m (marquise)
    // ou se o prédio tem sacada (tipos C, D, E, G, J)
    bool FioEmPredio(Vector3 w, float folga) { foreach (var t in lps) { var l = t.InverseTransformPoint(w); var p = peg[t]; var bc = corpo[t];
        if (bc != null) { var d = l - bc.center; if (Mathf.Abs(d.x) < bc.size.x / 2 + folga && Mathf.Abs(d.y) < bc.size.y / 2 + 0.3f && Mathf.Abs(d.z) < bc.size.z / 2 + folga) return true; }
        if (Mathf.Abs(l.x) < p[0] / 2 + folga && Mathf.Abs(l.z) < p[1] / 2 + folga && l.y < p[2] + 0.5f && (l.y < 5.4f || "CDEGJ".Contains(tipoLP[t]))) return true; } return false; }
    bool EmPredio(Vector3 w, float folga) { foreach (var t in lps) { var l = t.InverseTransformPoint(w); var p = peg[t]; if (Mathf.Abs(l.x) < p[0] / 2 + folga && Mathf.Abs(l.z) < p[1] / 2 + folga && l.y < p[2] + 0.5f) return true; } return false; }
    var rede = GameObject.Find("ReeloCityBairros/RedeEletrica"); var bairro = GameObject.Find("ReeloCityBairros/Bairro_Centro");
    var fios = rede.GetComponentsInChildren<MeshFilter>(true).Where(m => m.name.StartsWith("Fios_RE_") || m.name.StartsWith("Ramal_RE_")).ToList();
    var postesRE = rede.GetComponentsInChildren<Transform>(true).Where(t => t.name.StartsWith("Poste_RE_")).GroupBy(t => t.name).ToDictionary(g => g.Key, g => g.First());
    if (aplicar && !AssetDatabase.IsValidFolder(PF)) AssetDatabase.CreateFolder("Assets/PipaVerse/Cenario/LowPoly_Predios", "Fios");
    Physics.SyncTransforms();
    var planejado = new Dictionary<string, Vector3>();
    var pendentes = new HashSet<string>(lista.Where(i => (string)i["tipo"] == "poste_rede").Select(i => ((string)i["objeto"]).Split('/').Last()));
    // vizinhos de cada poste da rede (pelos nomes dos vãos) e ponta do ramal
    var viz = new Dictionary<string, List<string>>();
    foreach (var mf in fios.Where(f => f.name.StartsWith("Fios_RE_"))) { var pp = mf.name.Split('_'); var a = "Poste_RE_" + pp[2]; var b = "Poste_RE_" + pp[3].Split('.')[0];
      if (!viz.ContainsKey(a)) viz[a] = new List<string>(); if (!viz.ContainsKey(b)) viz[b] = new List<string>(); if (!viz[a].Contains(b)) viz[a].Add(b); if (!viz[b].Contains(a)) viz[b].Add(a); }
    bool VaosLivres(string nome, Vector3 cand) {
      if (!viz.ContainsKey(nome)) return true;
      foreach (var o in viz[nome]) { if (pendentes.Contains(o) && !planejado.ContainsKey(o)) continue;   // o vizinho também vai mudar: confere quando ele for posto
        var q = planejado.TryGetValue(o, out var pq) ? pq : (postesRE.TryGetValue(o, out var to) ? to.position : cand);
        for (int k = 1; k < 20; k++) { var w = Vector3.Lerp(cand, q, k / 20f); w.y = 7f; if (FioEmPredio(w, 1.3f)) return false; } }   // 1,3 m: os cabos ficam na ponta da cruzeta, até ~1,2 m do eixo do poste
      return true; }
    var log = new List<string>(); var delta = new Dictionary<string, Vector3>(); var antes = new Dictionary<string, Vector3>(); int ok = 0, falha = 0;
    foreach (var it in lista.OrderBy(i => (string)i["tipo"] == "poste_rede" ? 1 : 0).ThenByDescending(i => (string)i["objeto"])) {
      var tipo = (string)it["tipo"]; if (tipo == "arvore") continue;
      var nome = ((string)it["objeto"]).Split('/').Last();
      Transform t = tipo == "poste_rede" ? (postesRE.TryGetValue(nome, out var x) ? x : null) : bairro.transform.Find(nome);
      if (t == null) { log.Add($"{nome}: NÃO ACHADO"); falha++; continue; }
      var meus = t.GetComponentsInChildren<Collider>(true);
      bool Ign(Collider c) { if (meus.Contains(c)) return true; var lg = c.GetComponentInParent<LODGroup>(); return lg != null && lg.name.StartsWith("LP_"); }
      // chão atual sob o poste (ignora o próprio poste)
      float chao0 = t.position.y; foreach (var h in Physics.RaycastAll(t.position + Vector3.up * 30f, Vector3.down, 60f, mask, QueryTriggerInteraction.Ignore).OrderBy(h => h.distance)) { if (Ign(h.collider)) continue; chao0 = h.point.y; break; }
      float acima = t.position.y - chao0;
      // candidatos: destino proposto, depois anéis em volta (0,25 m) até 6 m, do mais perto ao mais longe
      var dp = it["destino_proposto"].ToObject<float[]>(); var cands = new List<Vector3> { new Vector3(dp[0], t.position.y, dp[1]) };
      for (float r = 0.25f; r <= 25f; r += (r < 12f ? 0.25f : 0.5f)) for (int a = 0; a < 24; a++) { float ang = a * Mathf.PI * 2 / 24; cands.Add(new Vector3(t.position.x + Mathf.Cos(ang) * r, t.position.y, t.position.z + Mathf.Sin(ang) * r)); }
      Vector3? achou = null; string chaoNome = "";
      var mot = new Dictionary<string, int>(); void M(string k) { mot.TryGetValue(k, out var q); mot[k] = q + 1; }
      foreach (var c in cands) {
        if (EmPredio(c, tipo == "poste_rede" ? 1.6f : 0.45f)) { M("em_predio"); continue; }
        RaycastHit hit = default; bool tem = false;
        foreach (var h in Physics.RaycastAll(c + Vector3.up * 30f, Vector3.down, 60f, mask, QueryTriggerInteraction.Ignore).OrderBy(h => h.distance)) { if (Ign(h.collider)) continue; hit = h; tem = true; break; }
        if (!tem) { M("sem_chao"); continue; }
        if (Mathf.Abs(hit.point.y - chao0) > 0.6f) { M("chao_y_" + hit.collider.name); continue; }
        if (!Calcada(hit.collider.name)) { M("piso_" + hit.collider.name); continue; }
        if (tipo == "poste_rede" && !VaosLivres(nome, new Vector3(c.x, chao0, c.z))) { M("vao_cruza_predio"); continue; }
        var b = hit.point + Vector3.up * 0.3f; var topo = hit.point + Vector3.up * 8.5f;
        var cruz = Physics.OverlapCapsule(b, topo, 0.35f, ~0, QueryTriggerInteraction.Ignore).Where(cl => !meus.Contains(cl) && cl != hit.collider && !Calcada(cl.name)).ToList();
        if (planejado.Values.Any(q => new Vector2(q.x - c.x, q.z - c.z).magnitude < 3f)) continue;   // outro poste já posto aqui perto
        if (cruz.Count > 0) { M("bate_em_" + cruz[0].name); continue; }
        achou = new Vector3(c.x, hit.point.y + acima, c.z); chaoNome = hit.collider.name; break; }
      if (achou == null) { log.Add($"{nome} ({tipo}) em {t.position}: SEM — " + string.Join(", ", mot.OrderByDescending(k => k.Value).Take(7).Select(k => k.Key + "=" + k.Value))); falha++; continue; }
      var d = achou.Value - t.position; antes[nome] = t.position; delta[nome] = d;
      log.Add($"{nome} ({tipo}, {it["predio"]}): {t.position} -> {achou.Value} ({d.magnitude:F2} m) calçada '{chaoNome}'");
      planejado[nome] = achou.Value;
      if (aplicar) { Undo.RecordObject(t, "o12g"); t.position = achou.Value; } ok++;
    }
    // fios: vãos e ramais ligados aos postes da rede movidos
    int fiosMudados = 0; var atravessa = new List<string>();
    foreach (var mf in fios) {
      var partes = mf.name.Split('_'); // Fios_RE_a_b  |  Ramal_RE_a
      var ids = mf.name.StartsWith("Fios_RE_") ? new[] { "Poste_RE_" + partes[2], "Poste_RE_" + partes[3].Split('.')[0] } : new[] { "Poste_RE_" + partes[2].Split('.')[0] };
      if (!ids.Any(i => delta.ContainsKey(i))) continue;
      var m0 = mf.sharedMesh; var vs = m0.vertices; var w = vs.Select(v => mf.transform.TransformPoint(v)).ToArray();
      Vector3 A, B, dA, dB;
      if (ids.Length == 2) {
        A = antes.TryGetValue(ids[0], out var a0) ? a0 : postesRE[ids[0]].position; B = antes.TryGetValue(ids[1], out var b0) ? b0 : postesRE[ids[1]].position;
        dA = delta.TryGetValue(ids[0], out var x0) ? x0 : Vector3.zero; dB = delta.TryGetValue(ids[1], out var x1) ? x1 : Vector3.zero;
      } else { A = antes[ids[0]]; dA = delta[ids[0]]; dB = Vector3.zero; B = w.OrderByDescending(v => new Vector2(v.x - A.x, v.z - A.z).sqrMagnitude).First(); }
      var ab = new Vector2(B.x - A.x, B.z - A.z); float L2 = Mathf.Max(ab.sqrMagnitude, 1e-4f);
      for (int i = 0; i < w.Length; i++) { float tt = Mathf.Clamp01(Vector2.Dot(new Vector2(w[i].x - A.x, w[i].z - A.z), ab) / L2); w[i] += dA * (1 - tt) + dB * tt; }
      // fio atravessando prédio? (amostra dos vértices contra as pegadas LP_ e os colisores de prédio)
      int dentro = w.Count(v => FioEmPredio(v, 0f) || Physics.CheckSphere(v, 0.04f, mask, QueryTriggerInteraction.Ignore) && Physics.OverlapSphere(v, 0.04f, mask).Any(cl => cl.GetComponentInParent<LODGroup>() != null && cl.GetComponentInParent<LODGroup>().name.StartsWith("LP_")));
      if (dentro > 0) { var vv = w.First(v => FioEmPredio(v, 0f) || Physics.OverlapSphere(v, 0.04f, mask).Any(cl => cl.GetComponentInParent<LODGroup>() != null && cl.GetComponentInParent<LODGroup>().name.StartsWith("LP_")));
        var quem = lps.Where(t => { var l = t.InverseTransformPoint(vv); var p = peg[t]; return Mathf.Abs(l.x) < p[0] / 2 && Mathf.Abs(l.z) < p[1] / 2; }).Select(t => t.name).FirstOrDefault() ?? string.Join(",", Physics.OverlapSphere(vv, 0.04f, mask).Select(c => c.name));
        atravessa.Add($"{mf.name}: {dentro} vértices dentro de prédio; ex. {vv} em {quem}"); }
      log.Add($"fio {mf.name}: {w.Length} vértices ajustados (ΔA {dA.magnitude:F2} m, ΔB {dB.magnitude:F2} m){(dentro > 0 ? " ATRAVESSA PRÉDIO" : "")}");
      if (aplicar) {
        var m1 = Object.Instantiate(m0); m1.name = mf.name + "_o12g";
        m1.vertices = w.Select(v => mf.transform.InverseTransformPoint(v)).ToArray(); m1.RecalculateBounds();
        var cam = $"{PF}/{mf.name}.asset"; if (AssetDatabase.LoadAssetAtPath<Mesh>(cam) != null) AssetDatabase.DeleteAsset(cam);
        AssetDatabase.CreateAsset(m1, cam); Undo.RecordObject(mf, "o12g"); mf.sharedMesh = m1;
        var mc = mf.GetComponent<MeshCollider>(); if (mc != null) mc.sharedMesh = m1; }
      fiosMudados++;
    }
    if (aplicar) { AssetDatabase.SaveAssets(); UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene()); }
    System.IO.File.WriteAllText($"D:/Pipa Verse/Pipa-Verse/tools/agentes_2026-11-12/o12g/div_postes_diag.txt", string.Join("\n", log) + "\n\nFIOS QUE ATRAVESSAM PRÉDIO:\n" + string.Join("\n", atravessa));
    return $"{(aplicar ? "APLICADO" : "LISTA")}: postes movidos {ok}, sem calçada {falha}, fios ajustados {fiosMudados}, fios atravessando prédio {atravessa.Count}";
  }
}
