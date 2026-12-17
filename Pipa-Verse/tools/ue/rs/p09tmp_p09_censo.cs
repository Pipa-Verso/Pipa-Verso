// 23/11/2026 (P09 animais flutuando): CENSO DE APOIO NO CHÃO no Play (só leitura; não grava nada em Assets). tp -8 6.5 -20 =
//   "medir <tag> <seg> [raio]"  a cada 0,25 s mede até 40 seres (pessoa e bicho) a até <raio> m da câmera, cada um no máx. 1x/s:
//        FOLGA = ponto mais baixo da MALHA (BakeMesh) − chão real embaixo dele (raio no cenário sem corpo físico, sem gatilho,
//        sem o próprio corpo). >0 flutuando, <0 enterrado. Grava também a raiz − NavMesh e a raiz − chão (quem manda na altura).
//   "ler" | "fim" | "foto <nome>" | "tp x y z" | "hora h" | "olhar <tipo> <i> <dist> [seg]" (câmera do jogo no ser parado) | "lista <tipo>"
// Log em tools/pedidos_2026-11-23/p09_animais_flutuando/medidas/<tag>.txt; fotos em production/qa/evidence/pedidos_2026-11-23/p09_animais_flutuando/.
using UnityEngine; using UnityEditor; using UnityEngine.AI; using System.Linq; using System.Collections.Generic;
public static class Script {
  const string ARG = "tp -8 6.5 -20";
  static string pasta = "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-23/p09_animais_flutuando/medidas/";
  static string fotos = "D:/Pipa Verse/Pipa-Verse/production/qa/evidence/pedidos_2026-11-23/p09_animais_flutuando/";
  static string tag, meuId; static float dur = 30f, raio = 90f; static double t0, tAnt;
  static readonly int MASC = PipaVerse.Tri.MascaraCenario & ~(1 << 13);
  static System.Globalization.CultureInfo CI = System.Globalization.CultureInfo.InvariantCulture;
  static float F(string s) => float.Parse(s, CI);

  class Ser {
    public string nome, tipo; public Transform raiz; public double ultima = -9;
    public int amostras, acima2cm, acima8mm, enterrado, semChao; public float folgaMax = float.NegativeInfinity, folgaMin = float.PositiveInfinity, folgaUlt = float.NaN;
    public float raizNav = float.NaN, raizChao = float.NaN, dist; public string chaoNome = "", fase = "", noMax = "", noMin = "", dentroDe = ""; public int dentro, pedra, juntasFora, juntasConf, juntasQuadrosFora; public Vector3 pos;
  }
  static Dictionary<int, float[]> visMax = new Dictionary<int, float[]>();   // 26/11: [máx, mín, amostras] da folga contra a MALHA DESENHADA do chão
  static Dictionary<int, Ser> seres = new Dictionary<int, Ser>();
  static readonly RaycastHit[] hits = new RaycastHit[16];
  static Mesh bake;
  static readonly Collider[] dentroCols = new Collider[8];

