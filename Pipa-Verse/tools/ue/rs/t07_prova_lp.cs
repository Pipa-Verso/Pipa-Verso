// t07 PROVA LP (rodada LP, 15/11/2026) — "As janelas aqui estão bugadas, ó" (vídeo Prédios.mp4) nos 82 prédios LOW POLY (LP_*, O12G),
// que entraram no lugar dos Predio_Q*/T31_* onde o t07 tinha consertado o LOD1 esmagado (__q20 -> __j).
// Roda DENTRO de um Play já aberto com a cidade carregada (núcleo gerado + setores). Não entra/sai do Play, não grava cena/.cs, não troca
// o save. Run() só inicia a corrotina (~4–5 min); registro em tools/agentes_12-11/t07_janelas_predios/rodada_lp/registro.txt (linha FIM).
// Para cada LP_* da lista (rodada_lp/lp_lista.txt, as posições do Play de 15/11 do o12k): leva o jogador a ~22 m, câmera olhando o prédio
// (o anel PERTO do streaming é pelo campo de visão), espera a raiz LP_<nome> com LODGroup carregar e mede:
//   (a) material bugado: renderer do LOD0/LOD1 (e da cópia _medio, se carregada) com material nulo, a menos que submalhas, shader de erro/não
//       suportado, material que não é LP_* (o importador poria o padrão) ou atlas sem textura (_BaseMap);
//   (b) janela "garrancho": triângulo do atlas (LP_Fachada_Atlas 4x4, LP_Colonial_Atlas 2x2) com UV atravessando a borda da célula
//       (a janela pegaria pedaço de outra célula);
//   (c) LOD1 velho (cache dos setores, defeito do 117 em 13/11): caixa do LOD1 (e do _medio) longe da do LOD0 (> 1,5 m no tamanho ou > 1 m no centro);
//   (d) peças __q20 (LOD1 esmagado antigo) em QUALQUER LODGroup carregado nas paradas: tem de ser 0.
// Fotos (câmera do jogo, sem câmera nova; cartão "Clique para jogar" transparente e fala fechada): LP_Predio_Q3_032 e LP_T31_B116 (os
// mesmos das fotos do t07 de 13/11) — (1) na distância em que o jogo já mostra o LOD1 e (2) a 40 m com o LOD1 forçado (ForceLOD só na foto).
// No fim devolve jogador (chão seco), giro, hora, cartão e câmera. Última linha: T07_LP=PASSOU|FALHOU com os números.
using UnityEngine; using System.Collections; using System.Collections.Generic; using System.Reflection; using System.Text; using System.Linq; using System.IO;
public static class Script {
  const string PASTA = "D:/Pipa Verse/Pipa-Verse/tools/agentes_12-11/t07_janelas_predios/rodada_lp/";
  const string LISTA = PASTA + "lp_lista.txt";
  const BindingFlags BF = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
  static readonly string[] FOTOS = { "LP_Predio_Q3_032", "LP_T31_B116" };
  static readonly StringBuilder sb = new StringBuilder();
  static void L(string s) { sb.AppendLine($"{System.DateTime.Now:HH:mm:ss} {s}"); File.WriteAllText(PASTA + "registro.txt", sb.ToString()); }
  class Item { public string nome; public Vector3 p; public float yaw; public Bounds vis; }
  static PipaVerse.Jogo jogo; static PipaVerse.Jogador jog; static MethodInfo olhar, fim;

