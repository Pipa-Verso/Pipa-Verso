// t24 PROVA LP2 (rodada LP2, 16/11/2026): igual à t24_prova_lp.cs com o MEDIDOR corrigido (fase P, 16/11 01:43, deu 2 falsos):
//  - "chão invisível 8" (LP_Predio_Q26_083, lado x 493,5): a malha visível Calcada_quadra_26 EXISTE e cobre esses pontos (lida do .asset
//    Recortes/Bairro_Centro_Calcada_quadra_26: 2 triângulos a 0,1505 m em cada ponto); ela fica na cena de setor Perto_10_10 e o colisor no
//    núcleo — a prova olhou 1 s depois de chegar, antes do setor do chão carregar. Agora: amostra sem malha visível é conferida de novo
//    com a câmera apontada para ela por até 4 s (e pelo nome do colisor sem "_colisor"); só conta se continuar sem malha.
//  - "lote velho 5": eram pedaços da MALHA VIÁRIA cortados por célula (Preenchimento_frestas_c_6_5[_medio], Calcadas_c_-5_4) e a regra
//    usava a CAIXA do objeto (50 m da célula). Nos triângulos (MalhasCortadas/*_t18.asset): em volta do T31_B356 e do Q7_025 nenhum
//    triângulo acima da calçada; no beira-mar é a calçada da rua (0,15 m) passando sob o prédio. Agora a regra usa os TRIÂNGULOS
//    horizontais dentro da pegada + 3 m, e a malha viária (Calcadas*, Calcada_*, Preenchimento_frestas*, R1_*, MalhaViaria) vira só informativo.
// t24 PROVA LP (rodada LP, 15/11/2026) — "Esse chão tem que remover do prédio e deixar somente o prédio em cima da calçada" depois da troca
// dos prédios do Centro pelos LOW POLY (LP_*, O12G; os 13 do t24 — 203, 83, 99, 137, 167, 111, 73, 118, B154, B75, 52, 95, 248 — saíram
// INTEIROS e o LP entrou no chão achado por raio). Roda DENTRO de um Play já aberto com a cidade carregada. Não entra/sai do Play, não grava
// cena/.cs, não troca o save. Run() só inicia a corrotina (~4 min); registro tools/agentes_12-11/t24_chao_predio/rodada_lp/registro.txt (FIM).
// Cada LP_* da lista (t07_janelas_predios/rodada_lp/lp_lista.txt): jogador a ~22 m, câmera no prédio, espera carregar e mede, em volta do
// PÉ VISÍVEL do prédio (vértices do LOD0 até 0,5 m acima da base), a 10 cm para fora, a cada 2 m (raio para baixo, sem o próprio prédio):
//   flutua      = o chão ali está > 3 cm ABAIXO da base (fresta visível embaixo da parede) — LEI: nada flutua;
//   enterra     = chão acima da base (pé enterrado); > 30 cm = porta/térreo enterrado;
//   buraco      = nada embaixo até 4 m, ou chão > 50 cm abaixo da base (chão faltando junto da parede);
//   invisível   = o raio bate num colisor que não tem malha visível ali (chão só de colisão: de fora "falta chão");
//   placa       = peça do próprio LP baixa e larga (< 1,3 m de altura, > 30% da pegada) = lote/placa que voltou junto;
//   lote velho  = peça de OUTRO objeto, chata (< 1,2 m), com topo ≥ 12 cm acima da calçada em volta e cobrindo > 30% da pegada (placa do
//                 .glb antigo que sobrou embaixo/em volta — a queixa do t24);
//   sem chão embaixo (informativo) = centro/cantos da pegada sem chão por baixo do prédio.
// Fotos (câmera do jogo; cartão transparente; fala fechada) da BASE de 4 que eram do t24: 203 (o da foto do Eduardo), 95, 248 e 118, do
// lado ABERTO do prédio (14 m livres). Devolve jogador, giro, hora, cartão e câmera. Última linha: T24_LP=PASSOU|FALHOU com os números.
using UnityEngine; using System.Collections; using System.Collections.Generic; using System.Reflection; using System.Text; using System.Linq; using System.IO;
public static class Script {
  const string PASTA = "D:/Pipa Verse/Pipa-Verse/tools/agentes_12-11/t24_chao_predio/rodada_lp2/";
  const string LISTA = "D:/Pipa Verse/Pipa-Verse/tools/agentes_12-11/t07_janelas_predios/rodada_lp/lp_lista.txt";
  const BindingFlags BF = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
  static readonly string[] FOTOS = { "LP_203_genipabu_build", "LP_95_residential_complex_modern_apartment_bui", "LP_248_classic_argentine_corner_building_3d_iso", "LP_118_residential_complex_modern_apartment_bui" };
  const float FLUTUA = 0.03f, ENTERRA_MAX = 0.30f, BURACO = 0.5f;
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
    return "t24 prova LP2 rodando (~4 min); registro " + PASTA + "registro.txt (linha FIM)";
  }

  // ------------------------------------------------------------ guarda do estado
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
  static bool Lugar(Bounds b, float yaw, float d, out Vector3 p) {
    var c = b.center; var fr = Quaternion.Euler(0, yaw, 0) * Vector3.forward;
    foreach (var ang in new[] { 0f, 180f, 90f, -90f, 45f, -45f, 135f, -135f }) {
      var dir = Quaternion.Euler(0, ang, 0) * fr; var q = c + dir * (d + Mathf.Abs(Vector3.Dot(b.extents, new Vector3(Mathf.Abs(dir.x), 0, Mathf.Abs(dir.z)))));
      if (!Physics.Raycast(new Vector3(q.x, b.max.y + 60f, q.z), Vector3.down, out var h, b.max.y + 160f, PipaVerse.Tri.MascaraCenario, QueryTriggerInteraction.Ignore)) continue;
      if (h.point.y > b.min.y + 3f) continue;
      q = h.point + Vector3.up * 0.05f;
      if (Physics.CheckCapsule(q + Vector3.up * 0.4f, q + Vector3.up * 1.55f, 0.3f, PipaVerse.Tri.MascaraCenario, QueryTriggerInteraction.Ignore)) continue;
      p = q; return true; }
    p = default; return false;
  }
  static LODGroup Raiz(string nome) {
    foreach (var g in Object.FindObjectsByType<LODGroup>(FindObjectsSortMode.None)) if (g != null && g.name == nome && g.gameObject.activeInHierarchy) return g;
    return null;
  }
  static bool Ignorar(Collider c, Transform raiz) =>
    c.transform.IsChildOf(raiz) || c.name.StartsWith(raiz.name) || c.GetComponentInParent<PipaVerse.Jogador>() != null
    || c.GetComponentInParent<PipaVerse.AgendaNpc>() != null || c.GetComponentInParent<PipaVerse.NavegacaoNpc>() != null || c.attachedRigidbody != null;
  /// <summary>1º chão para baixo a partir de o (sem o próprio prédio, sem gente, sem carro/objeto solto).</summary>
  static bool Chao(Vector3 o, float dist, Transform raiz, out RaycastHit hit) {
    foreach (var h in Physics.RaycastAll(o, Vector3.down, dist, PipaVerse.Tri.MascaraCenario, QueryTriggerInteraction.Ignore).OrderBy(x => x.distance))
      if (!Ignorar(h.collider, raiz)) { hit = h; return true; }
    hit = default; return false;
  }

  static IEnumerator Prova() {
    var itens = Ler();
    var posAntes = jog.Posicao; float yawAntes = jog.transform.eulerAngles.y; float horaAntes = PipaVerse.CicloDiaNoite.Hora;
    var hud = Object.FindFirstObjectByType<PipaVerse.UI.HudUI>(); bool hudAntes = hud && hud.EsconderInicio;
    CartaoFora(); PipaVerse.CicloDiaNoite.DefinirHora(11f);
    L($"t24 prova LP: {itens.Count} prédios LP; limites: flutua > {FLUTUA * 1000:F0} mm, enterra > {ENTERRA_MAX * 1000:F0} mm, buraco > {BURACO * 1000:F0} mm");
    var pendentes = new List<(string nome, List<(Vector3 p, string col)> l)>(); int viariaInfo = 0, demorou = 0;
    int medidos = 0, amostras = 0, flutua = 0, buraco = 0, invisivel = 0, placas = 0, loteVelho = 0, semChaoEmbaixo = 0, enterraFora = 0;
    float flutuaMax = 0f, enterraMax = 0f; var ruins = new List<string>();
    var feitos = new HashSet<string>(); var faltam = new List<string>();
    var resto = new List<Item>(itens); var aqui = posAntes; var ordem = new List<Item>();
    while (resto.Count > 0) { var n = resto.OrderBy(x => (x.p - aqui).sqrMagnitude).First(); ordem.Add(n); resto.Remove(n); aqui = n.p; }
    foreach (var it in ordem) {
      if (feitos.Contains(it.nome)) continue;
      LODGroup g = Raiz(it.nome);
      if (g == null) {
        if (!Lugar(it.vis, it.yaw, 18f, out var lp) && !Lugar(it.vis, it.yaw, 30f, out lp)) { L($"{it.nome}: sem lugar livre perto"); faltam.Add(it.nome); continue; }
        jog.Teleportar(lp);
        for (float t = 0; t < 10f && g == null; t += 0.25f) { yield return Olhar(it.vis.center, 0.25f); g = Raiz(it.nome); }
        if (g == null) { L($"{it.nome}: NÃO CARREGOU em 10 s (jogador em {lp:F1})"); faltam.Add(it.nome); continue; }
        yield return Olhar(it.vis.center, 1.0f);   // colisores do setor assentarem
      }
      var todos = Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None);
      foreach (var lg in Object.FindObjectsByType<LODGroup>(FindObjectsSortMode.None)) {
        if (lg == null || !lg.name.StartsWith("LP_") || lg.name.Contains("_medio") || feitos.Contains(lg.name) || !itens.Any(x => x.nome == lg.name)) continue;
        try {
          var r = lg.transform; var lods = lg.GetLODs();
          var r0 = lods.Length > 0 ? lods[0].renderers.Where(x => x != null).ToList() : new List<Renderer>();
          if (r0.Count == 0) { L($"{lg.name}: sem LOD0"); continue; }
          Bounds bw = r0[0].bounds; foreach (var x in r0) bw.Encapsulate(x.bounds);
          float baseY = bw.min.y;
          // pé visível (espaço da raiz): vértices do LOD0 até 0,5 m acima da base
          Vector3 pmn = new Vector3(1e9f, 0, 1e9f), pmx = new Vector3(-1e9f, 0, -1e9f); float baseLocal = r.InverseTransformPoint(new Vector3(bw.center.x, baseY, bw.center.z)).y;
          foreach (var x in r0) { if (!x.TryGetComponent<MeshFilter>(out var mf) || mf.sharedMesh == null || !mf.sharedMesh.isReadable) continue;
            var M = r.worldToLocalMatrix * x.transform.localToWorldMatrix;
            foreach (var v in mf.sharedMesh.vertices) { var p = M.MultiplyPoint3x4(v); if (p.y > baseLocal + 0.5f) continue; pmn = Vector3.Min(pmn, p); pmx = Vector3.Max(pmx, p); } }
          if (pmn.x > pmx.x) { var lb = r.InverseTransformPoint(bw.min); var ub = r.InverseTransformPoint(bw.max); pmn = Vector3.Min(lb, ub); pmx = Vector3.Max(lb, ub); }
          float pegada = (pmx.x - pmn.x) * (pmx.z - pmn.z);
          var perto = todos.Where(x => x != null && x.enabled && x.gameObject.activeInHierarchy && !x.transform.IsChildOf(r) && !x.name.StartsWith("LP_")
                                     && x.bounds.Intersects(new Bounds(bw.center, bw.size + new Vector3(8f, 4f, 8f)))).ToList();
          int fl = 0, bu = 0, inv = 0, n = 0, en = 0; var adiar = new List<(Vector3 p, string col)>(); float flM = 0f, enM = 0f; var ys = new List<float>(); var ex = new List<string>();
          foreach (int eixo in new[] { 0, 2 }) foreach (int sn in new[] { -1, 1 }) {
            int outro = 2 - eixo;
            for (float u = pmn[outro] + 0.5f; u <= pmx[outro] - 0.5f + 1e-4f; u += 2f) {
              var lp = Vector3.zero; lp[outro] = u; lp[eixo] = (sn > 0 ? pmx[eixo] : pmn[eixo]) + 0.10f * sn; lp.y = baseLocal;
              var w = r.TransformPoint(lp); n++;
              if (!Chao(new Vector3(w.x, baseY + 2f, w.z), 6f, r, out var h)) { bu++; if (ex.Count < 4) ex.Add($"sem chão em {w:F1}"); continue; }
              float d = baseY - h.point.y; ys.Add(h.point.y);
              if (d > BURACO) { bu++; if (ex.Count < 4) ex.Add($"chão {d * 1000:F0} mm abaixo em {w:F1} ({h.collider.name})"); continue; }
              if (d > FLUTUA) { fl++; if (ex.Count < 4) ex.Add($"fresta {d * 1000:F0} mm em {w:F1} ({h.collider.name})"); }
              flM = Mathf.Max(flM, d); enM = Mathf.Max(enM, -d); if (-d > ENTERRA_MAX) en++;
              bool vis = h.collider.TryGetComponent<MeshRenderer>(out var hr) && hr.enabled;
              if (!vis) foreach (var x in perto) { var bb = x.bounds; bb.Expand(0.3f); if (bb.Contains(h.point)) { vis = true; break; } }
              if (!vis) adiar.Add((h.point, h.collider.name));
            } }
          ys.Sort(); float med = ys.Count > 0 ? ys[ys.Count / 2] : baseY;
          // embaixo (informativo)
          int sem = 0;
          foreach (var lc in new[] { (pmn + pmx) * 0.5f, new Vector3(pmn.x + 0.6f, 0, pmn.z + 0.6f), new Vector3(pmx.x - 0.6f, 0, pmn.z + 0.6f), new Vector3(pmn.x + 0.6f, 0, pmx.z - 0.6f), new Vector3(pmx.x - 0.6f, 0, pmx.z - 0.6f) }) {
            var w = r.TransformPoint(new Vector3(lc.x, baseLocal, lc.z)); if (!Chao(w + Vector3.up * 0.3f, 3f, r, out _)) sem++; }
          // placas: do próprio LP e de outro objeto (lote velho)
          int pl = r0.Count(x => x.bounds.size.y < 1.3f && x.bounds.max.y < baseY + 1.3f && x.bounds.size.x * x.bounds.size.z > 0.3f * pegada);
          var pegW = new Bounds(bw.center, new Vector3(bw.size.x + 6f, 200f, bw.size.z + 6f)); var lv = new List<string>();
          var viaria = new List<string>();
          foreach (var x in perto) { var b = x.bounds; if (b.max.y < med + 0.12f || b.min.y > baseY + 1.3f) continue;
            if (x.name.StartsWith("Trafego_") || x.name.Contains("Carro") || x.GetComponentInParent<PipaVerse.AgendaNpc>() != null) continue;
            if (!x.TryGetComponent<MeshFilter>(out var mfx) || mfx.sharedMesh == null || !mfx.sharedMesh.isReadable) continue;
            var mm = mfx.sharedMesh; var vs = mm.vertices; var tt = mm.triangles; var M = x.transform.localToWorldMatrix; float area = 0f, topo = float.NegativeInfinity;
            for (int i = 0; i + 2 < tt.Length; i += 3) {
              var a = M.MultiplyPoint3x4(vs[tt[i]]); var bq = M.MultiplyPoint3x4(vs[tt[i + 1]]); var cq = M.MultiplyPoint3x4(vs[tt[i + 2]]); var cc = (a + bq + cq) / 3f;
              if (cc.x < pegW.min.x || cc.x > pegW.max.x || cc.z < pegW.min.z || cc.z > pegW.max.z) continue;
              if (cc.y < med + 0.12f || cc.y > baseY + 1.3f) continue;
              var nn = Vector3.Cross(bq - a, cq - a); float ar = nn.magnitude * 0.5f; if (ar < 1e-6f || Mathf.Abs(nn.y) < 0.9f * nn.magnitude) continue;
              area += ar; topo = Mathf.Max(topo, cc.y); }
            if (area <= 0.3f * pegada) continue;
            bool mv = x.name.StartsWith("Calcadas") || x.name.StartsWith("Calcada_") || x.name.StartsWith("Preenchimento_frestas") || x.name.StartsWith("R1_") || x.GetComponentsInParent<Transform>(true).Any(q => q.name == "MalhaViaria");
            var txt = $"{x.name} {area:F0} m² de piso a {(topo - med) * 1000:F0} mm acima da calçada";
            if (mv) viaria.Add(txt); else lv.Add(txt); }
          if (adiar.Count > 0) {   // chão sem malha visível: espera o setor do chão carregar olhando para ele (até 4 s) e confere de novo
            pendentes.Add((lg.name, adiar)); }
          medidos++; feitos.Add(lg.name); amostras += n; flutua += fl; buraco += bu; invisivel += inv; placas += pl; loteVelho += lv.Count; semChaoEmbaixo += sem; enterraFora += en;
          flutuaMax = Mathf.Max(flutuaMax, flM); enterraMax = Mathf.Max(enterraMax, enM);
          bool ok = fl == 0 && bu == 0 && pl == 0 && lv.Count == 0 && en == 0; if (!ok) ruins.Add(lg.name); viariaInfo += viaria.Count;
          L($"{lg.name}: base {baseY:F3} | calçada em volta (mediana) {med:F3} → prédio−calçada {(baseY - med) * 1000:F0} mm | {n} amostras: flutua {fl} (máx {flM * 1000:F0} mm), enterra máx {enM * 1000:F0} mm (> {ENTERRA_MAX * 1000:F0}: {en}), buraco {bu}, sem malha visível na 1ª olhada {adiar.Count} (reconferido depois) | malha viária sob o prédio (info) {viaria.Count} {string.Join("; ", viaria.Take(2))} | sem chão embaixo {sem}/5 (info) | placas do LP {pl} | lote velho {lv.Count} {string.Join("; ", lv.Take(3))} | {(ok ? "OK" : "PROBLEMA: " + string.Join("; ", ex))}");
        } catch (System.Exception e) { L($"{lg.name}: ERRO na medida {e.Message}"); }
      }
      if (!feitos.Contains(it.nome)) { L($"{it.nome}: carregou mas não foi medido"); faltam.Add(it.nome); }
      yield return null;
    }
    // ---- reconferência do "chão sem malha visível": jogador perto, câmera no ponto, até 4 s para o setor do chão carregar
    foreach (var (nome, l) in pendentes) {
      foreach (var (p, col) in l) {
        bool vis = false; var baseNome = col.EndsWith("_colisor") ? col.Substring(0, col.Length - 8) : col;
        jog.Teleportar(p + Vector3.up * 0.1f);
        for (float t = 0; t < 4f && !vis; t += 0.5f) {
          yield return Olhar(p + Vector3.up * 0.2f, 0.5f);
          foreach (var x in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None)) { if (x == null || !x.enabled || !x.gameObject.activeInHierarchy || x.name.StartsWith("LP_")) continue;
            var bb = x.bounds; bb.Expand(0.3f); if (bb.Contains(p) && (x.name == baseNome || x.name.StartsWith(baseNome) || bb.size.y < 3f)) { vis = true; break; } } }
        if (vis) demorou++; else { invisivel++; L($"{nome}: chão SEM malha visível em {p:F2} ({col}) mesmo depois de 4 s olhando"); if (!ruins.Contains(nome)) ruins.Add(nome); } } }
    L($"reconferência do chão visível: {pendentes.Sum(x => x.l.Count)} amostras; {demorou} tinham malha (setor do chão chegou depois); {invisivel} continuam sem malha");
    // ---- fotos da base (lado aberto)
    foreach (var nome in FOTOS) {
      var it = itens.FirstOrDefault(x => x.nome == nome); if (it == null) continue;
      if (Lugar(it.vis, it.yaw, 20f, out var l0)) { jog.Teleportar(l0); for (float t = 0; t < 8f && Raiz(nome) == null; t += 0.25f) yield return Olhar(it.vis.center, 0.25f); }
      var g = Raiz(nome); if (g == null) { L($"foto {nome}: não carregou"); continue; }
      var r0 = g.GetLODs()[0].renderers.Where(x => x != null).ToList(); Bounds b = r0[0].bounds; foreach (var x in r0) b.Encapsulate(x.bounds);
      var dir = g.transform.forward; dir.y = 0; dir.Normalize(); float meio = 0f; bool achou = false;
      for (int a = 0; a < 16; a++) {
        var d2 = Quaternion.Euler(0, 35 + a * 22.5f, 0) * g.transform.forward; d2.y = 0; d2.Normalize();
        float m2 = Mathf.Abs(Vector3.Dot(b.extents, new Vector3(Mathf.Abs(d2.x), 0, Mathf.Abs(d2.z))));
        var o2 = b.center + d2 * (m2 + 1f); o2.y = b.min.y + 1.6f;
        if (!Physics.Raycast(o2, d2, 14f, PipaVerse.Tri.MascaraCenario, QueryTriggerInteraction.Ignore)) { dir = d2; meio = m2; achou = true; break; } }
      if (!achou) meio = Mathf.Abs(Vector3.Dot(b.extents, new Vector3(Mathf.Abs(dir.x), 0, Mathf.Abs(dir.z))));
      var p = b.center + dir * (meio + 12f); p.y = b.min.y + 20f;
      if (Physics.Raycast(p, Vector3.down, out var hh, 60f, PipaVerse.Tri.MascaraCenario, QueryTriggerInteraction.Ignore)) p.y = hh.point.y + 0.05f; else p.y = b.min.y;
      jog.Teleportar(p);
      var olha = new Vector3(b.center.x, b.min.y + 1.2f, b.center.z); yield return Olhar(olha, 2.5f);
      FecharDialogos(); yield return new WaitForEndOfFrame();
      var tx = ScreenCapture.CaptureScreenshotAsTexture(); var arq = PASTA + "fotos/t24lp2_" + nome + ".png"; File.WriteAllBytes(arq, tx.EncodeToPNG()); Object.Destroy(tx);
      var c = Camera.main; float ang = c ? Vector3.Angle(c.transform.forward, olha - c.transform.position) : 999f;
      L($"foto {arq} (jogador {p:F1}, lado aberto {(achou ? "sim" : "não")}, alvo a {ang:F0}° do centro{(ang > 25f ? " — FORA DO QUADRO, não vale" : "")})");
    }
    // ---- devolve tudo
    fim.Invoke(jogo, null);
    var seco = new Vector3(372f, 0.3f, 300f); if (Physics.Raycast(seco + Vector3.up * 3f, Vector3.down, out var hs, 10f, PipaVerse.Tri.MascaraCenario, QueryTriggerInteraction.Ignore)) seco.y = hs.point.y + 0.05f;
    jog.Teleportar(PipaVerse.AguaMundo.Nivel(posAntes) == null ? posAntes : seco); jog.Virar(yawAntes);
    PipaVerse.CicloDiaNoite.DefinirHora(horaAntes); if (hud) hud.EsconderInicio = hudAntes; CartaoVolta();
    bool passou = medidos == itens.Count && flutua == 0 && buraco == 0 && invisivel == 0 && placas == 0 && loteVelho == 0 && enterraFora == 0;
    L($"faltaram: {(faltam.Count == 0 ? "nenhum" : string.Join(", ", faltam.Distinct()))}; prédios com problema: {(ruins.Count == 0 ? "nenhum" : string.Join(", ", ruins))}");
    L($"T24_LP={(passou ? "PASSOU" : "FALHOU")} (LP medidos {medidos}/{itens.Count}; {amostras} amostras no pé: flutua {flutua} (máx {flutuaMax * 1000:F0} mm), enterra > {ENTERRA_MAX * 1000:F0} mm {enterraFora} (máx {enterraMax * 1000:F0} mm), buraco {buraco}, chão invisível {invisivel}; placas do LP {placas}; lote velho {loteVelho}; malha viária sob prédio (info) {viariaInfo}; chão que só apareceu depois de olhar (streaming, info) {demorou}; sem chão embaixo (info) {semChaoEmbaixo})");
    L($"FIM (jogador devolvido em {jog.Posicao:F1}, hora {horaAntes:F2})");
  }
}