  public static string Run() {
    var a = ARG.Split(' ');
    if (a[0] == "ler") return System.IO.File.Exists(pasta + "ultimo.txt") ? System.IO.File.ReadAllText(pasta + "ultimo.txt") : "nada";
    if (!EditorApplication.isPlaying) return "ERRO: fora do Play";
    if (a[0] == "fim") { SessionState.SetString("p09_vivo", ""); return "fim"; }
    if (a[0] == "foto") {
      // sem os avisos de teste por cima ("Clique para jogar", escolha de diálogo): as telas somem só no quadro da foto e voltam em 1,5 s
      System.IO.Directory.CreateDirectory(fotos); var f = fotos + a[1] + ".png";
      string fr = "";
      if (a.Length > 3 && a[2] != "hud") {   // fração do quadro ocupada pela caixa do bicho na tela (regra: ≥ 15%)
        var alvo = Todos().Where(x => x.tipo.StartsWith(a[2])).Select(x => x.c).ElementAtOrDefault(int.Parse(a[3])); var cm = Camera.main;
        if (alvo != null && cm != null) {
          var rs = alvo.GetComponentsInChildren<Renderer>().Where(r => r.enabled && (r is SkinnedMeshRenderer || r is MeshRenderer)).ToList();
          if (rs.Count > 0) { var bbx = rs[0].bounds; foreach (var r in rs) bbx.Encapsulate(r.bounds);
            float x0 = 1, y0 = 1, x1 = 0, y1 = 0; float dmin = float.MaxValue;
            for (int k = 0; k < 8; k++) { var c3 = new Vector3((k & 1) == 0 ? bbx.min.x : bbx.max.x, (k & 2) == 0 ? bbx.min.y : bbx.max.y, (k & 4) == 0 ? bbx.min.z : bbx.max.z);
              var v = cm.WorldToViewportPoint(c3); if (v.z <= 0) continue; x0 = Mathf.Min(x0, v.x); x1 = Mathf.Max(x1, v.x); y0 = Mathf.Min(y0, v.y); y1 = Mathf.Max(y1, v.y); dmin = Mathf.Min(dmin, v.z); }
            // 25/11 (V4): fração = o MAIOR lado do bicho no quadro (altura ou largura da caixa na tela), não a área: um cão de 30 cm
            // nunca enche 15 % da ÁREA da tela; "≥ 15 % do quadro" é ele ocupar ao menos 15 % da altura/largura da foto
            float lado = Mathf.Max(Mathf.Clamp01(x1) - Mathf.Clamp01(x0), Mathf.Clamp01(y1) - Mathf.Clamp01(y0));
            fr = $" bicho={alvo.name} fracao={lado * 100f:F0}% dist={Vector3.Distance(cm.transform.position, bbx.center):F1}m"; } } }
      var telas = Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None).Where(c => c.enabled && c.gameObject.activeInHierarchy && c.isRootCanvas && (a.Length < 3 || a[2] != "hud")).Select(c => c.gameObject).ToList();
      var nomesT = string.Join(",", telas.Select(g => g.name)); foreach (var g in telas) g.SetActive(false);
      // UI Toolkit (o aviso "Clique para jogar" e a escolha do diálogo são UIDocument): root.visible = false só no quadro da foto
      var docs = new List<object>();
      foreach (var mb in Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None)) {
        if (mb == null || mb.GetType().Name != "UIDocument" || !mb.isActiveAndEnabled) continue;
        var root = mb.GetType().GetProperty("rootVisualElement")?.GetValue(mb); if (root == null) continue;
        var pv = root.GetType().GetProperty("visible"); if (pv == null || !(bool)pv.GetValue(root)) continue;
        pv.SetValue(root, false); docs.Add(root); }
      var j = Object.FindFirstObjectByType<PipaVerse.Jogo>();
      System.Collections.IEnumerator R() { yield return null; ScreenCapture.CaptureScreenshot(f); yield return new WaitForSecondsRealtime(1.5f); foreach (var g in telas) if (g != null) g.SetActive(true); foreach (var r in docs) r.GetType().GetProperty("visible").SetValue(r, true); }
      j.StartCoroutine(R()); return "foto " + f + fr + " (" + telas.Count + " telas [" + nomesT + "] e " + docs.Count + " UIDocument escondidos)"; }
    if (a[0] == "tp") { var j = Object.FindFirstObjectByType<PipaVerse.Jogador>(); j.Teleportar(new Vector3(F(a[1]), F(a[2]), F(a[3]))); return "tp " + j.transform.position; }
    if (a[0] == "hora") { PipaVerse.CicloDiaNoite.DefinirHora(F(a[1])); return "hora " + PipaVerse.CicloDiaNoite.Hora; }
    if (a[0] == "lista") return Lista(a.Length > 1 ? a[1] : "");
    if (a[0] == "teste_gato") {
      // 25/11: o gato da diária (GatoMissao) sem esperar a terça: mesmo prefab e mesmo componente que o JogoDiarias.MontarGato põe,
      // 3 m à frente do jogador → ele foge (Fugindo) e, com "teste_gato pegar", passa a seguir. Só no Play; nada vai para o save.
      var jg = PipaVerse.Jogador.Atual; var gm = Object.FindFirstObjectByType<PipaVerse.Diarias.GatoMissao>();
      if (a.Length > 1 && a[1] == "pegar") { if (gm == null) return "sem gato"; gm.Pegar(jg.transform); return "gato seguindo"; }
      if (gm != null) return "já existe " + gm.name + " " + gm.modo;
      var pf = Resources.Load<GameObject>("Animais/Gatos/Gato_Laranjado"); if (pf == null) return "sem prefab";
      var pos = jg.transform.position + jg.transform.forward * 3f; if (a.Length > 3) pos = new Vector3(F(a[1]), F(a[2]), F(a[3]));   // 25/11 20:05: no ponto da missão (casa da Dona Cida + (14, 0, −9))
      if (Chao(pos + Vector3.up, null, out var yg, out _, 1f)) pos.y = yg;
      var go = Object.Instantiate(pf, pos, Quaternion.identity); go.name = "Gato_DonaCida_teste_P09";
      var gmn = go.AddComponent<PipaVerse.Diarias.GatoMissao>(); gmn.jogador = jg.transform;
      return "gato da missão posto em " + pos.ToString("F2");
    }
    if (a[0] == "pedra") {
      // 25/11 (V4): capivara NA pedra de verdade — a i-ésima capivara vai para o NavMesh mais perto do ponto <x y z> (junto das Pedras_lago)
      // e anda até o outro lado (<x2 z2>), passando rente às pedras. "pedra <i> x y z x2 z2"
      var cap = Todos().Where(x => x.tipo == "mata_Capivara").Select(x => x.c).ElementAtOrDefault(int.Parse(a[1]));
      if (cap == null) return "sem capivara " + a[1];
      var ag = cap.GetComponent<NavMeshAgent>(); if (ag == null) return "capivara sem agente";
      var de = new Vector3(F(a[2]), F(a[3]), F(a[4])); var ate = new Vector3(F(a[5]), F(a[3]), F(a[6]));
      if (!NavMesh.SamplePosition(de, out var h0, 6f, NavMesh.AllAreas)) return "sem NavMesh perto de " + de;
      if (!NavMesh.SamplePosition(ate, out var h1, 6f, NavMesh.AllAreas)) return "sem NavMesh perto de " + ate;
      var ia = cap as MonoBehaviour; if (ia != null) ia.enabled = false;
      ag.Warp(h0.position); ag.isStopped = false; ag.speed = 0.5f; ag.SetDestination(h1.position);
      var an = cap.GetComponentInChildren<Animator>(); if (an != null) an.CrossFadeInFixedTime("Andar", 0.2f, 0);
      return $"capivara {cap.name} de {h0.position:F2} até {h1.position:F2}";
    }
    if (a[0] == "mandado") {
      // 25/11 (V4): o cachorro da missão do Cap. 1 na Escada_1461 — IrPara (o mesmo do jogo) até <x y z> a <vel> m/s; chegando, ele para
      // ali (parado na escada). Sem o Cachorro_Mandado na cena: diz e não mede.
      var go = GameObject.Find("Cachorro_Mandado"); var dc = go != null ? go.GetComponent<PipaVerse.Demo.Cachorro>() : null;
      if (dc == null) dc = Object.FindFirstObjectByType<PipaVerse.Demo.Cachorro>();
      if (dc == null) return "sem Cachorro_Mandado (Demo.Cachorro) na cena";
      var alvoM = new Vector3(F(a[1]), F(a[2]), F(a[3]));
      if (a.Length > 5 && a[5] == "levar" && NavMesh.SamplePosition(alvoM + new Vector3(0, 0, 3f), out var hl, 4f, NavMesh.AllAreas) && dc.Agente != null) dc.Agente.Warp(hl.position);
      dc.IrPara(alvoM, F(a[4]));
      return $"{dc.name} indo para {alvoM:F2} a {a[4]} m/s (de {dc.transform.position:F2})";
    }
    if (a[0] == "teste_cao") {
      // 25/11: o cão que persegue (CaoAtras) — o cão de rua mais perto que pode corre atrás do jogador (PerseguirJogador), como na perseguição
      var jg = PipaVerse.Jogador.Atual; var pj = jg.transform.position;
      var c = Object.FindObjectsByType<PipaVerse.CaoDeRua>(FindObjectsSortMode.None).Where(x => PipaVerse.CaoAtras.Pode(x)).OrderBy(x => (x.transform.position - pj).sqrMagnitude).FirstOrDefault();
      if (c == null) return "nenhum cão de rua pode perseguir aqui";
      var ca = PipaVerse.CaoAtras.De(c); ca.PerseguirJogador(() => jg.transform.position, () => 4f);
      return $"{c.name} perseguindo o jogador (a {Vector3.Distance(c.transform.position, pj):F1} m)";
    }
    // 25/11 (V5): "rastro <tipo> <i> <seg>" quadro a quadro (sem mexer na IA): folga, clipe, raiz × NavMesh, o que o ApoioNoChao leu
    // no centro, osso do ponto de contato — causa do Cachorro_Mandado a +437 mm. "pedra_seca <i>": capivara EM CIMA de uma Pedras_lago
    // seca, conferida por raio sob cada pata. "foto2 <nome> <tipo> <i> <dist>": câmera ao lado do bicho (não em 1ª pessoa), sem o
    // corpo/mochila do jogador, sem nada tapando (raio), fração medida pelos VÉRTICES da malha (não pela caixa).
    if (a[0] == "rastro") return Rastro(a[1], int.Parse(a[2]), F(a[3]));
    // 26/11 (Play 12): chaves estáticas ligada × desligada no mesmo Play — "chave <Classe.CAMPO> <0|1>" (só PipaVerse.ApoioNoChao.PLANO_PATAS_LIGADO e PipaVerse.Demo.Cachorro.NAO_PARA_EM_DEGRAU)
    if (a[0] == "chave") { var tipoC = a[1].StartsWith("ApoioNoChao") ? typeof(PipaVerse.ApoioNoChao) : typeof(PipaVerse.Demo.Cachorro); var nomeC = a[1].Substring(a[1].LastIndexOf('.') + 1);
      var fc = tipoC.GetField(nomeC, System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public); if (fc == null) return "sem a chave " + a[1]; fc.SetValue(null, a[2] == "1"); return a[1] + " = " + (a[2] == "1"); }
    // 26/11 (Play 12, margem do lago): "mover_y <caminho na cena> <dy>" — só no Play, para medir o colisor da margem mais baixo antes de gravar na cena
    if (a[0] == "mover_y") { var go = GameObject.Find(a[1]); if (go == null) return "sem " + a[1]; go.transform.position += Vector3.up * F(a[2]); return a[1] + " y = " + go.transform.position.y.ToString("F3"); }
    if (a[0] == "teto_cao_dono") { var fld = typeof(PipaVerse.CaoDoDono).GetField("TETO_PASSO", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public); if (fld == null) return "CaoDoDono sem TETO_PASSO"; fld.SetValue(null, F(a[1])); return "CaoDoDono.TETO_PASSO = " + a[1]; }
    if (a[0] == "pedra_seca") return PedraSeca(int.Parse(a[1]));
    if (a[0] == "foto2") return Foto2(a[1], a[2], int.Parse(a[3]), F(a[4]), a.Length > 5 && a[5] == "pes");
    if (a[0] == "pronto") {
      // 25/11 (regras da vaga): o setor está pronto para medir? chão sob o jogador por raio; tela "Carregando Reelo City"
      // (TelaCarregando) fora; diálogo fechado; cartão "Clique para jogar" fora (HudUI.EsconderInicio); conta os bichos a até 90 m.
      var jg = PipaVerse.Jogador.Atual; if (jg == null) return "pronto=0 motivo=sem jogador";
      bool chao = Chao(jg.transform.position + Vector3.up * 0.5f, jg.transform, out var yj, out var nj, 1f) && Mathf.Abs(yj - jg.transform.position.y) < 0.6f;
      bool tela = Object.FindObjectsByType<PipaVerse.Demo.TelaCarregando>(FindObjectsSortMode.None).Any(t => t.isActiveAndEnabled && t.Aberta);   // a tela "Carregando Reelo City" ABERTA (o componente fica no menu mesmo fechada)
      var dl = Object.FindFirstObjectByType<PipaVerse.Demo.Dialogo>(); bool dialogo = dl != null && dl.Ativo;
      var hud = Object.FindFirstObjectByType<PipaVerse.UI.HudUI>(); if (hud != null) hud.EsconderInicio = true;
      var pj = jg.transform.position; int nb = Todos().Count(x => x.tipo != "morador" && x.tipo != "empinador" && x.tipo != "pessoa" && (x.c.transform.position - pj).sqrMagnitude < 90f * 90f);
      bool ok = chao && !tela && !dialogo;
      return $"pronto={(ok ? 1 : 0)} chao={(chao ? 1 : 0)}({nj}) tela={(tela ? 1 : 0)} dialogo={(dialogo ? 1 : 0)} cartao=0 bichos90m={nb} jogador={pj:F1}";
    }
    if (a[0] == "jogadorobj") {
      // "jogadorobj <tag> <nome do objeto> <modo> <seg> [recuo]": põe o jogador <recuo> m antes da caixa do colisor do objeto (lado −x, no
      // chão) e o faz atravessar a caixa no +x (escada, rampa/funbox, meio-fio). Nada é gravado no jogo.
      var col = Object.FindObjectsByType<Collider>(FindObjectsSortMode.None).FirstOrDefault(c => c.name == a[2] && !c.isTrigger);
      if (col == null) return "objeto não achado: " + a[2];
      var bb = col.bounds; float rec = a.Length > 5 ? F(a[5]) : 2f;
      var ini = new Vector3(bb.min.x - rec, bb.max.y + 1f, bb.center.z);
      if (Chao(ini, null, out var yI, out _, 0f)) ini.y = yI + 0.05f;
      PipaVerse.Jogador.Atual.Teleportar(ini);
      return Jogador(a[1], 1f, 0f, a[3], F(a[4])) + $" | {a[2]} caixa {bb.min:F2}..{bb.max:F2}";
    }
    if (a[0] == "jogador") return Jogador(a[1], F(a[2]), F(a[3]), a.Length > 4 ? a[4] : "andar", a.Length > 5 ? F(a[5]) : 8f);
    if (a[0] == "seguir") return Seguir(a[1], int.Parse(a[2]), F(a[3]), a.Length > 6 ? new Vector3(F(a[4]), F(a[5]), F(a[6])) : (Vector3?)null, a.Length > 7 ? a[7] : "", a.Length > 8 ? F(a[8]) : 0f);
    if (a[0] == "olhar") return Olhar(a[1], int.Parse(a[2]), F(a[3]), a.Length > 4 ? F(a[4]) : 25f, a.Length > 5 ? F(a[5]) : 0f);
    if (a[0] != "medir") return "arg?";
    tag = a.Length > 1 ? a[1] : "censo"; if (a.Length > 2) dur = F(a[2]); if (a.Length > 3) raio = F(a[3]);
    System.IO.Directory.CreateDirectory(pasta);
    meuId = System.Guid.NewGuid().ToString(); SessionState.SetString("p09_vivo", meuId);
    seres.Clear(); visMax.Clear(); t0 = tAnt = EditorApplication.timeSinceStartup; Application.runInBackground = true;
    EditorApplication.update -= Tick; EditorApplication.update += Tick;
    return "p09 censo " + tag + " " + dur + " s raio " + raio;
  }

  static IEnumerable<(Component c, string tipo)> Todos() {
    foreach (var c in Object.FindObjectsByType<PipaVerse.CaoDeRua>(FindObjectsSortMode.None)) yield return (c, "cao_rua");
    foreach (var c in Object.FindObjectsByType<PipaVerse.Demo.Cachorro>(FindObjectsSortMode.None)) yield return (c, "cachorro_missao");
    foreach (var c in Object.FindObjectsByType<PipaVerse.CaoDoDono>(FindObjectsSortMode.None)) yield return (c, "cao_do_dono");
    foreach (var c in Object.FindObjectsByType<PipaVerse.Gato>(FindObjectsSortMode.None)) yield return (c, "gato");
    foreach (var c in Object.FindObjectsByType<PipaVerse.Galinha>(FindObjectsSortMode.None)) yield return (c, "galinha");
    foreach (var c in Object.FindObjectsByType<PipaVerse.BichoMata>(FindObjectsSortMode.None)) yield return (c, "mata_" + c.name.Split('_')[0]);
    foreach (var c in Object.FindObjectsByType<PipaVerse.Diarias.GatoMissao>(FindObjectsSortMode.None)) yield return (c, "gato_missao");
    foreach (var c in Object.FindObjectsByType<PipaVerse.CaoAtras>(FindObjectsSortMode.None)) if (c.enabled) yield return (c, "cao_atras");
    // 26/11: pessoas por ÚLTIMO (o censo mede até 40 seres por quadro; na Vila as pessoas tiravam os bichos do censo)
    foreach (var p in Object.FindObjectsByType<PipaVerse.Personagem>(FindObjectsSortMode.None)) {
      if (p == null || !p.gameObject.activeInHierarchy) continue;
      if (p.GetComponentInParent<PipaVerse.Jogador>() != null || p.transform.root.name == "Jogador") continue;
      if (p.GetComponent<PipaVerse.Demo.Cachorro>() != null) continue;
      string t = p.name.StartsWith("Empinador_") ? "empinador" : p.GetComponent<PipaVerse.Morador>() != null ? "morador" : "pessoa";
      yield return (p, t);
    }
  }

  // chão real embaixo de p (o mais alto entre p+1 m e p−40 m), sem o próprio corpo
  // 24/11 (2ª volta): o raio parte 0,30 m acima do ponto (pega quem está até 30 cm DENTRO de algo — pedra, degrau) e não pega o assento
  // ou a mesa que estão por CIMA do pé (antes partia de 1 m: o assento acima do pé de quem senta contava como "chão" e dava −0,4..−0,9 m)
  static bool Chao(Vector3 p, Transform dono, out float y, out string nome) => Chao(p, dono, out y, out nome, 1f);
  static bool Chao(Vector3 p, Transform dono, out float y, out string nome, float acima) {
    int n = Physics.RaycastNonAlloc(p + Vector3.up * acima, Vector3.down, hits, acima + 40f, MASC, QueryTriggerInteraction.Ignore);
    y = float.NegativeInfinity; nome = "";
    for (int i = 0; i < n; i++) { if (dono != null && hits[i].collider.transform.IsChildOf(dono)) continue; if (hits[i].point.y > y) { y = hits[i].point.y; nome = hits[i].collider.name; } }
    return nome != "";
  }

  // ponto mais baixo da malha visível (todas as SkinnedMeshRenderer/MeshRenderer ativas do ser)
  static readonly List<Vector3> verts = new List<Vector3>();
  static bool MaisBaixo(Transform raiz, out Vector3 baixo) {
    baixo = new Vector3(0, float.PositiveInfinity, 0); if (bake == null) bake = new Mesh(); verts.Clear();
    foreach (var smr in raiz.GetComponentsInChildren<SkinnedMeshRenderer>()) {
      if (!smr.enabled || smr.forceRenderingOff || smr.shadowCastingMode == UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly || !smr.gameObject.activeInHierarchy || smr.sharedMesh == null) continue;
      // 26/11: BakeMesh(…, true) dá o vértice no espaço do renderer → localToWorldMatrix aplica a escala UMA vez (P04 a518aadfb, medido;
      // CaudaFisica.cs:154 é o par equivalente BakeMesh(false) + TRS sem escala). O TRS sem escala de 25/11 23:55 tirava a escala de vez.
      smr.BakeMesh(bake, true); var v = bake.vertices; var M = smr.transform.localToWorldMatrix;
      for (int i = 0; i < v.Length; i++) { var w = M.MultiplyPoint3x4(v[i]); verts.Add(w); if (w.y < baixo.y) baixo = w; }
    }
    if (float.IsInfinity(baixo.y))
      foreach (var mr in raiz.GetComponentsInChildren<MeshRenderer>()) {
        if (!mr.enabled) continue; var mf = mr.GetComponent<MeshFilter>(); if (mf == null || mf.sharedMesh == null || !mf.sharedMesh.isReadable) continue;
        var v = mf.sharedMesh.vertices; var M = mr.transform.localToWorldMatrix;
        for (int i = 0; i < v.Length; i++) { var w = M.MultiplyPoint3x4(v[i]); if (w.y < baixo.y) baixo = w; }
      }
    return !float.IsInfinity(baixo.y);
  }

  static string Fase(Component c) {
    // pessoas: clipe, agenda, sentado/suspenso/banco do PesNoChaoNpc e se o Animator visível está ligado (LOD)
    var per = c as PipaVerse.Personagem;
    if (per != null) {
      var pes = c.GetComponent<PipaVerse.Avatares.PesNoChaoNpc>(); var ag = c.GetComponent<PipaVerse.AgendaNpc>();
      var av = c.GetComponent<PipaVerse.Avatares.AvatarJogador>(); var an = av != null && av.AnimatorVisivel != null ? av.AnimatorVisivel : per.Animator;
      return $"[{per.Animacao}{(ag != null ? " ag:" + ag.Descricao : "")}{(pes == null ? " SEM_PES" : (pes.suspenso ? " suspenso" : "") + $" res:{pes.Residuo:F3}")}{(an != null && !an.enabled ? " ANIM_OFF" : "")}]";
    }
    var f = c.GetType().GetField("fase", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
    return f != null ? f.GetValue(c)?.ToString() ?? "" : "";
  }

  static void Tick() {
    if (SessionState.GetString("p09_vivo", "") != meuId) { EditorApplication.update -= Tick; return; }
    if (!EditorApplication.isPlaying) { Fim(); return; }
    double agora = EditorApplication.timeSinceStartup; if (agora - tAnt < 0.25) return; tAnt = agora;
    if (agora - t0 > dur) { Fim(); return; }
    var cam = Camera.main; if (cam == null) return; var olho = PipaVerse.Jogador.Atual != null ? PipaVerse.Jogador.Atual.transform.position : cam.transform.position;   // centro = jogador
    int feitos = 0;
    foreach (var (c, tipo) in Todos()) {
      if (feitos >= 40) break;
      if (c == null || !c.gameObject.activeInHierarchy) continue;
      var pos = c.transform.position; float d = Vector3.Distance(pos, olho); if (d > raio) continue;
      int id = c.GetInstanceID();
      if (!seres.TryGetValue(id, out var s)) seres[id] = s = new Ser { nome = c.name, tipo = tipo, raiz = c.transform };
      if (agora - s.ultima < 1.0) continue; s.ultima = agora; feitos++;
      s.dist = d; s.pos = pos; s.fase = Fase(c);
      // pessoa: o corpo visível pode ser outro objeto (avatar Genies) — usa a raiz do personagem, que contém os dois
      if (!MaisBaixo(c.transform, out var baixo)) continue;
      s.amostras++;
      // 24/11: CONTATO = o ponto da malha mais perto do chão embaixo DELE (não o vértice mais baixo do mundo: no morro a pata de
      // baixo no ar ficava mais baixa que a pata apoiada de cima).
      float folga = float.MaxValue, yC = 0f; string nomeC = ""; Vector3 ponto = baixo; int cand = 0; string dentroAgora = "";
      foreach (var w in verts) if (w.y < baixo.y + 0.15f) cand++;
      // pontos testados: até ~300 da faixa de baixo (pés/patas) + ~300 do corpo todo (quem senta no muro apoia o quadril, não o pé)
      int passo = Mathf.Max(1, cand / 300), passoT = Mathf.Max(1, verts.Count / 300), k = 0, kt = 0;
      foreach (var w in verts) {
        bool baixoW = w.y < baixo.y + 0.15f;
        bool usar = baixoW ? (k++ % passo == 0) : (kt++ % passoT == 0);
        if (!usar) continue;
        // OBJETO SÓLIDO: o ponto da malha dentro de um colisor fechado (caixa, cápsula, esfera, convexo) — o raio que parte de dentro
        // não o acha (ex.: vendedor com os pés dentro do balcão). Malha não convexa não dá para testar assim (fica pelo raio).
        if (baixoW && (k % 3 == 0)) {
          int nh = Physics.OverlapSphereNonAlloc(w, 0.003f, dentroCols, MASC, QueryTriggerInteraction.Ignore);
          for (int q = 0; q < nh; q++) { var cq = dentroCols[q]; if (cq.transform.IsChildOf(c.transform)) continue; if (cq is MeshCollider mc && !mc.convex) continue; dentroAgora = cq.name; break; }
        }
        if (!Chao(w, c.transform, out var yW, out var nW, 0.3f)) continue;
        if (w.y - yW < folga) { folga = w.y - yW; yC = yW; nomeC = nW; ponto = w; } }
      if (dentroAgora != "") { s.dentro++; s.dentroDe = dentroAgora + " " + s.fase; }
      if (folga == float.MaxValue) { s.semChao++; continue; }
      baixo = ponto; s.folgaUlt = folga; s.chaoNome = nomeC;
      if (nomeC.Contains("Pedras")) s.pedra++;   // 25/11 (V4): a amostra em que o ponto de contato estava sobre uma pedra do lago
      var ap = c.GetComponent<PipaVerse.ApoioNoChao>();
      if (ap != null) {   // JUNTAS das patas com IK: conferência agora (amostra) + contador do próprio ApoioNoChao (todos os quadros)
        var mj = ap.GetType().GetMethod("ConferirJuntas");
        if (mj != null) { var argsJ = new object[] { 0, 0 }; mj.Invoke(ap, argsJ); s.juntasFora += (int)argsJ[0]; s.juntasConf += (int)argsJ[1]; }
        var pq = ap.GetType().GetProperty("JuntasForaQuadros"); if (pq != null) s.juntasQuadrosFora = (int)pq.GetValue(ap);
      }
      var pnd = c.GetComponent("PatasNoDegrau");   // 25/11 19:45: IK por pata (Cachorro_Mandado, galinhas) — juntas na faixa da espécie
      if (pnd != null) {
        var mj2 = pnd.GetType().GetMethod("ConferirJuntas");
        if (mj2 != null) { var argsJ = new object[] { 0, 0 }; mj2.Invoke(pnd, argsJ); s.juntasFora += (int)argsJ[0]; s.juntasConf += (int)argsJ[1]; }
        var pq2 = pnd.GetType().GetProperty("JuntasForaQuadros"); if (pq2 != null) s.juntasQuadrosFora = Mathf.Max(s.juntasQuadrosFora, (int)pq2.GetValue(pnd));
      }
      if (folga < s.folgaMin) s.noMin = $"{s.fase} vert({baixo.x:F2},{baixo.y:F3},{baixo.z:F2}) chão {yC:F3} {nomeC} ajustePatas {(ap != null ? ap.AjustePatas.ToString("F3") : "-")}";
      if (folga > s.folgaMax) s.noMax = $"{s.fase} vert({baixo.x:F2},{baixo.y:F3},{baixo.z:F2}) chão {yC:F3} {nomeC} ajustePatas {(ap != null ? ap.AjustePatas.ToString("F3") : "-")}";
      s.folgaMax = Mathf.Max(s.folgaMax, folga); s.folgaMin = Mathf.Min(s.folgaMin, folga);
      // 26/11 (foto q10_galinha.png: galinha NO AR com +2 mm contra grama_obj12_…_colisor): também contra a malha DESENHADA do chão
      if (ChaoVisual(baixo, c.transform, out var yVisC, out _)) { if (!visMax.TryGetValue(id, out var vm)) visMax[id] = vm = new[] { float.NegativeInfinity, float.PositiveInfinity, 0f };
        float fv = baixo.y - yVisC; vm[0] = Mathf.Max(vm[0], fv); vm[1] = Mathf.Min(vm[1], fv); vm[2]++; }
      if (folga > 0.02f) s.acima2cm++; if (folga > 0.008f) s.acima8mm++; if (folga < -0.02f) s.enterrado++;
      if (Chao(pos, c.transform, out var yR, out _)) s.raizChao = pos.y - yR;
      s.raizNav = NavMesh.SamplePosition(pos, out var hn, 2f, NavMesh.AllAreas) ? pos.y - hn.position.y : float.NaN;
    }
    if (agora - gravado > 3) { gravado = agora; Gravar(false); }
  }
  static double gravado;

  // "olhar <tipo> <i> <dist> [seg]": o i-ésimo ser do tipo (prefixo do Todos(): mata_Capivara, gato, galinha, cao_rua...) fica parado
  // (IA desligada e NavMeshAgent parado; o ApoioNoChao segue ligado) e o jogador vai para <dist> m de lado dele; a câmera do jogo
  // (Jogo.ConferirOlhar, como nas provas t09) aponta para ele por <seg> s. Depois a IA volta. Nada é gravado.
  // "seguir <tipo> <i> <seg> [x y z clipe vel]": mede UM ser a cada quadro (contato malha × chão) por <seg> s. Com destino: a IA do bicho
  // fica desligada, o NavMeshAgent leva o bicho até x,y,z na velocidade <vel> tocando <clipe> (ex.: escada/rampa, Corrida/Passeio).
  // Resultado: série completa + "mín. por passada" (mínimo da folga numa janela de 0,5 s, que cobre a passada do galope): se o mínimo
  // por passada passa de 8 mm, a pata ficou no ar FORA da fase de voo (flutuando); se só o valor instantâneo passa, é o voo do galope.
  // "jogador <tag> <dx> <dz> <modo:andar|correr|parado> <seg>": o JOGADOR anda na direção (dx, dz) pelo controle de teste do jogo
  // (Jogo.DirTeste / CorrerTeste — o mesmo caminho da tecla) por <seg> s, medindo em TODO quadro: contato malha × chão (pés), altura
  // da raiz, velocidade no plano e a 2ª diferença da altura (tremor). Grava medidas/jogador_<tag>.txt. Para comparar antes × depois
  // (agarrar em degrau/meio-fio = velocidade cai com o controle mandando andar; tremor = 2ª diferença da altura em chão plano).
  static string Jogador(string tag, float dx, float dz, string modo, float seg) {
    var j = PipaVerse.Jogador.Atual; if (j == null) return "sem jogador";
    var ser = new List<(double t, float folga, float y, float v)>(); double t0j = EditorApplication.timeSinceStartup; Vector3 ant = j.transform.position; double tAntJ = t0j;
    string id = System.Guid.NewGuid().ToString(); SessionState.SetString("p09_jogador", id);
    PipaVerse.Jogo.DirTeste = modo == "parado" ? (Vector3?)null : new Vector3(dx, 0f, dz).normalized; PipaVerse.Jogo.CorrerTeste = modo == "correr";
    void Tk() {
      if (SessionState.GetString("p09_jogador", "") != id || !EditorApplication.isPlaying) { EditorApplication.update -= Tk; PipaVerse.Jogo.DirTeste = null; PipaVerse.Jogo.CorrerTeste = false; return; }
      double agora = EditorApplication.timeSinceStartup, t = agora - t0j;
      if (t > seg) {
        EditorApplication.update -= Tk; PipaVerse.Jogo.DirTeste = null; PipaVerse.Jogo.CorrerTeste = false;
        var sb = new System.Text.StringBuilder(); sb.AppendLine($"P09 jogador '{tag}' modo {modo} dir ({dx},{dz}) {ser.Count} quadros");
        if (ser.Count > 3) {
          float mx = ser.Max(x => x.folga), mn = ser.Min(x => x.folga); int acima = ser.Count(x => x.folga > 0.01f), abaixo = ser.Count(x => x.folga < -0.01f);
          float tremor = 0f; for (int k = 2; k < ser.Count; k++) tremor = Mathf.Max(tremor, Mathf.Abs(ser[k].y - 2 * ser[k - 1].y + ser[k - 2].y));
          float vMed = ser.Average(x => x.v); int travou = modo == "parado" ? 0 : ser.Count(x => x.v < 0.5f * vMed && x.t > 0.5);
          sb.AppendLine($"contato pé × chão: máx {mx:F3} mín {mn:F3} m; quadros > 1 cm {acima}, < −1 cm {abaixo}");
          sb.AppendLine($"velocidade média {vMed:F2} m/s; quadros com < 50% da média (agarrou) {travou}; tremor (2ª dif. da altura) máx {tremor * 1000f:F1} mm");
        }
        foreach (var x in ser.Where((x, n) => n % 4 == 0)) sb.AppendLine($"  {x.t:F2}s folga {x.folga:F3} y {x.y:F3} v {x.v:F2}");
        System.IO.Directory.CreateDirectory(pasta); System.IO.File.WriteAllText(pasta + $"jogador_{tag}.txt", sb.ToString()); System.IO.File.WriteAllText(pasta + "ultimo.txt", sb.ToString());
        return;
      }
      var p = j.transform.position; float dtj = (float)(agora - tAntJ); tAntJ = agora; var d = p - ant; d.y = 0f; ant = p;
      float v = dtj > 0f ? d.magnitude / dtj : 0f;
      if (!MaisBaixo(j.transform, out var baixo)) return;
      float folga = float.MaxValue;
      foreach (var w in verts) { if (w.y >= baixo.y + 0.15f) continue; if (Chao(w, j.transform, out var yW, out _, 0.3f)) folga = Mathf.Min(folga, w.y - yW); }
      if (folga == float.MaxValue) return;
      ser.Add((t, folga, p.y, v));
    }
    EditorApplication.update -= Tk; EditorApplication.update += Tk;
    return $"jogador {tag}: {modo} por {seg} s a partir de {j.transform.position:F2}";
  }

  static List<(double t, float f, string clip)> serie = new List<(double, float, string)>();
  static string Seguir(string tipo, int i, float seg, Vector3? destino, string clipe, float vel) {
    var lst = Todos().Where(x => x.tipo.StartsWith(tipo)).Select(x => x.c).ToList(); if (i >= lst.Count) return "só há " + lst.Count + " " + tipo;
    var c = lst[i]; var ia = c as MonoBehaviour; var ag = c.GetComponent<NavMeshAgent>(); var an = c.GetComponentInChildren<Animator>();
    if (destino.HasValue && ag != null && ag.isOnNavMesh) {
      if (ia != null && !(ia is PipaVerse.Personagem)) ia.enabled = false;
      ag.isStopped = false; ag.speed = vel; ag.SetDestination(destino.Value);
      if (an != null && clipe != "") { an.CrossFadeInFixedTime(clipe, 0.2f, 0); an.speed = 1f; }
    }
    serie.Clear(); double t0s = EditorApplication.timeSinceStartup; string id = System.Guid.NewGuid().ToString(); SessionState.SetString("p09_seguir", id);
    void Tk() {
      if (SessionState.GetString("p09_seguir", "") != id || !EditorApplication.isPlaying || c == null) { EditorApplication.update -= Tk; return; }
      double t = EditorApplication.timeSinceStartup - t0s;
      if (t > seg) {
        EditorApplication.update -= Tk; if (ia != null) ia.enabled = true;
        var sb = new System.Text.StringBuilder(); sb.AppendLine($"P09 seguir {tipo} {i} ({c.name}) {serie.Count} quadros");
        float maxI = serie.Count > 0 ? serie.Max(x => x.f) : float.NaN, minI = serie.Count > 0 ? serie.Min(x => x.f) : float.NaN, maxJan = float.NegativeInfinity;
        for (int k = 0; k < serie.Count; k++) { float m = float.MaxValue; for (int q = k; q < serie.Count && serie[q].t - serie[k].t <= 0.5; q++) m = Mathf.Min(m, serie[q].f); if (serie[serie.Count - 1].t - serie[k].t >= 0.5) maxJan = Mathf.Max(maxJan, m); }
        sb.AppendLine($"folga instantânea máx {maxI:F3} mín {minI:F3}; mín por passada (0,5 s) — o pior: {maxJan:F3} m");
        foreach (var x in serie.Where((x, n) => n % 3 == 0)) sb.AppendLine($"  {x.t:F2}s {x.f:F3} {x.clip}");
        System.IO.Directory.CreateDirectory(pasta); System.IO.File.WriteAllText(pasta + $"seguir_{tipo}_{i}.txt", sb.ToString()); System.IO.File.WriteAllText(pasta + "ultimo.txt", sb.ToString());
        return;
      }
      if (!MaisBaixo(c.transform, out var baixo)) return;
      float folga = float.MaxValue;
      foreach (var w in verts) { if (w.y >= baixo.y + 0.15f) continue; if (Chao(w, c.transform, out var yW, out _, 0.3f)) folga = Mathf.Min(folga, w.y - yW); }
      if (folga == float.MaxValue) return;
      string cl = an != null && an.GetCurrentAnimatorClipInfoCount(0) > 0 ? an.GetCurrentAnimatorClipInfo(0)[0].clip.name : "";
      serie.Add((t, folga, cl));
    }
    EditorApplication.update -= Tk; EditorApplication.update += Tk;
    return $"seguindo {c.name} em {c.transform.position:F1} por {seg} s{(destino.HasValue ? " até " + destino.Value.ToString("F1") : "")}";
  }

  static string Olhar(string tipo, int i, float dist, float seg, float camDist) {
    const System.Reflection.BindingFlags BF = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public;
    var lst = Todos().Where(x => x.tipo.StartsWith(tipo)).Select(x => x.c).ToList(); if (i >= lst.Count) return "só há " + lst.Count + " " + tipo;
    var c = lst[i]; var ser = c.transform; var ia = c as MonoBehaviour; if (ia != null && !(ia is PipaVerse.Personagem)) ia.enabled = false;
    var ag = ser.GetComponent<NavMeshAgent>(); if (ag != null && ag.isOnNavMesh) ag.isStopped = true;
    var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); var jog = (PipaVerse.Jogador)typeof(PipaVerse.Jogo).GetField("jogador", BF).GetValue(j);
    var pe = ser.position + ser.right * dist;
    if (Chao(pe + Vector3.up * 2f, jog.transform, out var y, out _)) pe.y = y + 0.05f;
    jog.Teleportar(pe);
    var mi = typeof(PipaVerse.Jogo).GetMethod("ConferirOlhar", BF);
    System.Collections.IEnumerator R() {
      for (float t = 0; t < seg && ser != null; t += Time.unscaledDeltaTime) { mi.Invoke(j, new object[] { ser.position + Vector3.up * 0.3f, false, camDist }); yield return null; }
      if (ia != null) ia.enabled = true; if (ag != null && ag.isOnNavMesh) ag.isStopped = false; typeof(PipaVerse.Jogo).GetMethod("ConferirFim", BF).Invoke(j, null); }
    j.StartCoroutine(R());
    return $"olhando {c.name} em {ser.position:F2} de {pe:F2} por {seg} s (total {lst.Count})";
  }

  // ------------------------------------------------------------------ 25/11 (V5)
  const System.Reflection.BindingFlags BFI = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public;
  static float Campo(object o, string nome) { if (o == null) return float.NaN; var f = o.GetType().GetField(nome, BFI); return f != null && f.FieldType == typeof(float) ? (float)f.GetValue(o) : float.NaN; }

  static string Rastro(string tipo, int i, float seg) {
    // 25/11 21:40: o "Cachorro" do Campão (outro Demo.Cachorro) vinha antes do Cachorro_Mandado na lista — o mandado primeiro
    var lst = Todos().Where(x => x.tipo.StartsWith(tipo)).Select(x => x.c).OrderBy(x => x.name == "Cachorro_Mandado" ? 0 : 1).ToList(); if (i >= lst.Count) return "só há " + lst.Count + " " + tipo;
    var c = lst[i]; var ap = c.GetComponent<PipaVerse.ApoioNoChao>(); var ag = c.GetComponent<NavMeshAgent>(); var an = c.GetComponentInChildren<Animator>();
    var smr = c.GetComponentInChildren<SkinnedMeshRenderer>();
    var linhas = new List<(double t, float f, string l)>(); double t0r = EditorApplication.timeSinceStartup;
    var apoios = new List<float>(); var desl = new List<float>(); string ossoAnt = ""; Vector3 ptAnt = Vector3.zero; double tAnt = 0; string id = System.Guid.NewGuid().ToString();   // 25/11 23:55: pata de apoio (sem a fase de voo)
    SessionState.SetString("p09_rastro", id);
    void Tk() {
      if (SessionState.GetString("p09_rastro", "") != id || !EditorApplication.isPlaying || c == null) { EditorApplication.update -= Tk; return; }
      double t = EditorApplication.timeSinceStartup - t0r;
      if (t > seg) {
        EditorApplication.update -= Tk;
        var sb = new System.Text.StringBuilder(); sb.AppendLine($"P09 rastro {tipo} {i} ({c.name}) {linhas.Count} quadros");
        float maxI = linhas.Count > 0 ? linhas.Max(x => x.f) : float.NaN, minI = linhas.Count > 0 ? linhas.Min(x => x.f) : float.NaN, maxJan = float.NegativeInfinity;
        for (int k = 0; k < linhas.Count; k++) { if (linhas[linhas.Count - 1].t - linhas[k].t < 0.5) break; float m = float.MaxValue;
          for (int q = k; q < linhas.Count && linhas[q].t - linhas[k].t <= 0.5; q++) m = Mathf.Min(m, linhas[q].f); maxJan = Mathf.Max(maxJan, m); }
        sb.AppendLine($"folga instantânea máx {maxI:F3} mín {minI:F3}; mín por passada (0,5 s) — o pior: {maxJan:F3} m; quadros > 8 mm: {linhas.Count(x => x.f > 0.008f)}, < −8 mm: {linhas.Count(x => x.f < -0.008f)}");
        { var ds = desl.OrderBy(x => x).ToList(); float med = ds.Count > 0 ? ds[ds.Count / 2] : float.NaN, p90 = ds.Count > 0 ? ds[(int)(ds.Count * 0.9f)] : float.NaN;
          sb.AppendLine($"DESLIZE DA PATA DE APOIO (mesmo osso no contato, velocidade horizontal): {ds.Count} quadros, mediana {med:F3} m/s, p90 {p90:F3} m/s"); }
        sb.AppendLine($"PATA DE APOIO (contato parado no chão, sem a fase de voo): {apoios.Count} quadros, máx {(apoios.Count > 0 ? apoios.Max() : float.NaN):F3} mín {(apoios.Count > 0 ? apoios.Min() : float.NaN):F3}; fora de −1…+8 mm: {apoios.Count(x => x < -0.001f || x > 0.008f)}");
        if (linhas.Count > 0) { sb.AppendLine("QUADRO DO MÁXIMO: " + linhas.OrderByDescending(x => x.f).First().l); sb.AppendLine("QUADRO DO MÍNIMO: " + linhas.OrderBy(x => x.f).First().l); }
        for (int k = 0; k < linhas.Count; k++) if (k % 3 == 0 || Mathf.Abs(linhas[k].f) > 0.008f) sb.AppendLine("  " + linhas[k].l);
        System.IO.Directory.CreateDirectory(pasta); System.IO.File.WriteAllText(pasta + $"rastro_{tipo}_{i}.txt", sb.ToString()); System.IO.File.WriteAllText(pasta + "ultimo.txt", sb.ToString());
        return;
      }
      if (!MaisBaixo(c.transform, out var baixo)) return;
      float folga = float.MaxValue, yPt = 0f; Vector3 pt = baixo; string nPt = "";
      foreach (var w in verts) { if (w.y >= baixo.y + 0.15f) continue; if (Chao(w, c.transform, out var yW, out var nW, 0.3f) && w.y - yW < folga) { folga = w.y - yW; pt = w; yPt = yW; nPt = nW; } }
      if (folga == float.MaxValue) return;
      string osso = "";
      if (smr != null && smr.bones != null) { float dm = float.MaxValue; foreach (var b in smr.bones) { if (b == null) continue; float d = (b.position - pt).sqrMagnitude; if (d < dm) { dm = d; osso = b.name; } } }
      var pos = c.transform.position; float yVis = Campo(ap, "yVis"), chaoY = Campo(ap, "chaoY"), vy = Campo(ap, "vy");
      var de = pos; if (!float.IsNaN(yVis)) de.y = Mathf.Max(pos.y, yVis);
      string centro = PipaVerse.ChaoMundo.Medir(de, c.transform, out var yCen, out _, out var colCen) ? $"{yCen:F3} {colCen.name}" : "sem chão";
      string nav = "-"; if (ag != null && ag.enabled && ag.isOnNavMesh) nav = $"{ag.nextPosition.y:F3}{(ag.isOnOffMeshLink ? " LINK" : "")} vel {ag.velocity.magnitude:F1}";
      string cl = an != null && an.isActiveAndEnabled && an.GetCurrentAnimatorClipInfoCount(0) > 0 ? an.GetCurrentAnimatorClipInfo(0)[0].clip.name : (an != null && !an.enabled ? "ANIM_OFF" : "");
      if (ossoAnt == osso && t > tAnt) { var dxz = pt - ptAnt; dxz.y = 0f; desl.Add(dxz.magnitude / (float)(t - tAnt)); }   // 26/11: deslize da pata de apoio (m/s)
      bool apoio = ossoAnt == osso && (pt - ptAnt).magnitude < 0.25f * Mathf.Max(0.004f, (float)(t - tAnt)); ossoAnt = osso; ptAnt = pt; tAnt = t;
      if (apoio) apoios.Add(folga);
      linhas.Add((t, folga, $"{t:F2}s folga {folga:F3}{(apoio ? " APOIO" : "")} | {Fase(c)} {cl} | raiz ({pos.x:F2},{pos.y:F3},{pos.z:F2}) nav {nav} | apoio yVis {yVis:F3} chaoY {chaoY:F3} vy {vy:F2} ajuste {(ap != null ? ap.AjustePatas.ToString("F3") : "-")} | raio do centro {centro} | contato ({pt.x:F2},{pt.y:F3},{pt.z:F2}) osso {osso} chão {yPt:F3} {nPt}"));
    }
    EditorApplication.update -= Tk; EditorApplication.update += Tk;
    return $"rastro de {c.name} em {c.transform.position:F2} por {seg} s";
  }

  static string PedraSeca(int i) {
    var cap = Todos().Where(x => x.tipo == "mata_Capivara").Select(x => x.c).ElementAtOrDefault(i); if (cap == null) return "sem capivara " + i;
    var ap = cap.GetComponent<PipaVerse.ApoioNoChao>(); var vis = ap != null ? ap.Visual : cap.transform;
    // tamanho da capivara pela malha: meio comprimento (frente/trás) e meia largura no chão
    MaisBaixo(cap.transform, out _); float compr = 0.45f, larg = 0.15f;
    if (verts.Count > 0) { var fw = cap.transform.forward; fw.y = 0; fw.Normalize(); var rt = Vector3.Cross(Vector3.up, fw);
      float a0 = float.MaxValue, a1 = float.MinValue, b0 = float.MaxValue, b1 = float.MinValue; var o = cap.transform.position;
      foreach (var w in verts) { var d = w - o; float pf = Vector3.Dot(d, fw), pr = Vector3.Dot(d, rt); a0 = Mathf.Min(a0, pf); a1 = Mathf.Max(a1, pf); b0 = Mathf.Min(b0, pr); b1 = Mathf.Max(b1, pr); }
      compr = Mathf.Clamp((a1 - a0) * 0.35f, 0.2f, 0.7f); larg = Mathf.Clamp((b1 - b0) * 0.3f, 0.08f, 0.3f); }
    // água: o topo das malhas de água/lago (não pedra) — a pedra escolhida tem de estar ACIMA dela (seca)
    var aguas = Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None).Where(r => { var n = r.name.ToLowerInvariant(); return !n.Contains("pedra") && (n.Contains("agua") || n.Contains("água") || n.Contains("water") || n.Contains("lago")); }).Select(r => r.bounds).ToList();
    float Agua(Vector3 p) { float y = float.NegativeInfinity; foreach (var b in aguas) if (p.x >= b.min.x && p.x <= b.max.x && p.z >= b.min.z && p.z <= b.max.z) y = Mathf.Max(y, b.max.y); return y; }
    var pedras = Object.FindObjectsByType<Collider>(FindObjectsSortMode.None).Where(k => k.enabled && !k.isTrigger && k.gameObject.activeInHierarchy && ((1 << k.gameObject.layer) & MASC) != 0
      && (k.name.Contains("Pedras") || (k.transform.parent != null && k.transform.parent.name.Contains("Pedras")))).ToList();
    if (pedras.Count == 0) return "nenhum colisor Pedras_lago carregado";
    bool Topo(Vector3 p, Collider alvo, out float y) { y = 0f; if (!Physics.Raycast(p + Vector3.up * 3f, Vector3.down, out var h, 6f, MASC, QueryTriggerInteraction.Ignore)) return false;
      // 25/11 20:05: nenhuma das 153 pedras era plana com normal ≥ 0,9 no mesmo colisor (Play 19:07) — aceita qualquer Pedras_lago e normal ≥ 0,75
      if (!(h.collider == alvo || h.collider.name.Contains("Pedras")) || h.normal.y < 0.75f) return false; y = h.point.y; return true; }
    float melhor = float.MaxValue; Vector3 alvoP = Vector3.zero, alvoF = Vector3.forward; Collider alvoC = null;
    var dirs = new[] { Vector3.forward, Vector3.right, (Vector3.forward + Vector3.right).normalized, (Vector3.forward - Vector3.right).normalized };
    foreach (var k in pedras.OrderBy(k => (k.bounds.center - cap.transform.position).sqrMagnitude).Take(40)) {
      var b = k.bounds;
      for (float x = b.min.x + 0.2f; x <= b.max.x - 0.2f; x += 0.2f)
        for (float z = b.min.z + 0.2f; z <= b.max.z - 0.2f; z += 0.2f) {
          if (!Topo(new Vector3(x, b.max.y, z), k, out var y0)) continue;
          if (y0 < Agua(new Vector3(x, 0, z)) + 0.05f) continue;   // molhada (dentro da água) → não serve
          foreach (var f in dirs) { var r = Vector3.Cross(Vector3.up, f); float dmax = 0f; bool ok = true;
            foreach (var q in new[] { f * compr + r * larg, f * compr - r * larg, -f * compr + r * larg, -f * compr - r * larg }) {
              if (!Topo(new Vector3(x, b.max.y, z) + q, k, out var yq)) { ok = false; break; } dmax = Mathf.Max(dmax, Mathf.Abs(yq - y0)); }
            if (ok && dmax < melhor) { melhor = dmax; alvoP = new Vector3(x, y0, z); alvoF = f; alvoC = k; } }
        }
    }
    if (alvoC == null) return $"nenhuma pedra seca e plana para a capivara ({pedras.Count} colisores Pedras, pé {compr:F2}×{larg:F2} m)";
    var ia = cap as MonoBehaviour; if (ia != null) ia.enabled = false;
    var ag = cap.GetComponent<NavMeshAgent>(); if (ag != null) ag.enabled = false;   // fora do NavMesh: a pedra não é andável
    cap.transform.SetPositionAndRotation(alvoP, Quaternion.LookRotation(alvoF));
    var an = cap.GetComponentInChildren<Animator>();
    if (an != null) foreach (var n in new[] { "Parado", "Parada", "Idle", "idle" }) if (an.HasState(0, Animator.StringToHash(n))) { an.CrossFadeInFixedTime(n, 0.2f, 0); break; }
    // confere por raio: o chão sob cada canto das patas é a pedra escolhida
    int sob = 0; var rr = Vector3.Cross(Vector3.up, alvoF);
    foreach (var q in new[] { alvoF * compr + rr * larg, alvoF * compr - rr * larg, -alvoF * compr + rr * larg, -alvoF * compr - rr * larg })
      if (Physics.Raycast(alvoP + q + Vector3.up * 0.5f, Vector3.down, out var h, 2f, MASC, QueryTriggerInteraction.Ignore) && h.collider.name.Contains("Pedras")) sob++;
    return $"capivara {cap.name} em {alvoP:F2} sobre {alvoC.name} (desnível sob as patas {melhor * 1000f:F0} mm; {sob}/4 cantos sobre a pedra por raio; água ali {Agua(alvoP):F2})";
  }

  static System.Action<UnityEngine.Rendering.ScriptableRenderContext, Camera> ganchoFoto;
  static string Foto2(string nome, string tipo, int i, float dist, bool pes = false) {
    // 25/11 20:05 (coordenador): tipo EXATO ("gato" não pega o gato_missao) e i < 0 = o mais perto do JOGADOR (o setor carregado onde ele está:
    // a foto p7_gato saiu de um gato da Laje Nova não carregado de perto, chão bege liso). O chão sob o bicho vai no resultado.
    var lstF = Todos().Where(x => x.tipo == tipo).Select(x => x.c).OrderBy(x => x.name == "Cachorro_Mandado" ? 0 : 1).ToList(); var pj = PipaVerse.Jogador.Atual != null ? PipaVerse.Jogador.Atual.transform.position : Vector3.zero;
    var c = i < 0 ? lstF.OrderBy(x => (x.transform.position - pj).sqrMagnitude).FirstOrDefault() : lstF.ElementAtOrDefault(i); if (c == null) return "sem " + tipo + " " + i;
    string chaoF = Chao(c.transform.position + Vector3.up * 0.5f, c.transform, out var yChF, out var nChF, 0.5f) ? nChF : "sem chão";
    var cm = Camera.main; if (cm == null) return "sem câmera";
    var ser = c.transform; var ia = c as MonoBehaviour; if (ia != null && !(ia is PipaVerse.Personagem)) ia.enabled = false;   // 25/11 23:55: o gato da diária também para (fugiu da foto q10)
    var ag = ser.GetComponent<NavMeshAgent>(); if (ag != null && ag.enabled && ag.isOnNavMesh) ag.isStopped = true;
    if (!MaisBaixo(ser, out _) || verts.Count == 0) return "sem malha";
    var bb = new Bounds(verts[0], Vector3.zero); foreach (var w in verts) bb.Encapsulate(w);
    var jog = PipaVerse.Jogador.Atual;
    // câmera ao lado do bicho (direita, esquerda, frente, diagonais), um pouco acima, olhando o centro; nada no caminho (raio ao centro e aos extremos)
    var fw = ser.forward; fw.y = 0; fw.Normalize(); var rt = Vector3.Cross(Vector3.up, fw);
    Vector3 camP = Vector3.zero; Quaternion camR = Quaternion.identity; string lado = "";
    foreach (var (d, n) in new[] { (rt, "direita"), (-rt, "esquerda"), ((rt + fw).normalized, "diagonal dir."), ((-rt + fw).normalized, "diagonal esq."), (fw, "frente") }) {
      var alvoC = pes ? new Vector3(bb.center.x, bb.min.y + 0.15f * bb.size.y, bb.center.z) : bb.center;   // 26/11: "pes" = zoom nas patas, câmera quase no chão
      var p = alvoC + d * dist + Vector3.up * (pes ? 0.08f : 0.35f * dist);
      if (Physics.CheckSphere(p, pes ? 0.03f : 0.15f, MASC, QueryTriggerInteraction.Ignore)) continue;   // 26/11: nas patas a câmera fica a 8 cm do chão
      bool livre = true;
      foreach (var alvo in new[] { bb.center, new Vector3(bb.min.x, bb.center.y, bb.center.z), new Vector3(bb.max.x, bb.center.y, bb.center.z), new Vector3(bb.center.x, bb.min.y + 0.02f, bb.center.z) }) {
        var hs = Physics.RaycastAll(p, (alvo - p).normalized, Vector3.Distance(p, alvo), ~0, QueryTriggerInteraction.Ignore);
        if (hs.Any(h => !h.collider.transform.IsChildOf(ser) && (jog == null || !h.collider.transform.IsChildOf(jog.transform)))) { livre = false; break; } }
      if (!livre) continue;
      camP = p; camR = Quaternion.LookRotation(alvoC - p); lado = n; break;
    }
    if (lado == "") return $"foto {nome}: nenhum lado livre a {dist} m de {c.name}";
    // fração: o MAIOR lado da malha (vértices projetados) no quadro, com a câmera já na pose da foto
    cm.transform.SetPositionAndRotation(camP, camR);
    float x0 = 1, y0 = 1, x1 = 0, y1 = 0; int passo = Mathf.Max(1, verts.Count / 2000);
    for (int k = 0; k < verts.Count; k += passo) { var v = cm.WorldToViewportPoint(verts[k]); if (v.z <= 0) continue; x0 = Mathf.Min(x0, v.x); x1 = Mathf.Max(x1, v.x); y0 = Mathf.Min(y0, v.y); y1 = Mathf.Max(y1, v.y); }
    float lado01 = Mathf.Max(Mathf.Clamp01(x1) - Mathf.Clamp01(x0), Mathf.Clamp01(y1) - Mathf.Clamp01(y0));
    // 26/11: no modo patas, a faixa de baixo da malha (≤ 15 % da altura) tem de estar INTEIRA no quadro (as 4 patas), senão não salva
    string patasNoQuadro = "";
    if (pes) { float hcorte = bb.min.y + 0.15f * bb.size.y; int dentroQ = 0, foraQ = 0;
      for (int k = 0; k < verts.Count; k += passo) { if (verts[k].y > hcorte) continue; var v = cm.WorldToViewportPoint(verts[k]); if (v.z > 0 && v.x > 0.03f && v.x < 0.97f && v.y > 0.03f && v.y < 0.97f) dentroQ++; else foraQ++; }
      patasNoQuadro = foraQ == 0 && dentroQ > 0 ? " patas=sim" : $" patas=nao ({foraQ} pontos das patas fora do quadro)";
      if (foraQ > 0 || dentroQ == 0) return $"foto {nome}: patas fora do quadro a {dist} m de {c.name} ({foraQ} fora, {dentroQ} dentro) — não salva"; }
    // o gancho segura a câmera na pose em todo quadro até a foto (vale sobre o controle da câmera do jogo; não cria câmera nem RenderTexture)
    if (ganchoFoto != null) UnityEngine.Rendering.RenderPipelineManager.beginCameraRendering -= ganchoFoto;
    ganchoFoto = (ctx, cam) => { if (cam == cm) cam.transform.SetPositionAndRotation(camP, camR); };
    UnityEngine.Rendering.RenderPipelineManager.beginCameraRendering += ganchoFoto;
    var escondidos = new List<Renderer>(); if (jog != null) foreach (var r in jog.GetComponentsInChildren<Renderer>()) if (r.enabled) { r.enabled = false; escondidos.Add(r); }
    // 25/11 19:30: o cilindro do marcador da missão (JogoMarcadores: "Marcador_<id>") passava na frente do Cachorro_Mandado — some na foto
    foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
      if (r.enabled && (r.name.StartsWith("Marcador") || r.name == "Beacon" || (r.transform.parent != null && (r.transform.parent.name.StartsWith("Marcador") || r.transform.parent.name == "Beacon")) || (r.transform.root != null && (r.transform.root.name.StartsWith("Marcador") || r.transform.root.name == "Beacon")))) { r.enabled = false; escondidos.Add(r); }   // + o farol amarelo do destino (Jogo.cs:328 "Beacon")
    var telas = Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None).Where(cv => cv.enabled && cv.gameObject.activeInHierarchy && cv.isRootCanvas).Select(cv => cv.gameObject).ToList();
    foreach (var g in telas) g.SetActive(false);
    var docs = new List<object>();
    foreach (var mb in Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None)) {
      if (mb == null || mb.GetType().Name != "UIDocument" || !mb.isActiveAndEnabled) continue;
      var root = mb.GetType().GetProperty("rootVisualElement")?.GetValue(mb); if (root == null) continue;
      var pv = root.GetType().GetProperty("visible"); if (pv == null || !(bool)pv.GetValue(root)) continue; pv.SetValue(root, false); docs.Add(root); }
    System.IO.Directory.CreateDirectory(fotos); var f = fotos + nome + ".png"; if (System.IO.File.Exists(f)) System.IO.File.Delete(f);
    var j = Object.FindFirstObjectByType<PipaVerse.Jogo>();
    System.Collections.IEnumerator R() {
      yield return null; yield return null; ScreenCapture.CaptureScreenshot(f); yield return new WaitForSecondsRealtime(1.5f);
      UnityEngine.Rendering.RenderPipelineManager.beginCameraRendering -= ganchoFoto; ganchoFoto = null;
      foreach (var r in escondidos) if (r != null) r.enabled = true; foreach (var g in telas) if (g != null) g.SetActive(true);
      foreach (var r in docs) r.GetType().GetProperty("visible").SetValue(r, true);
      if (ia != null) ia.enabled = true; if (ag != null && ag.enabled && ag.isOnNavMesh) ag.isStopped = false;
    }
    j.StartCoroutine(R());
    return $"foto {f}{patasNoQuadro} bicho={c.name} chão_sob_ele={chaoF} a {Vector3.Distance(c.transform.position, pj):F0} m do jogador fracao={lado01 * 100f:F0}% dist={Vector3.Distance(camP, bb.center):F1}m lado={lado} hora={PipaVerse.CicloDiaNoite.Hora:F1} (câmera livre; jogador escondido: {escondidos.Count} malhas; {telas.Count} telas e {docs.Count} UIDocument escondidos; nada tapando por raio)";
  }

  // 26/11: altura da MALHA DESENHADA do chão sob p (raio vertical × triângulos das MeshRenderer do cenário, sem colisor), a mais alta
  // abaixo de p+0,3. Malhas legíveis só; vértices em mundo guardados por renderer. Nome sem "colisor".
  static Dictionary<int, (Vector3[] v, int[] tr)> malhasChao = new Dictionary<int, (Vector3[], int[])>();
  static MeshRenderer[] rendsChao; static double rendsQuando = -99;
  static bool ChaoVisual(Vector3 p, Transform dono, out float y, out string nome) {
    y = float.NegativeInfinity; nome = "";
    if (rendsChao == null || EditorApplication.timeSinceStartup - rendsQuando > 20) { rendsChao = Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None); rendsQuando = EditorApplication.timeSinceStartup; }
    foreach (var r in rendsChao) {
      // 26/11: só a malha que está SENDO DESENHADA (isVisible): a margem do lago tem a versão "_medio" (LOD, simplificada) que não aparece de perto
      if (r == null || !r.enabled || !r.isVisible || !r.gameObject.activeInHierarchy || r.name.Contains("colisor") || (dono != null && r.transform.IsChildOf(dono))) continue;
      var b = r.bounds; if (p.x < b.min.x || p.x > b.max.x || p.z < b.min.z || p.z > b.max.z || b.min.y > p.y + 0.3f || b.max.y < p.y - 2f) continue;
      if (((1 << r.gameObject.layer) & MASC) == 0) continue;
      int id = r.GetInstanceID();
      if (!malhasChao.TryGetValue(id, out var m)) {
        var mf = r.GetComponent<MeshFilter>(); if (mf == null || mf.sharedMesh == null || !mf.sharedMesh.isReadable || mf.sharedMesh.vertexCount > 200000) { malhasChao[id] = (null, null); continue; }
        var vs = mf.sharedMesh.vertices; var M = r.transform.localToWorldMatrix; for (int k = 0; k < vs.Length; k++) vs[k] = M.MultiplyPoint3x4(vs[k]);
        malhasChao[id] = m = (vs, mf.sharedMesh.triangles); }
      if (m.v == null) continue;
      for (int k = 0; k + 2 < m.tr.Length; k += 3) {
        var a = m.v[m.tr[k]]; var bb = m.v[m.tr[k + 1]]; var cc = m.v[m.tr[k + 2]];
        if (p.x < Mathf.Min(a.x, Mathf.Min(bb.x, cc.x)) || p.x > Mathf.Max(a.x, Mathf.Max(bb.x, cc.x)) || p.z < Mathf.Min(a.z, Mathf.Min(bb.z, cc.z)) || p.z > Mathf.Max(a.z, Mathf.Max(bb.z, cc.z))) continue;
        float den = (bb.z - cc.z) * (a.x - cc.x) + (cc.x - bb.x) * (a.z - cc.z); if (Mathf.Abs(den) < 1e-9f) continue;
        float l1 = ((bb.z - cc.z) * (p.x - cc.x) + (cc.x - bb.x) * (p.z - cc.z)) / den, l2 = ((cc.z - a.z) * (p.x - cc.x) + (a.x - cc.x) * (p.z - cc.z)) / den, l3 = 1f - l1 - l2;
        if (l1 < 0f || l2 < 0f || l3 < 0f) continue;
        float yy = l1 * a.y + l2 * bb.y + l3 * cc.y; if (yy <= p.y + 0.3f && yy > y) { y = yy; nome = r.name; } } }
    return nome != "";
  }

  static void Fim() { EditorApplication.update -= Tick; SessionState.SetString("p09_vivo", ""); Gravar(true); }

  static string Lista(string tipo) {
    var sb = new System.Text.StringBuilder();
    foreach (var (c, t) in Todos()) if (tipo == "" || t.StartsWith(tipo)) sb.AppendLine($"{t} {c.name} {c.transform.position.x:F1} {c.transform.position.y:F2} {c.transform.position.z:F1}");
    return sb.Length == 0 ? "nenhum" : sb.ToString();
  }

  static void Gravar(bool fim) {
    var sb = new System.Text.StringBuilder();
    var cam = Camera.main;
    sb.AppendLine($"P09 censo '{tag}' {(fim ? "FIM" : "parcial")} t={EditorApplication.timeSinceStartup - t0:F0}s raio {raio} m jogador {(PipaVerse.Jogador.Atual ? PipaVerse.Jogador.Atual.transform.position.ToString("F1") : "-")} câmera {(cam ? cam.transform.position.ToString("F1") : "-")} hora {PipaVerse.CicloDiaNoite.Hora:F1}");
    sb.AppendLine($"FOLGA = ponto da malha mais perto do chão − chão real embaixo dele (m). >0 flutua, <0 enterrado. LEI: |folga| ≤ 0,008.");
    sb.AppendLine("tipo | seres | amostras | folga máx | folga mín | seres >2cm | seres >8mm | enterrados >2cm | sem chão");
    sb.AppendLine($"JUNTAS fora da faixa: {seres.Values.Sum(x => x.juntasFora)} (amostras do censo, {seres.Values.Sum(x => x.juntasConf)} juntas com IK conferidas) | quadros com junta fora (ApoioNoChao): {seres.Values.Sum(x => x.juntasQuadrosFora)} " + string.Join(", ", seres.Values.Where(x => x.juntasFora > 0 || x.juntasQuadrosFora > 0).Select(x => x.tipo + " " + x.nome + " " + x.juntasFora + "/" + x.juntasQuadrosFora)));
    // 26/11: folga contra a MALHA DESENHADA do chão (não o colisor), por tipo — é a que se vê
    foreach (var g in seres.Where(kv => visMax.ContainsKey(kv.Key)).GroupBy(kv => kv.Value.tipo).OrderBy(g => g.Key))
      sb.AppendLine($"VISUAL {g.Key} | {g.Count()} | {g.Max(kv => visMax[kv.Key][0]):F3} | {g.Min(kv => visMax[kv.Key][1]):F3} | " + string.Join(", ", g.Where(kv => visMax[kv.Key][0] > 0.008f || visMax[kv.Key][1] < -0.001f).Select(kv => kv.Value.nome + " " + visMax[kv.Key][0].ToString("F3") + "/" + visMax[kv.Key][1].ToString("F3"))));
    sb.AppendLine("SOBRE PEDRA (amostras com o contato numa Pedras_lago): " + string.Join(", ", seres.Values.Where(x => x.pedra > 0).Select(x => x.tipo + " " + x.nome + " " + x.pedra)));
    foreach (var g in seres.Values.Where(x => x.amostras > 0).GroupBy(x => x.tipo).OrderBy(g => g.Key)) {
      var l = g.ToList();
      float mx = l.Where(x => !float.IsInfinity(x.folgaMax)).Select(x => x.folgaMax).DefaultIfEmpty(float.NaN).Max();
      float mn = l.Where(x => !float.IsInfinity(x.folgaMin)).Select(x => x.folgaMin).DefaultIfEmpty(float.NaN).Min();
      sb.AppendLine($"{g.Key} | {l.Count} | {l.Sum(x => x.amostras)} | {mx:F3} | {mn:F3} | {l.Count(x => x.acima2cm > 0)} | {l.Count(x => x.acima8mm > 0)} | {l.Count(x => x.enterrado > 0)} | {l.Count(x => x.semChao > 0)}");
    }
    var todos = seres.Values.Where(x => x.amostras > 0).ToList();
    sb.AppendLine($"TOTAL seres {todos.Count}; >2cm {todos.Count(x => x.acima2cm > 0)}; >8mm {todos.Count(x => x.acima8mm > 0)}; folga máx {(todos.Count > 0 ? todos.Max(x => float.IsInfinity(x.folgaMax) ? -9 : x.folgaMax) : 0):F3} m");
    sb.AppendLine("PIORES (folga máx): tipo nome fase dist | folga máx/últ | raiz−chão | raiz−NavMesh | chão | pos");
    foreach (var s in todos.OrderByDescending(x => float.IsInfinity(x.folgaMax) ? -9 : x.folgaMax).Take(25))
      sb.AppendLine($"  {s.tipo} {s.nome} {s.fase} {s.dist:F0}m | {s.folgaMax:F3}/{s.folgaUlt:F3} | {s.raizChao:F3} | {s.raizNav:F3} | {s.chaoNome} | {s.pos.x:F1} {s.pos.y:F2} {s.pos.z:F1} || no máx: {s.noMax}");
    sb.AppendLine($"DENTRO DE OBJETO (colisor fechado): {todos.Count(x => x.dentro > 0)} seres");
    foreach (var s in todos.Where(x => x.dentro > 0).Take(15)) sb.AppendLine($"  {s.tipo} {s.nome} {s.dentro} amostras || {s.dentroDe}");
    sb.AppendLine("MAIS ENTERRADOS (folga mín):");
    foreach (var s in todos.Where(x => x.folgaMin < -0.008f).OrderBy(x => x.folgaMin).Take(15)) sb.AppendLine($"  {s.tipo} {s.nome} {s.folgaMin:F3} || no mín: {s.noMin}");
    var sem = todos.Where(x => x.semChao > 0).ToList();
    if (sem.Count > 0) { sb.AppendLine("SEM CHÃO (nenhum colisor embaixo):"); foreach (var s in sem.Take(15)) sb.AppendLine($"  {s.tipo} {s.nome} {s.dist:F0}m {s.pos.x:F1} {s.pos.y:F2} {s.pos.z:F1}"); }
    var txt = sb.ToString();
    try { System.IO.File.WriteAllText(pasta + tag + ".txt", txt); System.IO.File.WriteAllText(pasta + "ultimo.txt", txt); } catch { }
  }
}