  static float F(string s) => float.Parse(s, System.Globalization.CultureInfo.InvariantCulture);
  static List<Item> Ler() {
    var l = new List<Item>();
    foreach (var ln in File.ReadAllLines(LISTA)) {
      if (ln.StartsWith("#") || !ln.Contains(";")) continue; var a = ln.Split(';');
      var it = new Item { nome = a[0], p = new Vector3(F(a[1]), F(a[2]), F(a[3])), yaw = F(a[4]) };
      var mn = new Vector3(F(a[5]), F(a[6]), F(a[7])); var mx = new Vector3(F(a[8]), F(a[9]), F(a[10]));
      var q = Quaternion.Euler(0, it.yaw, 0); var b = new Bounds(it.p + q * mn, Vector3.zero);
      for (int i = 0; i < 8; i++) b.Encapsulate(it.p + q * new Vector3((i & 1) == 0 ? mn.x : mx.x, (i & 2) == 0 ? mn.y : mx.y, (i & 4) == 0 ? mn.z : mx.z));
      it.vis = b; l.Add(it);
    }
    return l;
  }

  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    jogo = Object.FindFirstObjectByType<PipaVerse.Jogo>(); if (jogo == null) return "sem Jogo (cidade não carregada)";
    jog = PipaVerse.Jogador.Atual; if (jog == null) return "sem jogador";
    olhar = typeof(PipaVerse.Jogo).GetMethod("ConferirOlhar", BF); fim = typeof(PipaVerse.Jogo).GetMethod("ConferirFim", BF);
    if (olhar == null || fim == null) return "ABORTADO: Jogo.ConferirOlhar/ConferirFim não existem";
    if (!File.Exists(LISTA)) return "ABORTADO: sem " + LISTA;
    Directory.CreateDirectory(PASTA + "fotos"); sb.Clear();
    if (FecharDialogos()) { L("ABORTADO: diálogo continua aberto"); L("FIM"); return "ABORTADO: diálogo aberto"; }
    jogo.StartCoroutine(Prova());
    return "t07 prova LP rodando (~5 min); registro " + PASTA + "registro.txt (linha FIM)";
  }

  // ------------------------------------------------------------ guarda do estado (devolve tudo)
  static bool FecharDialogos() { bool ab = false; foreach (var d in Object.FindObjectsByType<PipaVerse.Demo.Dialogo>(FindObjectsSortMode.None)) { if (d.Ativo) d.Cancelar(); if (d.Ativo) ab = true; } return ab; }
  static CanvasGroup cg; static bool cgNovo; static float cgAlfa;
  static void CartaoFora() {
    var hud = Object.FindFirstObjectByType<PipaVerse.UI.HudUI>(); if (!hud) return;
    var st = typeof(PipaVerse.UI.HudUI).GetField("start", BF)?.GetValue(hud) as Component; if (!st) return;
    cg = st.GetComponent<CanvasGroup>(); cgNovo = !cg; if (cgNovo) cg = st.gameObject.AddComponent<CanvasGroup>(); cgAlfa = cg.alpha; cg.alpha = 0f;
  }
  static void CartaoVolta() { if (!cg) return; if (cgNovo) Object.Destroy(cg); else cg.alpha = cgAlfa; cg = null; }

  static IEnumerator Olhar(Vector3 alvo, float seg) {
    for (float t = 0; t < seg; t += Time.unscaledDeltaTime) { FecharDialogos(); olhar.Invoke(jogo, new object[] { alvo, false, 0f }); yield return null; }
  }
  static IEnumerator Foto(string nome) {
    FecharDialogos(); yield return new WaitForEndOfFrame();
    var tx = ScreenCapture.CaptureScreenshotAsTexture(); File.WriteAllBytes(PASTA + "fotos/" + nome + ".png", tx.EncodeToPNG()); Object.Destroy(tx);
  }
  /// <summary>Lugar no chão, livre, a <paramref name="d"/> m da caixa (8 direções a partir da frente).</summary>
  static bool Lugar(Bounds b, float yaw, float d, Transform raiz, out Vector3 p) {
    var c = b.center; var fr = Quaternion.Euler(0, yaw, 0) * Vector3.forward;
    foreach (var ang in new[] { 0f, 180f, 90f, -90f, 45f, -45f, 135f, -135f }) {
      var dir = Quaternion.Euler(0, ang, 0) * fr; var q = c + dir * (d + Mathf.Abs(Vector3.Dot(b.extents, new Vector3(Mathf.Abs(dir.x), 0, Mathf.Abs(dir.z)))));
      if (!Physics.Raycast(new Vector3(q.x, b.max.y + 60f, q.z), Vector3.down, out var h, b.max.y + 160f, PipaVerse.Tri.MascaraCenario, QueryTriggerInteraction.Ignore)) continue;
      if (h.point.y > b.min.y + 3f) continue;   // telhado de outro prédio
      q = h.point + Vector3.up * 0.05f;
      if (Physics.CheckCapsule(q + Vector3.up * 0.4f, q + Vector3.up * 1.55f, 0.3f, PipaVerse.Tri.MascaraCenario, QueryTriggerInteraction.Ignore)) continue;
      var olho = q + Vector3.up * 1.6f; var alvo = new Vector3(c.x, Mathf.Max(b.min.y + 4f, olho.y), c.z);
      if (raiz != null && Physics.Raycast(olho, (alvo - olho).normalized, out var hv, (alvo - olho).magnitude, PipaVerse.Tri.MascaraCenario, QueryTriggerInteraction.Ignore)
          && !hv.collider.transform.IsChildOf(raiz) && (hv.point - alvo).magnitude > b.extents.magnitude + 2f) continue;
      p = q; return true; }
    p = default; return false;
  }
  static LODGroup Raiz(string nome) {
    foreach (var g in Object.FindObjectsByType<LODGroup>(FindObjectsSortMode.None)) if (g != null && g.name == nome && g.gameObject.activeInHierarchy) return g;
    return null;
  }

  // ------------------------------------------------------------ medidas
  static readonly Dictionary<string, int> ATLAS = new Dictionary<string, int> { { "LP_Fachada_Atlas", 4 }, { "LP_Colonial_Atlas", 2 } };
  static string NomeMat(Material m) => m == null ? "null" : m.name.Replace(" (Instance)", "");
  static int UvFora(Mesh m, int sub, int cel) {
    var uv = m.uv; if (uv == null || uv.Length == 0) return 0; var t = m.GetTriangles(sub); int n = 0;
    for (int i = 0; i + 2 < t.Length; i += 3) {
      Vector2 a = uv[t[i]] * cel, b = uv[t[i + 1]] * cel, c = uv[t[i + 2]] * cel;
      float mnx = Mathf.Min(a.x, Mathf.Min(b.x, c.x)), mxx = Mathf.Max(a.x, Mathf.Max(b.x, c.x)), mny = Mathf.Min(a.y, Mathf.Min(b.y, c.y)), mxy = Mathf.Max(a.y, Mathf.Max(b.y, c.y));
      if (mxx - 0.005f > Mathf.Floor(mnx + 0.005f) + 1f || mxy - 0.005f > Mathf.Floor(mny + 0.005f) + 1f) n++; }
    return n;
  }
  /// <summary>Problemas de material de um renderer (lista vazia = ok); soma os triângulos de atlas com UV fora da célula.</summary>
  static List<string> Materiais(Renderer r, ref int uvFora, ref int uvTot, ref int ilegiveis) {
    var p = new List<string>(); var mf = r.GetComponent<MeshFilter>(); var m = mf != null ? mf.sharedMesh : null;
    if (m == null) { p.Add($"{r.name}: sem malha"); return p; }
    var ms = r.sharedMaterials;
    if (ms.Length < m.subMeshCount) p.Add($"{r.name}: {ms.Length} materiais para {m.subMeshCount} submalhas");
    for (int s = 0; s < ms.Length; s++) {
      var mt = ms[s]; var n = NomeMat(mt);
      if (mt == null) { p.Add($"{r.name}[{s}]: material nulo"); continue; }
      if (mt.shader == null || !mt.shader.isSupported || mt.shader.name.Contains("InternalErrorShader")) { p.Add($"{r.name}[{s}]: shader de erro ({(mt.shader ? mt.shader.name : "null")})"); continue; }
      if (!n.StartsWith("LP_")) p.Add($"{r.name}[{s}]: material {n} (não é LP_*)");
      if (ATLAS.TryGetValue(n, out int cel)) {
        if (!mt.HasProperty("_BaseMap") || mt.GetTexture("_BaseMap") == null) p.Add($"{r.name}[{s}]: atlas {n} sem textura");
        if (s < m.subMeshCount) { if (!m.isReadable) ilegiveis++; else { uvFora += UvFora(m, s, cel); uvTot += (int)(m.GetIndexCount(s) / 3); } }
      }
    }
    return p;
  }
  static bool Caixa(IEnumerable<Renderer> rs, out Bounds b) { b = default; bool tem = false; foreach (var r in rs) { if (r == null) continue; if (tem) b.Encapsulate(r.bounds); else { b = r.bounds; tem = true; } } return tem; }

  static IEnumerator Prova() {
    var itens = Ler();
    var posAntes = jog.Posicao; float yawAntes = jog.transform.eulerAngles.y; float horaAntes = PipaVerse.CicloDiaNoite.Hora;
    var hud = Object.FindFirstObjectByType<PipaVerse.UI.HudUI>(); bool hudAntes = hud && hud.EsconderInicio;
    CartaoFora(); PipaVerse.CicloDiaNoite.DefinirHora(11f);
    L($"t07 prova LP: {itens.Count} prédios na lista; lodBias {QualitySettings.lodBias}; FOV {(Camera.main ? Camera.main.fieldOfView : 0f)}; jogador {posAntes:F1}");
    int medidos = 0, naoCarregou = 0, matRuins = 0, predMat = 0, uvFora = 0, uvTot = 0, ileg = 0, velhos = 0, medioVistos = 0;
    var q20 = new HashSet<string>(); var feitos = new HashSet<string>(); var faltam = new List<string>();
    // ordem: vizinho mais perto (menos viagem)
    var resto = new List<Item>(itens); var aqui = posAntes; var ordem = new List<Item>();
    while (resto.Count > 0) { var n = resto.OrderBy(x => (x.p - aqui).sqrMagnitude).First(); ordem.Add(n); resto.Remove(n); aqui = n.p; }
    foreach (var it in ordem) {
      if (feitos.Contains(it.nome)) continue;
      LODGroup g = Raiz(it.nome);
      if (g == null) {
        if (!Lugar(it.vis, it.yaw, 18f, null, out var lp) && !Lugar(it.vis, it.yaw, 30f, null, out lp)) { L($"{it.nome}: sem lugar livre perto"); faltam.Add(it.nome); naoCarregou++; continue; }
        jog.Teleportar(lp);
        for (float t = 0; t < 10f && g == null; t += 0.25f) { yield return Olhar(it.vis.center, 0.25f); g = Raiz(it.nome); }
        if (g == null) { L($"{it.nome}: NÃO CARREGOU em 10 s (jogador em {lp:F1})"); faltam.Add(it.nome); naoCarregou++; continue; }
        yield return Olhar(it.vis.center, 0.5f);
      }
      // mede todos os LP_* carregados agora (a parada cobre vizinhos)
      var medios = Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None).Where(r => r != null && r.name.StartsWith("LP_") && r.name.EndsWith("_medio")).ToList();
      foreach (var lg in Object.FindObjectsByType<LODGroup>(FindObjectsSortMode.None)) {
        if (lg == null) continue;
        foreach (var lod in lg.GetLODs()) foreach (var r in lod.renderers) if (r != null && r.TryGetComponent<MeshFilter>(out var f0) && f0.sharedMesh != null && f0.sharedMesh.name.EndsWith("__q20")) q20.Add(lg.name);
        if (!lg.name.StartsWith("LP_") || lg.name.Contains("_medio") || feitos.Contains(lg.name) || !itens.Any(x => x.nome == lg.name)) continue;
        try {
          var lods = lg.GetLODs(); var probs = new List<string>(); int uf0 = uvFora;
          if (lods.Length < 2) probs.Add($"LODGroup com {lods.Length} nível(is)");
          var r0 = lods.Length > 0 ? lods[0].renderers.Where(r => r != null).ToList() : new List<Renderer>();
          var r1 = lods.Length > 1 ? lods[lods.Length - 1].renderers.Where(r => r != null).ToList() : new List<Renderer>();
          var med = medios.Where(r => r.name.StartsWith(lg.name + "_LOD1")).Cast<Renderer>().ToList();
          if (med.Count > 0) medioVistos++;
          foreach (var r in r0.Concat(r1).Concat(med)) probs.AddRange(Materiais(r, ref uvFora, ref uvTot, ref ileg));
          if (r0.Count == 0 || r1.Count == 0) probs.Add($"LOD0 {r0.Count} / LOD1 {r1.Count} renderers");
          else if (Caixa(r0, out var b0) && Caixa(r1, out var b1)) {
            var ds = b1.size - b0.size; var dc = b1.center - b0.center;
            if (Mathf.Max(Mathf.Abs(ds.x), Mathf.Abs(ds.y), Mathf.Abs(ds.z)) > 1.5f || dc.magnitude > 1f) { probs.Add($"LOD1 fora do LOD0: tamanho {b1.size:F1} x {b0.size:F1}, centro a {dc.magnitude:F2} m (LOD1 velho?)"); velhos++; }
            if (med.Count > 0 && Caixa(med, out var bm)) { var dm = bm.size - b1.size; if (Mathf.Max(Mathf.Abs(dm.x), Mathf.Abs(dm.y), Mathf.Abs(dm.z)) > 1.5f || (bm.center - b1.center).magnitude > 1f) { probs.Add($"_medio fora do LOD1: {bm.size:F1} x {b1.size:F1}"); velhos++; } }
          }
          int nm = probs.Count(x => x.Contains("material") || x.Contains("shader") || x.Contains("submalhas") || x.Contains("sem textura") || x.Contains("sem malha"));
          matRuins += nm; if (nm > 0) predMat++;
          medidos++; feitos.Add(lg.name);
          var tri0 = r0.Sum(r => r.TryGetComponent<MeshFilter>(out var f) && f.sharedMesh ? (long)f.sharedMesh.triangles.Length / 3 : 0);
          var tri1 = r1.Sum(r => r.TryGetComponent<MeshFilter>(out var f) && f.sharedMesh ? (long)f.sharedMesh.triangles.Length / 3 : 0);
          L($"{lg.name} (cena {lg.gameObject.scene.name}): LOD0 {r0.Count} malhas {tri0} tri, LOD1 {r1.Count} malhas {tri1} tri, _medio {med.Count}; materiais {string.Join(",", r0.Concat(r1).SelectMany(r => r.sharedMaterials).Select(NomeMat).Distinct())}; UV do atlas fora da célula {uvFora - uf0}; {(probs.Count == 0 ? "OK" : "PROBLEMAS: " + string.Join(" | ", probs.Take(6)))}");
        } catch (System.Exception ex) { L($"{lg.name}: ERRO na medida {ex.Message}"); }
      }
      if (!feitos.Contains(it.nome)) { L($"{it.nome}: carregou mas não foi medido"); faltam.Add(it.nome); }
    }
    // ---- fotos
    var cam = Camera.main; float tanM = Mathf.Tan((cam ? cam.fieldOfView : 60f) * 0.5f * Mathf.Deg2Rad);
    foreach (var nome in FOTOS) {
      var it = itens.FirstOrDefault(x => x.nome == nome); if (it == null) continue;
      if (Lugar(it.vis, it.yaw, 25f, null, out var lp0)) { jog.Teleportar(lp0); for (float t = 0; t < 8f && Raiz(nome) == null; t += 0.25f) yield return Olhar(it.vis.center, 0.25f); }
      var g = Raiz(nome); if (g == null) { L($"foto {nome}: não carregou"); continue; }
      var lods = g.GetLODs(); Caixa(lods.SelectMany(l => l.renderers), out var b);
      float tamMundo = g.size * Mathf.Max(g.transform.lossyScale.x, Mathf.Max(g.transform.lossyScale.y, g.transform.lossyScale.z));
      float dLod1 = Mathf.Min(140f, tamMundo * QualitySettings.lodBias / (2f * tanM * lods[0].screenRelativeTransitionHeight) * 1.15f);
      foreach (var (dist, forcar, suf) in new[] { (dLod1, false, "longe_LOD_do_jogo"), (40f, true, "40m_LOD1_forcado") }) {
        if (!Lugar(b, it.yaw, dist, g.transform, out var p)) { L($"foto {nome}: sem lugar a {dist:F0} m"); continue; }
        jog.Teleportar(p); yield return Olhar(b.center, 1.5f);
        if (forcar && g) g.ForceLOD(lods.Length - 1);
        var alvo = new Vector3(b.center.x, Mathf.Lerp(b.min.y, b.max.y, 0.45f), b.center.z);
        yield return Olhar(alvo, 1.2f);
        var foto = $"t07lp_{nome}_{suf}"; yield return Foto(foto);
        var c = Camera.main; float ang = c ? Vector3.Angle(c.transform.forward, alvo - c.transform.position) : 999f;
        L($"foto {PASTA}fotos/{foto}.png (câmera a {(c ? Vector3.Distance(c.transform.position, alvo) : 0f):F0} m, alvo a {ang:F0}° do centro{(ang > 25f ? " — FORA DO QUADRO, não vale" : "")}, LOD {(forcar ? "1 forçado" : "do jogo")})");
        if (forcar && g) g.ForceLOD(-1);
      }
    }
    // ---- devolve tudo
    fim.Invoke(jogo, null);
    var seco = new Vector3(372f, 0.3f, 300f); if (Physics.Raycast(seco + Vector3.up * 3f, Vector3.down, out var hs, 10f, PipaVerse.Tri.MascaraCenario, QueryTriggerInteraction.Ignore)) seco.y = hs.point.y + 0.05f;
    jog.Teleportar(PipaVerse.AguaMundo.Nivel(posAntes) == null ? posAntes : seco); jog.Virar(yawAntes);
    PipaVerse.CicloDiaNoite.DefinirHora(horaAntes); if (hud) hud.EsconderInicio = hudAntes; CartaoVolta();
    bool passou = medidos == itens.Count && matRuins == 0 && uvFora == 0 && velhos == 0 && q20.Count == 0;
    L($"faltaram: {(faltam.Count == 0 ? "nenhum" : string.Join(", ", faltam.Distinct()))}; LODGroups com __q20: {(q20.Count == 0 ? "nenhum" : string.Join(", ", q20))}; malhas não legíveis (UV não conferido) {ileg}");
    L($"T07_LP={(passou ? "PASSOU" : "FALHOU")} (prédios medidos {medidos}/{itens.Count}; não carregaram {naoCarregou}; problemas de material {matRuins} em {predMat} prédios; triângulos do atlas com UV fora da célula {uvFora}/{uvTot}; LOD1/_medio velhos {velhos}; _medio conferidos {medioVistos}; peças __q20 {q20.Count})");
    L($"FIM (jogador devolvido em {jog.Posicao:F1}, hora {horaAntes:F2})");
  }
}
