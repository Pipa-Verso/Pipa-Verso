// T04 v4: VERIFICAÇÃO (só leitura; objetos temporários HideAndDontSave apagados no fim). Malha fechada e espessura na MALHA,
// CharacterController DE VERDADE (mesmas medidas/camada do jogador e do morador) andando contra cada muro e pelas passagens,
// NavMesh (dentro do muro, NavMesh.Raycast de um lado ao outro, caminhos pelas passagens), rotas da PeladaPES (entrada/saída)
// sem atravessar muro, grades/canteiros/Hall/lojas com colisor.
using UnityEngine; using UnityEditor; using UnityEngine.AI; using System.Linq; using System.Collections.Generic;
public static class Script {
  static string P(Transform t) { var s = t.name; while (t.parent) { t = t.parent; s = t.name + "/" + s; } return s.Replace("ReeloCityBairros/", ""); }
  static bool RayTri(Vector3 o, Vector3 d, Vector3 a, Vector3 b, Vector3 c, out float t) {
    t = 0; var e1 = b - a; var e2 = c - a; var p = Vector3.Cross(d, e2); float det = Vector3.Dot(e1, p); if (Mathf.Abs(det) < 1e-9f) return false;
    float inv = 1 / det; var s = o - a; float u = Vector3.Dot(s, p) * inv; if (u < 0 || u > 1) return false; var q = Vector3.Cross(s, e1); float v = Vector3.Dot(d, q) * inv; if (v < 0 || u + v > 1) return false;
    t = Vector3.Dot(e2, q) * inv; return t >= 0; }
  static CharacterController cc; static int mascara = ~0;
  static Vector3 Chao(Vector3 p) { if (Physics.Raycast(p + Vector3.up * 1.5f, Vector3.down, out var h, 4f, mascara, QueryTriggerInteraction.Ignore)) p.y = h.point.y; return p; }
  /// <summary>Põe o CharacterController de pé em 'ini' e anda 'dist' m na direção 'dir' em passos de 5 cm (com gravidade). Devolve quanto andou na direção.</summary>
  static float Andar(Vector3 ini, Vector3 dir, float dist) {
    cc.enabled = false; cc.transform.position = ini + Vector3.up * 0.02f; cc.enabled = true; Physics.SyncTransforms();
    var p0 = cc.transform.position; int n = Mathf.CeilToInt(dist / 0.05f);
    for (int i = 0; i < n; i++) cc.Move(dir * 0.05f + Vector3.down * 0.03f);
    return Vector3.Dot(cc.transform.position - p0, dir);
  }
  public static string Run() {
    if (EditorApplication.isPlaying || EditorApplication.isCompiling) return "ABORTADO";
    var sb = new System.Text.StringBuilder(); Physics.SyncTransforms();
    var tri = System.Type.GetType("PipaVerse.Tri, Assembly-CSharp");
    int camJog = (int)tri.GetField("CamadaJogador").GetValue(null), camMor = (int)tri.GetField("CamadaMoradores").GetValue(null); mascara = (int)tri.GetField("MascaraCenario").GetValue(null);
    var raiz = GameObject.Find("ReeloCityBairros/Bairro_Vila/Vila_Muros_T04");
    sb.AppendLine($"peças em Vila_Muros_T04: {string.Join(", ", raiz.transform.Cast<Transform>().Select(t => t.name))}");
    // ---------------- 1) malha fechada + espessura na malha
    foreach (Transform t in raiz.transform) {
      var mf = t.GetComponent<MeshFilter>(); if (!mf) continue; var m = mf.sharedMesh; var v = m.vertices; var trs = m.triangles; var M = t.localToWorldMatrix;
      var key = new Dictionary<Vector3Int, int>(); int[] id = v.Select(q => { var k = Vector3Int.RoundToInt(q * 10000f); if (!key.TryGetValue(k, out var i)) { i = key.Count; key[k] = i; } return i; }).ToArray();
      var ar = new Dictionary<(int, int), int>(); int deg = 0;
      for (int i = 0; i < trs.Length; i += 3) { if (Vector3.Cross(v[trs[i + 1]] - v[trs[i]], v[trs[i + 2]] - v[trs[i]]).magnitude < 1e-7f) deg++;
        for (int k = 0; k < 3; k++) { int a = id[trs[i + k]], b = id[trs[i + (k + 1) % 3]]; var e = a < b ? (a, b) : (b, a); ar[e] = ar.TryGetValue(e, out var n) ? n + 1 : 1; } }
      var wv = v.Select(q => M.MultiplyPoint3x4(q)).ToArray(); var t0 = m.GetTriangles(0); var t1 = m.GetTriangles(1); var esp = new List<string>();
      foreach (var bc in t.GetComponents<BoxCollider>()) { var b = bc.bounds; bool emX = b.size.x < b.size.z; var dir = emX ? Vector3.right : Vector3.forward;
        foreach (var (sub, yy) in new[] { (t0, b.min.y + (b.size.y - 0.08f) * 0.5f), (t1, b.max.y - 0.03f) }) { var o = new Vector3(b.center.x, yy, b.center.z) - dir * 3f; var hs = new List<float>();
          for (int i = 0; i < sub.Length; i += 3) if (RayTri(o, dir, wv[sub[i]], wv[sub[i + 1]], wv[sub[i + 2]], out var tt) && tt < 6f) hs.Add(tt);
          esp.Add(hs.Count >= 2 ? (hs.Max() - hs.Min()).ToString("F3") : "?"); } }
      sb.AppendLine($"  {t.name}: tris={trs.Length / 3} arestas_abertas={ar.Count(e => e.Value != 2)} degenerados={deg} espessura corpo/capa por trecho = {string.Join(" ; ", Enumerable.Range(0, esp.Count / 2).Select(i => esp[2 * i] + "/" + esp[2 * i + 1]))}");
    }
    // ---------------- 2) CharacterController real do jogador e do morador
    var ccs = Object.FindObjectsByType<CharacterController>(FindObjectsInactive.Include, FindObjectsSortMode.None);
    sb.AppendLine("CharacterControllers na cena: " + string.Join(" | ", ccs.Take(6).Select(c => $"{P(c.transform)} r={c.radius:F2} h={c.height:F2} centro={c.center:F2} degrau={c.stepOffset:F2} camada={c.gameObject.layer}")));
    var cj = ccs.FirstOrDefault(c => c.gameObject.layer == camJog); var cm = ccs.FirstOrDefault(c => c.gameObject.layer == camMor);
    var perfis = new List<(string nome, float r, float h, Vector3 centro, float degrau, float slope, float skin, int camada)> {
      cj ? ("jogador", cj.radius, cj.height, cj.center, cj.stepOffset, cj.slopeLimit, cj.skinWidth, camJog) : ("jogador (medidas do Jogador.cs: RAIO 0,32, altura 1,84, degrau 0,2, skin 0,02)", 0.32f, 1.84f, new Vector3(0, 0.92f, 0), 0.2f, 50f, 0.02f, camJog),
      cm ? ("morador", cm.radius, cm.height, cm.center, cm.stepOffset, cm.slopeLimit, cm.skinWidth, camMor) : ("morador (medidas do Morador.cs com escala 1: RAIO 0,36, altura 1,82, degrau 0,35)", 0.36f, 1.82f, new Vector3(0, 0.91f, 0), 0.35f, 50f, 0.03f, camMor),
      ("morador pequeno (escala 0,8: criança)", 0.288f, 1.456f, new Vector3(0, 0.728f, 0), 0.28f, 50f, 0.03f, camMor) };
    var go = new GameObject("t04_cc_teste"); go.hideFlags = HideFlags.HideAndDontSave; cc = go.AddComponent<CharacterController>();
    try {
      foreach (var pf in perfis) {
        go.layer = pf.camada; cc.radius = pf.r; cc.height = pf.h; cc.center = pf.centro; cc.stepOffset = Mathf.Min(pf.degrau, pf.h - 2 * pf.r); cc.slopeLimit = pf.slope; cc.skinWidth = pf.skin;
        int tot = 0, ok = 0; float pior = 9f; string piorOnde = "";
        foreach (Transform t in raiz.transform) foreach (var bc in t.GetComponents<BoxCollider>()) {
          var b = bc.bounds; bool emX = b.size.x < b.size.z; var dir = emX ? Vector3.right : Vector3.forward; var ao = emX ? Vector3.forward : Vector3.right; float L = emX ? b.size.z : b.size.x, meia = emX ? b.extents.x : b.extents.z;
          for (int s = 1; s <= 7; s++) { var c = b.center + ao * (L * (s / 8f - 0.5f));
            foreach (var sg in new[] { -1f, 1f }) { var ini = Chao(new Vector3(c.x, b.max.y + 0.5f, c.z) + dir * sg * (meia + pf.r + 1.0f));
              if (ini.y > b.max.y - 0.3f || ini.y < b.min.y - 1.0f) continue;   // do lado de fora não tem chão na altura do muro (degrau/patamar)
              tot++; Andar(ini, -dir * sg, 3f); var fim = cc.transform.position; float folga = Vector3.Dot(fim - c, dir * sg) - meia;   // distância da face do muro ao eixo da cápsula
              if (folga >= pf.r - 0.05f) ok++; if (folga < pior) { pior = folga; piorOnde = $"{t.name} {c:F1} lado {sg}"; } } } }
        sb.AppendLine($"[{pf.nome}] CharacterController r={pf.r:F2} h={pf.h:F2} andando 3 m CONTRA os muros (7 pontos por trecho, dos dois lados onde há chão): parou antes de entrar em {ok}/{tot}; menor folga eixo→face = {pior:F3} m ({piorOnde})");
        // passagens: de 3 m fora até 3 m dentro do campinho
        foreach (var (nm, x, fx) in new[] { ("oeste", 22.1f, -1f), ("leste", 51.9f, 1f) }) foreach (var sentido in new[] { "entrando", "saindo" }) {
          var fora = Chao(new Vector3(x + fx * 3f, 5f, 7.9f)); var dentro = Chao(new Vector3(x - fx * 3f, 5f, 7.9f)); var ini = sentido == "entrando" ? fora : dentro; var alvo = sentido == "entrando" ? dentro : fora;
          var d = alvo - ini; d.y = 0; float andou = Andar(ini, d.normalized, d.magnitude);
          sb.AppendLine($"[{pf.nome}] passagem {nm} {sentido}: andou {andou:F2} de {d.magnitude:F2} m {(andou > d.magnitude - 0.1f ? "(PASSOU)" : "(TRAVOU)")}"); }
        // canteiros da Arena (4 lados de 3 canteiros)
        int ct = 0, cok = 0; foreach (var n in new[] { "Canteiro_palma_000", "Canteiro_palma_020", "Canteiro_palma_041" }) { var g = GameObject.Find("ReeloCityBairros/Bairro_Arena/Paisagismo/" + n); if (!g) continue; var bc = g.GetComponent<BoxCollider>(); if (!bc) { sb.AppendLine($"  {n}: SEM colisor"); continue; }
          var b = bc.bounds; foreach (var d in new[] { Vector3.right, Vector3.left, Vector3.forward, Vector3.back }) { var ini = Chao(b.center - d * (b.extents.x + pf.r + 1.2f) + Vector3.up * 1f);
            // ponto de partida tem de estar livre (do lado encostado na arquibancada não cabe uma pessoa)
            var p0 = ini + Vector3.up * (pf.r + 0.05f); var p1 = ini + Vector3.up * (pf.h - pf.r);
            var ocup = Physics.OverlapCapsule(p0, p1, pf.r * 0.95f, mascara, QueryTriggerInteraction.Ignore).Where(k => !k.name.StartsWith("Chao") && !k.name.StartsWith("Plataforma")).Select(k => k.name).ToArray();
            if (ocup.Length > 0 || Mathf.Abs(ini.y - b.min.y) > 0.3f) { sb.AppendLine($"   ({n} lado {d}: sem espaço para a pessoa começar ({string.Join(",", ocup)}; chão y {ini.y:F2}) — não conta)"); continue; }
            ct++; Andar(ini, d, 3f); var fim = cc.transform.position; float fol = Vector3.Dot(fim - b.center, -d) - b.extents.x;
            if (fol >= pf.r - 0.05f) cok++; else sb.AppendLine($"   {n} lado {d}: folga {fol:F3} (ENTROU)"); } }
        sb.AppendLine($"[{pf.nome}] andando contra canteiros da Arena: parou em {cok}/{ct}");
        // Hall: de frente para o painel, no trecho SEM parede atrás (x = 0)
        var pg = GameObject.Find("ReeloCityBairros/Bairro_Praca/Hall_da_Fama/Hall_Exposicao/Painel_Exposicao_Fundo");
        if (pg) { var tp = pg.transform; var ini = Chao(tp.position + tp.forward * (pf.r + 1.5f) + Vector3.up * 0.5f); Andar(ini, -tp.forward, 3f); float fol = Vector3.Dot(cc.transform.position - tp.position, tp.forward);
          sb.AppendLine($"[{pf.nome}] andando contra o painel do Hall (meio, sem parede atrás): parou a {fol:F3} m do plano do painel {(fol > 0 ? "(NÃO atravessou)" : "(ATRAVESSOU)")}"); }
      }
    } finally { Object.DestroyImmediate(go); }
    // ---------------- 3) grades de ferro e lojas: raios atravessando (antes 0 bloqueados)
    foreach (var (nm, c, n) in new[] { ("Fer_forgé Praça (escada Casa1_c2)", new Vector3(931.64f, 1.91f, 121.31f), new Vector3(0, 0, 1)), ("CF_Ferro_grade Laje Nova (LN_004)", new Vector3(-43.32f, 2.82f, 253.42f), new Vector3(1, 0, 0.07f).normalized),
      ("Barbearia parede interna", new Vector3(38.65f, 1.38f, 51.30f), Vector3.forward), ("ReeloWear parede interna", new Vector3(14f, 1.3f, 51.2f), Vector3.forward), ("ReeloPipas fachada", new Vector3(21.10f, 1.60f, 55.03f), Vector3.forward), ("Hall painel", new Vector3(770f, 2.06f, 123.13f), Vector3.forward) }) {
      string r = ""; foreach (var sg in new[] { 1f, -1f }) { var o = c + n * sg * 0.4f; r += Physics.Raycast(o, -n * sg, out var h, 0.8f, ~0, QueryTriggerInteraction.Ignore) ? $" {(sg > 0 ? "frente" : "trás")}: bate em {P(h.collider.transform)} ({h.collider.GetType().Name})" : $" {(sg > 0 ? "frente" : "trás")}: ATRAVESSA"; }
      sb.AppendLine($"raio atravessando {nm}:{r}"); }
    int gSem = 0, gCom = 0; foreach (var mf in Object.FindObjectsByType<MeshFilter>(FindObjectsSortMode.None)) { var r = mf.GetComponent<MeshRenderer>(); if (!r) continue; var mt = r.sharedMaterials.FirstOrDefault(x => x); if (!mt || !(mt.name.StartsWith("Fer_forg") || mt.name.StartsWith("CF_Ferro_grade"))) continue;
      var lg = mf.GetComponentInParent<LODGroup>(); if (lg && !lg.GetLODs()[0].renderers.Contains(r)) continue; if (mf.GetComponent<Collider>()) gCom++; else gSem++; }
    sb.AppendLine($"guarda-corpos de ferro (LOD0): com colisor {gCom}, sem colisor {gSem}");
    var can = GameObject.Find("ReeloCityBairros/Bairro_Arena/Paisagismo"); int cc1 = 0, cc0 = 0; if (can) foreach (Transform t in can.transform) if (t.name.StartsWith("Canteiro_palma")) { if (t.GetComponent<Collider>()) cc1++; else cc0++; }
    sb.AppendLine($"Canteiro_palma: com colisor {cc1}, sem {cc0}");
    // ---------------- 4) NavMesh da Vila (cena) + bairros (Resources) carregados temporariamente
    var inst = new List<NavMeshDataInstance>(); foreach (var bn in new[] { "Arena", "Praca", "LajeNova", "Parque", "Centro" }) { var d = AssetDatabase.LoadAssetAtPath<NavMeshData>("Assets/PipaVerse/Resources/NavMeshBairros/" + bn + ".asset"); if (d) inst.Add(NavMesh.AddNavMeshData(d)); }
    try {
      int dentro = 0, tot = 0; var onde = new List<string>();
      foreach (Transform t in raiz.transform) foreach (var bc in t.GetComponents<BoxCollider>()) { var b = bc.bounds; bool emX = b.size.x < b.size.z; var ao = emX ? Vector3.forward : Vector3.right; float L = emX ? b.size.z : b.size.x;
        for (int s = 1; s <= 9; s++) { var c = b.center + ao * (L * (s / 10f - 0.5f)); tot++; if (NavMesh.SamplePosition(new Vector3(c.x, b.min.y + 0.1f, c.z), out var h, 0.06f, NavMesh.AllAreas) || NavMesh.SamplePosition(new Vector3(c.x, b.max.y, c.z), out h, 0.06f, NavMesh.AllAreas)) { dentro++; if (onde.Count < 5) onde.Add($"{t.name} {h.position:F2}"); } } }
      sb.AppendLine($"NavMesh DENTRO dos muros: {dentro}/{tot} pontos {string.Join(" ; ", onde)}");
      foreach (var p in new[] { new Vector3(37, 3.1f, -11.6f), new Vector3(30, 3.1f, -11.6f) }) sb.AppendLine($"  ponto antigo {p:F1} (dentro do muro do canteiro): {(NavMesh.SamplePosition(p, out var h, 0.08f, NavMesh.AllAreas) ? "TEM NavMesh (ERRO)" : "sem NavMesh")}");
      int nb = 0, nt = 0; foreach (Transform t in raiz.transform) foreach (var bc in t.GetComponents<BoxCollider>()) { var b = bc.bounds; bool emX = b.size.x < b.size.z; var dir = emX ? Vector3.right : Vector3.forward; var ao = emX ? Vector3.forward : Vector3.right; float L = emX ? b.size.z : b.size.x, meia = emX ? b.extents.x : b.extents.z;
        for (int s = 1; s <= 9; s++) { var c = b.center + ao * (L * (s / 10f - 0.5f)); foreach (var sg in new[] { -1f, 1f }) { var a = new Vector3(c.x, b.min.y, c.z) + dir * sg * (meia + 1f); if (!NavMesh.SamplePosition(a, out var ha, 0.6f, NavMesh.AllAreas)) continue; nt++;
          if (NavMesh.Raycast(ha.position, new Vector3(c.x, b.min.y, c.z) - dir * sg * (meia + 1f), out var hr, NavMesh.AllAreas)) nb++; } } }
      sb.AppendLine($"NavMesh.Raycast de um lado ao outro do muro: {nb}/{nt} bloqueados");
      var path = new NavMeshPath();
      foreach (var (nm, alvo) in new[] { ("oeste (x 17)", new Vector3(17f, 4f, 7.9f)), ("leste (x 57)", new Vector3(57f, 4f, 7.9f)), ("rua norte (37; 30)", new Vector3(37f, 4f, 30f)), ("canteiro (37; -10)", new Vector3(37f, 4f, -10f)) }) {
        if (!NavMesh.SamplePosition(new Vector3(37, 3.1f, 8), out var hi, 1f, NavMesh.AllAreas) || !NavMesh.SamplePosition(alvo, out var he, 3f, NavMesh.AllAreas)) { sb.AppendLine($"caminho campinho -> {nm}: sem NavMesh numa ponta"); continue; }
        NavMesh.CalculatePath(hi.position, he.position, NavMesh.AllAreas, path); float L = 0; for (int i = 1; i < path.corners.Length; i++) L += Vector3.Distance(path.corners[i - 1], path.corners[i]);
        var pass = path.corners.Where(q => Mathf.Abs(q.z - 7.9f) < 1.2f && (Mathf.Abs(q.x - 22.1f) < 1.5f || Mathf.Abs(q.x - 51.9f) < 1.5f)).Select(q => q.ToString("F1"));
        // o caminho não pode cruzar muro: cápsula ao longo de cada trecho
        int cruza = 0; for (int i = 1; i < path.corners.Length; i++) { var a = path.corners[i - 1] + Vector3.up * 0.65f; var b2 = path.corners[i] + Vector3.up * 0.65f; var dd = b2 - a; if (dd.magnitude < 0.01f) continue;
          foreach (var h in Physics.SphereCastAll(a, 0.2f, dd.normalized, dd.magnitude, ~0, QueryTriggerInteraction.Ignore)) if (h.collider.transform.IsChildOf(raiz.transform)) cruza++; }
        sb.AppendLine($"caminho NavMesh centro do campinho -> {nm}: {path.status}, {L:F1} m, cantos na passagem: {string.Join(" ", pass)}; trechos que cruzam muro: {cruza}"); }
      // canteiros da Arena: NavMesh dentro?
      int cd = 0, ctt = 0; if (can) foreach (Transform t in can.transform) if (t.name.StartsWith("Canteiro_palma")) { var r = t.GetComponent<Renderer>(); ctt++; if (NavMesh.SamplePosition(r.bounds.center + Vector3.up * 0.3f, out var h, 0.3f, NavMesh.AllAreas) && Mathf.Abs(h.position.x - r.bounds.center.x) < 0.6f && Mathf.Abs(h.position.z - r.bounds.center.z) < 0.6f) cd++; }
      sb.AppendLine($"NavMesh da Arena em cima/dentro dos canteiros: {cd}/{ctt}");
    } finally { foreach (var i in inst) NavMesh.RemoveNavMeshData(i); }
    // ---------------- 5) rotas da PeladaPES (mesma lógica de RotaEntrada/RotaSaida) de 8 lugares da Vila: nenhum trecho atravessa muro
    var pO = GameObject.Find("Passagem_Campinho_Oeste"); var pL = GameObject.Find("Passagem_Campinho_Leste"); var ar2 = GameObject.Find("Campinho_Interior");
    sb.AppendLine($"marcadores: Passagem_Campinho_Oeste={(pO ? pO.transform.position.ToString("F2") + " frente " + pO.transform.forward.ToString("F1") : "FALTA")} Passagem_Campinho_Leste={(pL ? pL.transform.position.ToString("F2") + " frente " + pL.transform.forward.ToString("F1") : "FALTA")} Campinho_Interior={(ar2 ? ar2.transform.position.ToString("F2") + " escala " + ar2.transform.lossyScale.ToString("F2") : "FALTA")}");
    if (pO && pL) {
      var ps = new[] { pO.transform, pL.transform }.Select(t => { var f = t.forward; f.y = 0; f.Normalize(); return (dentro: Chao(t.position - f * 1.2f), fora: Chao(t.position + f * 1.2f), saida: Chao(t.position + f * 3f)); }).ToArray();
      int rotas = 0, rotasRuins = 0; var cam = new NavMeshPath();
      foreach (var de in new[] { new Vector3(0, 3, 0), new Vector3(-30, 3, 20), new Vector3(60, 3, 40), new Vector3(10, 3, -20), new Vector3(70, 3, 0), new Vector3(37, 3, 45), new Vector3(-10, 3, 50), new Vector3(80, 3, 20) }) {
        if (!NavMesh.SamplePosition(de, out var a, 6f, NavMesh.AllAreas)) continue;
        foreach (var lugar in new[] { new Vector3(37, 3.03f, -6f), new Vector3(30, 3.03f, 12f), new Vector3(44, 3.03f, 22f) }) {
          var q = ps.OrderBy(x => Vector3.Distance(a.position, x.saida) + Vector3.Distance(x.dentro, lugar)).First(); var r = new List<Vector3> { a.position };
          if (NavMesh.SamplePosition(q.saida, out var b, 2f, NavMesh.AllAreas) && NavMesh.CalculatePath(a.position, b.position, NavMesh.AllAreas, cam) && cam.status == NavMeshPathStatus.PathComplete) r.AddRange(cam.corners.Skip(1));
          r.Add(q.saida); r.Add(q.fora); r.Add(q.dentro); r.Add(Chao(lugar)); rotas++; int cruza = 0;
          for (int i = 1; i < r.Count; i++) { var a1 = r[i - 1] + Vector3.up * 0.9f; var b1 = r[i] + Vector3.up * 0.9f; var dd = b1 - a1; if (dd.magnitude < 0.01f) continue;
            foreach (var h in Physics.SphereCastAll(a1, 0.25f, dd.normalized, dd.magnitude, ~0, QueryTriggerInteraction.Ignore)) if (h.collider.transform.IsChildOf(raiz.transform)) cruza++; }
          if (cruza > 0) rotasRuins++; } }
      sb.AppendLine($"rotas de ENTRADA da PeladaPES (8 lugares da Vila × 3 lugares no campo, ida + volta = saída pelo mesmo vão): {rotas} rotas, {rotasRuins} cruzam o muro");
    }
    // ---------------- 6) cena
    var cena = UnityEditor.SceneManagement.EditorSceneManager.GetActiveScene();
    int u115 = System.Text.RegularExpressions.Regex.Matches(System.IO.File.ReadAllText(System.IO.Path.GetFullPath(cena.path)), @"--- !u!115 ").Count;
    sb.AppendLine($"cena {cena.path}: blocos '--- !u!115' = {u115}; suja={cena.isDirty}");
    System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/agentes_21-10/T04_muros/v4_verificacao.txt", sb.ToString());
    return sb.ToString();
  }
}
