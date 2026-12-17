// O12L (15/11) — cópia do o12g_div_postes_aplicar.cs (mesmo método) para os vãos que ainda atravessam prédio: lista própria de
// postes da rede (POSTES), cada um vai para a calçada livre mais perto de onde os vãos dele não passam por prédio; os vãos/ramais
// ligados são deformados e gravados em LowPoly_Predios/Fios. Também encurta o Ramal_RE_0419 (do Poste_RE_0467) até a fachada do 248.
// Original: O12G (13/11) — postes de dentro_das_pegadas.json: cada um vai para a CALÇADA mais perto, fora do prédio, sem entrar em nada
// (raio para baixo acha calçada; cápsula do poste livre; fora de toda pegada LP_). Postes da rede (Poste_RE_*): os vãos
// Fios_RE_<a>_<b> e o Ramal_RE_<id> ligados nele são deformados (cada vértice anda o deslocamento da ponta, proporcional à posição
// ao longo do vão), viram malha nova em LowPoly_Predios/Fios e são conferidos contra prédios. ARG: "lista" (só calcula) | "aplicar".
using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic; using Newtonsoft.Json.Linq;
public static class Script {
  const string ARG = "aplicar";
  // poste -> destino proposto (x, z): 0005/0006 para a calçada oeste da avenida (o beira-mar está em cima do canteiro), 0500/0501
  // para a calçada oeste da rua (o 99 ocupa a calçada leste), 0542 para oeste (o vão 0461_0542 raspava a quina do B58)
  static readonly Dictionary<string, Vector2> POSTES = new Dictionary<string, Vector2> {
    { "Poste_RE_0005", new Vector2(-219.0f, 215.23f) }, { "Poste_RE_0006", new Vector2(-219.0f, 249.22f) },
    { "Poste_RE_0500", new Vector2(206.0f, 421.45f) }, { "Poste_RE_0501", new Vector2(206.0f, 451.37f) }, { "Poste_RE_0542", new Vector2(466.0f, 440.52f) } }; const string PF = "Assets/PipaVerse/Cenario/LowPoly_Predios/Fios";
  static bool Calcada(string n) { n = n.ToLowerInvariant(); return n.Contains("calc") || n.Contains("passeio") || n.Contains("alameda"); }
  public static string Run() {
    if (EditorApplication.isPlaying) return "ERRO: em Play";
    bool aplicar = ARG == "aplicar"; int mask = PipaVerse.Tri.MascaraCenario;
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
    var lista = new JArray(POSTES.Where(kv => postesRE.ContainsKey(kv.Key)).Select(kv => new JObject { ["objeto"] = kv.Key, ["tipo"] = "poste_rede", ["predio"] = "-", ["destino_proposto"] = new JArray(kv.Value.x, kv.Value.y) }));
    var pendentes = new HashSet<string>(lista.Select(i => (string)i["objeto"]));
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
      foreach (var c in cands) {
        if (EmPredio(c, tipo == "poste_rede" ? 1.6f : 0.45f)) continue;
        RaycastHit hit = default; bool tem = false;
        foreach (var h in Physics.RaycastAll(c + Vector3.up * 30f, Vector3.down, 60f, mask, QueryTriggerInteraction.Ignore).OrderBy(h => h.distance)) { if (Ign(h.collider)) continue; hit = h; tem = true; break; }
        if (!tem || !Calcada(hit.collider.name) || Mathf.Abs(hit.point.y - chao0) > 0.6f) continue;   // calçada na superfície (não a de baixo da terra)
        if (tipo == "poste_rede" && !VaosLivres(nome, new Vector3(c.x, chao0, c.z))) continue;
        var b = hit.point + Vector3.up * 0.3f; var topo = hit.point + Vector3.up * 8.5f;
        var cruz = Physics.OverlapCapsule(b, topo, 0.35f, ~0, QueryTriggerInteraction.Ignore).Where(cl => !meus.Contains(cl) && cl != hit.collider && !Calcada(cl.name)).ToList();
        if (planejado.Values.Any(q => new Vector2(q.x - c.x, q.z - c.z).magnitude < 3f)) continue;   // outro poste já posto aqui perto
        if (cruz.Count > 0) continue;
        achou = new Vector3(c.x, hit.point.y + acima, c.z); chaoNome = hit.collider.name; break; }
      if (achou == null) { log.Add($"{nome} ({tipo}): SEM calçada livre em 6 m — NÃO movido"); falha++; continue; }
      var d = achou.Value - t.position; antes[nome] = t.position; delta[nome] = d;
      log.Add($"{nome} ({tipo}, {it["predio"]}): {t.position} -> {achou.Value} ({d.magnitude:F2} m) calçada '{chaoNome}'");
      planejado[nome] = achou.Value;
      if (aplicar) { Undo.RecordObject(t, "o12l"); t.position = achou.Value; } ok++;
    }
    // fios: vãos e ramais ligados aos postes da rede movidos
    int fiosMudados = 0; var atravessa = new List<string>();
    // ramais: posição antiga/deslocamento dos postes movidos agora + o Poste_RE_0576 (movido pelo O12G em 13/11; o Ramal_RE_0416 dele
    // ficou pendurado no lugar antigo porque o script ligava ramal a poste pelo número)
    var antesR = new Dictionary<string, Vector3>(antes); var deltaR = new Dictionary<string, Vector3>(delta); var ramais = new Dictionary<Transform, string>();
    if (postesRE.ContainsKey("Poste_RE_0576") && !antesR.ContainsKey("Poste_RE_0576")) { antesR["Poste_RE_0576"] = new Vector3(426.12f, 0.15f, 364.58f); deltaR["Poste_RE_0576"] = postesRE["Poste_RE_0576"].position - antesR["Poste_RE_0576"]; deltaR["Poste_RE_0576"] = new Vector3(deltaR["Poste_RE_0576"].x, 0, deltaR["Poste_RE_0576"].z); }
    foreach (var mf in fios) {
      var partes = mf.name.Split('_'); // Fios_RE_a_b  |  Ramal_RE_a
      string[] ids;
      if (mf.name.StartsWith("Fios_RE_")) ids = new[] { "Poste_RE_" + partes[2], "Poste_RE_" + partes[3].Split('.')[0] };
      else { // ramal: a malha toda (pai + filho) é do poste cuja posição ANTIGA fica a <= 2 m da ponta alta do vão
        var raizR = mf.transform.parent != null && mf.transform.parent.name.StartsWith("Ramal_RE_") ? mf.transform.parent : mf.transform;
        var topo = raizR.GetComponentsInChildren<MeshFilter>(true).SelectMany(q => q.sharedMesh.vertices.Select(v => q.transform.TransformPoint(v))).OrderByDescending(v => v.y).First();
        var dono = antesR.Where(kv => new Vector2(kv.Value.x - topo.x, kv.Value.z - topo.z).magnitude <= 2f).Select(kv => kv.Key).FirstOrDefault();
        ids = dono != null ? new[] { dono } : new[] { "-" }; }
      bool ramal = !mf.name.StartsWith("Fios_RE_");
      if (ramal) { var rz = mf.transform.parent != null && mf.transform.parent.name.StartsWith("Ramal_RE_") ? mf.transform.parent : mf.transform;
        if (deltaR.ContainsKey(ids[0]) && !ramais.ContainsKey(rz)) ramais[rz] = ids[0]; continue; }   // ramais: depois, pela raiz (pai + filho juntos)
      if (!ids.Any(i => delta.ContainsKey(i))) continue;
      var m0 = mf.sharedMesh; var vs = m0.vertices; var w = vs.Select(v => mf.transform.TransformPoint(v)).ToArray();
      Vector3 A, B, dA, dB;
      if (ids.Length == 2) {
        A = antes.TryGetValue(ids[0], out var a0) ? a0 : postesRE[ids[0]].position; B = antes.TryGetValue(ids[1], out var b0) ? b0 : postesRE[ids[1]].position;
        dA = delta.TryGetValue(ids[0], out var x0) ? x0 : Vector3.zero; dB = delta.TryGetValue(ids[1], out var x1) ? x1 : Vector3.zero;
      } else { A = antesR[ids[0]]; dA = deltaR[ids[0]]; dB = Vector3.zero; B = w.OrderByDescending(v => new Vector2(v.x - A.x, v.z - A.z).sqrMagnitude).First(); }
      var ab = new Vector2(B.x - A.x, B.z - A.z); float L2 = Mathf.Max(ab.sqrMagnitude, 1e-4f);
      for (int i = 0; i < w.Length; i++) { float tt = Mathf.Clamp01(Vector2.Dot(new Vector2(w[i].x - A.x, w[i].z - A.z), ab) / L2); w[i] += dA * (1 - tt) + dB * tt; }
      // fio atravessando prédio? (amostra dos vértices contra as pegadas LP_ e os colisores de prédio)
      int dentro = w.Count(v => FioEmPredio(v, 0f) || Physics.CheckSphere(v, 0.04f, mask, QueryTriggerInteraction.Ignore) && Physics.OverlapSphere(v, 0.04f, mask).Any(cl => cl.GetComponentInParent<LODGroup>() != null && cl.GetComponentInParent<LODGroup>().name.StartsWith("LP_")));
      if (dentro > 0) atravessa.Add($"{mf.name}: {dentro} vértices dentro de prédio");
      log.Add($"fio {mf.name}: {w.Length} vértices ajustados (ΔA {dA.magnitude:F2} m, ΔB {dB.magnitude:F2} m){(dentro > 0 ? " ATRAVESSA PRÉDIO" : "")}");
      if (aplicar) {
        var m1 = Object.Instantiate(m0); m1.name = mf.name + "_o12l";
        m1.vertices = w.Select(v => mf.transform.InverseTransformPoint(v)).ToArray(); m1.RecalculateBounds();
        var cam = $"{PF}/{mf.name}.asset"; if (AssetDatabase.LoadAssetAtPath<Mesh>(cam) != null) AssetDatabase.DeleteAsset(cam);
        AssetDatabase.CreateAsset(m1, cam); Undo.RecordObject(mf, "o12l"); mf.sharedMesh = m1;
        var mc = mf.GetComponent<MeshCollider>(); if (mc != null) mc.sharedMesh = m1; }
      fiosMudados++;
    }
    // RAMAIS (pai = peça da ponta da casa, filho = vão), juntos: P = ponta alta (poste), E = ponta mais longe (casa).
    //  1) a ponta do poste anda o deslocamento do poste (peso 1 - t ao longo de P->E);
    //  2) se a reta poste->casa entra num prédio LP_ (pegada visível), a ponta da casa vem até a fachada (5 cm para fora): o ramal
    //     termina na parede que ele encontra primeiro (ramal antigo ia até o prédio velho / o 248 ia até o meio do prédio).
    void Ramal(Transform raiz, Vector3 dPole, string motivo) {
      var mfs = raiz.GetComponentsInChildren<MeshFilter>(true).Where(q => q.sharedMesh != null).ToList();
      var tudo = mfs.SelectMany(q => q.sharedMesh.vertices.Select(v => q.transform.TransformPoint(v))).ToList();
      var P = tudo.OrderByDescending(v => v.y).First(); var E = tudo.OrderByDescending(v => new Vector2(v.x - P.x, v.z - P.z).sqrMagnitude).First();
      var P2 = P + dPole; var dirH = new Vector3(E.x - P2.x, 0, E.z - P2.z); float Lh = Mathf.Max(dirH.magnitude, 0.01f);
      float tin = 1f; for (int k = 1; k <= 2000; k++) { float tt = k / 2000f; var q = P2 + dirH * tt; q.y = 3.4f; if (EmPredio(q, 0.05f)) { tin = tt; break; } }
      var E2 = tin < 1f ? P2 + dirH * Mathf.Max(0.02f, tin - 0.05f / Lh) : new Vector3(E.x, P2.y, E.z); var dE = new Vector3(E2.x - E.x, 0, E2.z - E.z);
      var ab0 = new Vector2(E.x - P.x, E.z - P.z); float L20 = Mathf.Max(ab0.sqrMagnitude, 1e-4f);
      var ab1 = new Vector2(E.x - P2.x, E.z - P2.z); float L21 = Mathf.Max(ab1.sqrMagnitude, 1e-4f);
      log.Add($"ramal {raiz.name} ({motivo}): poste {P:F2} -> {P2:F2}; casa {E:F2} -> ({E2.x:F2}, {E.y:F2}, {E2.z:F2}){(tin < 1f ? " (até a fachada)" : "")}");
      foreach (var mf in mfs) {
        var m0 = mf.sharedMesh; var w = m0.vertices.Select(v => mf.transform.TransformPoint(v)).ToArray();
        for (int i = 0; i < w.Length; i++) { float t0 = Mathf.Clamp01(Vector2.Dot(new Vector2(w[i].x - P.x, w[i].z - P.z), ab0) / L20); w[i] += dPole * (1 - t0); }
        for (int i = 0; i < w.Length; i++) { float t1 = Mathf.Clamp01(Vector2.Dot(new Vector2(w[i].x - P2.x, w[i].z - P2.z), ab1) / L21); w[i] += dE * t1; }
        int dentro = w.Count(v => FioEmPredio(v, 0f));
        log.Add($"  fio {mf.name}: {w.Length} vértices{(dentro > 0 ? " ATRAVESSA PRÉDIO (" + dentro + ")" : "")}"); if (dentro > 0) atravessa.Add($"{mf.name}: {dentro} vértices dentro de prédio");
        if (aplicar) {
          var m1 = Object.Instantiate(m0); m1.name = mf.name + "_o12l"; m1.vertices = w.Select(v => mf.transform.InverseTransformPoint(v)).ToArray(); m1.RecalculateBounds();
          var cam = $"{PF}/{mf.name}.asset"; if (AssetDatabase.LoadAssetAtPath<Mesh>(cam) != null) AssetDatabase.DeleteAsset(cam);
          AssetDatabase.CreateAsset(m1, cam); Undo.RecordObject(mf, "o12l"); mf.sharedMesh = m1; }
        fiosMudados++; }
    }
    foreach (var kv in ramais) Ramal(kv.Key, deltaR[kv.Value], "poste " + kv.Value + " movido");
    // Ramal_RE_0419 (pendurado no Poste_RE_0467): a ponta da casa ia até o meio do 248
    var r419 = rede.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "Ramal_RE_0419");
    if (r419 != null) Ramal(r419, Vector3.zero, "ponta dentro do 248");
    if (aplicar) { AssetDatabase.SaveAssets(); UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene()); }
    System.IO.File.WriteAllText($"D:/Pipa Verse/Pipa-Verse/tools/agentes_2026-11-12/o12l/fios_postes_{ARG}.txt", string.Join("\n", log) + "\n\nFIOS QUE ATRAVESSAM PRÉDIO:\n" + string.Join("\n", atravessa));
    return $"{(aplicar ? "APLICADO" : "LISTA")}: postes movidos {ok}, sem calçada {falha}, fios ajustados {fiosMudados}, fios atravessando prédio {atravessa.Count}";
  }
}
