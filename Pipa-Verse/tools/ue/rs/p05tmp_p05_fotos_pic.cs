// 25/11/2026 16:00 (P05 no Play do P04: sem trava, sem abrir/fechar editor, ≤ 3 min). Base: p05_fotos_ceu.cs; poste ≤ 30 s. ARG = "prefixo" (todos) ou "prefixo|celula" (só os da célula).
// 3 postes da Praça do Vento (25/11, setor mais leve): Poste_RE_0654 + Fios_RE_0653_0654 (13_2), Poste_RE_0653 + Fios_RE_0652_0653
// (14_2), Poste_RE_0655 + Ramal_RE_0487.007_1 (ramal de casa, 12_2). Foco = ponto de fixação do censo (medidas/postes_isolador_censo.json). Para cada poste:
//   1) teleporta o jogador para o chão a ~4 m do poste e ESPERA (até 150 s, mínimo 10 s) o poste e o cabo-alvo existirem carregados;
//   2) "perto": só durante a foto (~1,5 s), a câmera principal é posta no beginCameraRendering do URP (depois do LateUpdate do jogo,
//      nada é desligado) a 3–6 m do foco, de lado para o
//      cabo, olhando o isolador; escolhe o lado sem nada na frente (raio câmera→foco sem colisor que não seja o poste/cabo);
//   3) "jogador": a câmera do jogo (rig) de baixo, a ~4 m do poste.
// Em cada foto o log anota: alvo achado (nome, distância), distância câmera→foco, posição do foco na tela (projeção, 0..1) e o que
// está na frente. Fotos em production/qa/evidence/pedidos_2026-11-23/p05_postes_fios/<prefixo>_<poste>_<perto|jogador>.png.
using UnityEngine; using UnityEngine.Rendering; using UnityEditor; using System.Reflection; using System.Collections.Generic; using System.Linq;
public static class Script {
  const string ARG0 = "pic|-1_1,-3_5,0_1,0_5"; static string ARG => ARG0.Split('|')[0]; static string CEL => ARG0.Contains("|") ? ARG0.Split('|')[1] : "";
  const string FOTOS = "D:/Pipa Verse/Pipa-Verse/production/qa/evidence/pedidos_2026-11-23/p05_postes_fios/";
  const string LOG = "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-23/p05_postes_fios/medidas/";
  class Alvo { public string rotulo, poste, cabo; public Vector3 pe, foco, outra; public float dCenso; }
  static Vector3 jogDest; static bool reteleporte; static Alvo reserva; static List<Alvo> lista; static int i, etapa; static double t0, tEtapa; static Vector3 lado, camPerto; static string obsPerto = ""; static Vector3 focoAtual; static bool fixar;
  static void AntesDeDesenhar(ScriptableRenderContext ctx, Camera c) {
    if (!fixar || c != Camera.main) return; c.transform.position = camPerto; c.transform.rotation = Quaternion.LookRotation(focoAtual - camPerto, Vector3.up); }
  static System.Text.StringBuilder log = new System.Text.StringBuilder();
  static readonly BindingFlags BF = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance;
  static Alvo A(string r, string p, string c, Vector3 pe, Vector3 foco, Vector3 outra, float d) => new Alvo { rotulo = r, poste = p, cabo = c, pe = pe, foco = foco, outra = outra, dCenso = d };

  public static string Run() {
    if (!EditorApplication.isPlaying) return "ERRO: fora do Play";
    System.IO.Directory.CreateDirectory(FOTOS); System.IO.Directory.CreateDirectory(LOG);
    lista = new List<Alvo> {   // P05 v2: 2 postes da Vila e 2 da Laje Nova, foco = ponta NOVA na cruzeta
      A("vila", "Poste_33", "Fios_22_33", new Vector3(-49.084f, 0.161f, 57.392f), new Vector3(-48.137f, 9.289f, 56.623f), new Vector3(-43.488f, 11.240f, 42.795f), 0.0f),
      A("vila", "Poste_27", "Fios_27_28", new Vector3(46.916f, 0.160f, 57.392f), new Vector3(47.879f, 9.060f, 56.716f), new Vector3(32.008f, 8.400f, 57.384f), 0.0f),
      A("ln", "PosteEnergia_LN_033", "Fios_LN_033_040", new Vector3(40.066f, 0.413f, 279.400f), new Vector3(40.476f, 10.893f, 279.065f), new Vector3(40.739f, 15.359f, 312.247f), 0.0f),
      A("ln", "PosteEnergia_LN_025", "Fios_LN_024_025", new Vector3(-120.000f, 0.350f, 267.500f), new Vector3(-119.594f, 12.304f, 267.900f), new Vector3(-111.892f, 9.555f, 268.048f), 0.0f),
    };
    reserva = A("rua_reserva", "Poste_RE_0652", "Fios_RE_0651_0652", new Vector3(750.11f, 0.15f, 135.90f), new Vector3(749.849f, 9.405f, 136.257f), new Vector3(783.927f, 9.405f, 135.9f), 0.01f);   // só se o 0654 não carregar
    if (CEL != "") lista = lista.Where(x => CEL.Split(',').Contains($"{Mathf.FloorToInt(x.pe.x / 50f)}_{Mathf.FloorToInt(x.pe.z / 50f)}")).ToList();
    i = 0; etapa = 0; log.Clear(); log.AppendLine("P05 fotos FIO PICOTADO (chave desligado × ligado) " + ARG0 + " " + System.DateTime.Now + " | pipeline: " + (GraphicsSettings.currentRenderPipeline ? GraphicsSettings.currentRenderPipeline.name : "NENHUM (a câmera de perto não seria aplicada)"));
    Application.runInBackground = true; EditorApplication.isPaused = false;
    t0 = EditorApplication.timeSinceStartup; EditorApplication.update -= Tick; EditorApplication.update += Tick;
    return "fotos iniciadas " + ARG0 + " (" + lista.Count + " postes)";
  }

  static Transform Poste(Alvo a) {
    Transform best = null; float dm = 3f;
    foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None)) {
      if (t.name != a.poste) continue; var d = new Vector2(t.position.x - a.pe.x, t.position.z - a.pe.z).magnitude; if (d < dm) { dm = d; best = t; } }
    return best;
  }
  static MeshRenderer Cabo(Alvo a) {
    MeshRenderer best = null; float dm = 2f;
    foreach (var mr in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None)) {
      if (mr.name != a.cabo || !mr.enabled) continue; var d = Mathf.Sqrt(mr.bounds.SqrDistance(a.foco)); if (d < dm) { dm = d; best = mr; } }
    return best;
  }
  static PipaVerse.CameraRig Rig() {
    var jogo = Object.FindFirstObjectByType<PipaVerse.Jogo>(); var f = typeof(PipaVerse.Jogo).GetField("rig", BF); return f?.GetValue(jogo) as PipaVerse.CameraRig;
  }
  // colisores entre a câmera e o foco que não são do poste nem do cabo (nada na frente)
  static string NaFrente(Vector3 cam, Vector3 foco, Transform poste) {
    var d = foco - cam; var hs = Physics.RaycastAll(cam, d.normalized, d.magnitude - 0.25f, ~0, QueryTriggerInteraction.Ignore);
    var outros = hs.Where(h => !(poste && h.collider.transform.IsChildOf(poste)) && !h.collider.name.StartsWith("Fios_") && !h.collider.name.StartsWith("Ramal_")).Select(h => h.collider.name).Distinct().ToList();
    // árvore/folhagem costuma não ter colisor: também as caixas dos renderers (fora poste, cabos e coisas > 40 m como chão)
    var raio = new Ray(cam, d.normalized);
    foreach (var mr in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None)) {
      if (!mr.enabled || mr.name.EndsWith("_medio") || mr.name.StartsWith("Fios_") || mr.name.StartsWith("Ramal_") || (poste && mr.transform.IsChildOf(poste))) continue;
      var b = mr.bounds; if (b.size.x > 40f || b.size.z > 40f) continue;
      if ((b.Contains(cam) || (b.IntersectRay(raio, out var dd) && dd < d.magnitude - 0.3f)) && !outros.Contains(mr.name)) outros.Add(mr.name + "(caixa)"); }
    return outros.Count == 0 ? "nada" : string.Join(", ", outros.Take(4));
  }
  // o que fica ATRÁS do isolador na linha da câmera (até 150 m): "céu" se nada
  static string Ceu(Vector3 cam, Vector3 foco, Transform poste) {
    var d = (foco - cam).normalized; var o = foco + d * 0.4f; var hs = Physics.RaycastAll(o, d, 150f, ~0, QueryTriggerInteraction.Ignore)
      .Where(h => !(poste && h.collider.transform.IsChildOf(poste)) && !h.collider.name.StartsWith("Fios_") && !h.collider.name.StartsWith("Ramal_")).Select(h => h.collider.name).ToList();
    var raio = new Ray(o, d);
    foreach (var mr in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None)) {
      if (!mr.enabled || mr.name.StartsWith("Fios_") || mr.name.StartsWith("Ramal_") || (poste && mr.transform.IsChildOf(poste))) continue;
      var b = mr.bounds; if (b.size.x > 300f || b.size.z > 300f) continue;
      if (b.IntersectRay(raio, out var dd) && dd < 150f) hs.Add(mr.name + "(caixa)"); }
    return hs.Count == 0 ? "céu" : string.Join(", ", hs.Distinct().Take(3));
  }
  static bool Carregando() => Object.FindObjectsByType<RectTransform>(FindObjectsSortMode.None).Any(t => t.name == "carregando" && t.gameObject.activeInHierarchy);   // critério do P08 (p08_p.cs:53-56)
  static bool DialogoAberto() { var jogo = Object.FindFirstObjectByType<PipaVerse.Jogo>(); if (jogo == null) return false;
    var d = typeof(PipaVerse.Jogo).GetField("dialogo", BF)?.GetValue(jogo) as PipaVerse.Demo.Dialogo; return d != null && d.Ativo; }
  static string Tela(Camera c, Vector3 foco) {
    var v = c.WorldToViewportPoint(foco); bool dentro = v.z > 0 && v.x > 0.05f && v.x < 0.95f && v.y > 0.05f && v.y < 0.95f;
    return $"foco na tela ({v.x:F2}, {v.y:F2}) {(dentro ? "DENTRO do quadro" : "FORA do quadro")}, a {v.z:F1} m";
  }
  static void Tick() {
    try { TickInterno(); } catch (System.Exception e) {
      erros++; log.AppendLine($"  ERRO {erros} no passo {etapa} do alvo {i}: {e.GetType().Name}: {e.Message} — passo para o próximo");
      try { pngEsperado = null; DevolverHudSePronto(); Soltar(); } catch { }
      i++; etapa = 0; if (erros >= 3) Fim("3 erros — parei"); } }
  static void TickInterno() {
    if (!EditorApplication.isPlaying) { Fim("saiu do Play"); return; }
    if (System.IO.File.Exists("D:/Pipa Verse/Pipa-Verse/tools/.play_p05_fim")) { Fim("tempo do Play do P04 acabou (.play_p05_fim)"); return; }
    double t = EditorApplication.timeSinceStartup - t0;
    if (i >= lista.Count) { Fim("ok"); return; }
    var a = lista[i]; var j = Object.FindFirstObjectByType<PipaVerse.Jogador>(); if (j == null) { Fim("sem Jogador"); return; }
    Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false; ManterHudFora();   // tira o cartão "Clique para jogar" (em 25/11 11:28 ele tapou o foco no meio do quadro)
    if (etapa == 0 && i == 0 && (Carregando() || t < 15.0)) return;   // 1º teleporte só depois da tela de carregamento sumir + 15 s (critério do P01)
    if (etapa == 0) { reteleporte = false;   // lado: perpendicular ao cabo (ramal: perpendicular à reta poste→foco); o jogador vai para o chão desse lado
      var dc = a.outra != Vector3.zero ? a.outra - a.foco : a.foco - a.pe; dc.y = 0; dc.Normalize(); if (dc == Vector3.zero) dc = Vector3.forward;
      lado = Vector3.Cross(Vector3.up, dc).normalized;
      var sk = j.GetComponent<PipaVerse.Skate>(); if (sk != null && sk.Ativo) sk.Desmontar();
      var pd = j.GetComponent<PipaVerse.Pedalar>(); if (pd != null && pd.Ativo) pd.Desmontar();
      j.Teleportar(a.pe + lado * 4f + Vector3.up * 1.0f); etapa = 1; tEtapa = t;
    } else if (etapa == 1) {   // espera o poste e o cabo-alvo carregarem (mín. 10 s, máx. 150 s)
      Dlg(); if (Carregando()) { tEtapa = t; return; }   // espera a tela "Carregando Reelo City" sumir (conta só a partir daí)
      bool chao = Physics.Raycast(j.transform.position + Vector3.up * 1.5f, Vector3.down, 6f, ~0, QueryTriggerInteraction.Ignore);
      bool ok = Poste(a) != null && Cabo(a) != null && chao;
      if (!ok && !reteleporte && t - tEtapa > 15.0) { reteleporte = true; j.Teleportar(a.pe + lado * 4f + Vector3.up * 1.0f); log.AppendLine($"{a.rotulo}: alvo ausente em 30 s — teleporte de novo"); }
      if ((ok && t - tEtapa > 5.0) || t - tEtapa > 30.0) {   // 25/11 15:07: teleporte às vezes volta vazio; 60 s sem alvo = aborta (o roteiro reabre e tenta 1 vez)
        log.AppendLine($"{a.rotulo}: chão sob o jogador {chao} | alvo {(ok ? "CARREGADO" : "NÃO CARREGADO em 30 s (com 2º teleporte aos 15 s)")} após {t - tEtapa:F0} s | poste {a.poste} {(Poste(a) ? Poste(a).position.ToString("F2") : "-")} | cabo {a.cabo} {(Cabo(a) ? "achado" : "-")} | censo: ponta a {a.dCenso:F2} cm do isolador");
        if (!ok) { if (a.rotulo == "rua" && reserva != null) { lista.Insert(i + 1, reserva); reserva = null; } i++; etapa = 0; return; }
        // câmera de perto: 8 direções × 2 distâncias, 2 m ABAIXO do isolador (de baixo para cima); aceita só "nada na frente" E "céu atrás"
        var pt = Poste(a); camPerto = Vector3.zero; obsPerto = ""; string melhorObs = null; Vector3 melhor = Vector3.zero;
        // 26/11 04:05: DE LADO, na altura da cruzeta (25 cm abaixo do isolador), 3,5–4,5 m; só vale se o POSTE também entra no quadro
        // (ângulo entre a visada e o meio do poste < 70% do meio-campo de visão) — a LN_025 de 03:58 saiu sem o poste
        var fovV = Camera.main ? Camera.main.fieldOfView : 60f; var meioPoste = new Vector3(a.pe.x, a.foco.y - 0.6f, a.pe.z);   // 26/11 04:45: o poste NA ALTURA DA CRUZETA (o meio do poste, 3 m abaixo, reprovava todas as posições)
        foreach (var h in new[] { 3.5f, 4.0f, 4.5f }) for (int k = 0; k < 16 && camPerto == Vector3.zero; k++) {
          var dir = Quaternion.Euler(0, k * 22.5f, 0) * lado; var c = a.foco + dir * h + Vector3.down * 0.25f;
          if (c.y < a.pe.y + 0.6f) continue;
          var vis = (a.foco - c).normalized; float ang = Vector3.Angle(vis, (meioPoste - c).normalized);
          if (ang > fovV * 0.5f * 0.7f) continue;   // o poste fica fora do quadro
          var ob = NaFrente(c, a.foco, pt); var ceu = Ceu(c, a.foco, pt);
          if (ob == "nada" && ceu == "céu") { camPerto = c; obsPerto = $"nada; atrás: céu; poste a {ang:F0}° do centro"; }
          else if (ob == "nada" && melhor == Vector3.zero) { melhor = c; melhorObs = $"nada; atrás: {ceu}; poste a {ang:F0}° do centro"; } }
        if (camPerto == Vector3.zero) { camPerto = melhor != Vector3.zero ? melhor : a.foco + lado * 4f + Vector3.down * 0.25f;   // reserva também DE LADO
          obsPerto = melhorObs ?? NaFrente(camPerto, a.foco, pt); }
        etapa = 2; tEtapa = t;
      }
    } else if (etapa == 2) {   // perto: rig parado, câmera no lugar escolhido
      var cam = Camera.main; focoAtual = a.foco;
      if (!fixar) { fixar = true; RenderPipelineManager.beginCameraRendering -= AntesDeDesenhar; RenderPipelineManager.beginCameraRendering += AntesDeDesenhar; }
      cam.transform.position = camPerto; cam.transform.rotation = Quaternion.LookRotation(a.foco - camPerto, Vector3.up);
      if (t - tEtapa > 1.0 && (CartaoAtivo() || Carregando() || DialogoAberto())) { Dlg(); if (t - tEtapa > 11.0) { log.AppendLine($"  {a.poste}_perto: cartão 'Clique para jogar' ATIVO por 10 s — foto NÃO salva"); etapa = 3; tEtapa = t; } return; }
      if (t - tEtapa > 1.0) EsconderHud();
      if (t - tEtapa > 1.3) { Shader.SetGlobalFloat("_FioDesligado", 1f); etapa = 20; tEtapa = t; }
    } else if (etapa == 20 || etapa == 21 || etapa == 22) {   // chave: desligado, espera o PNG, ligado
      var cam = Camera.main; focoAtual = a.foco;
      if (etapa == 20 && t - tEtapa > 0.4) { pngEsperado = $"{FOTOS}{ARG}_{a.poste}_perto_desl.png"; ScreenCapture.CaptureScreenshot(pngEsperado); etapa = 21; tEtapa = t; }
      else if (etapa == 21 && t - tEtapa > 0.5 && System.IO.File.Exists(pngEsperado)) { Shader.SetGlobalFloat("_FioDesligado", 0f); etapa = 22; tEtapa = t; }
      else if (etapa == 22 && t - tEtapa > 0.4) { pngEsperado = $"{FOTOS}{ARG}_{a.poste}_perto_lig.png"; ScreenCapture.CaptureScreenshot(pngEsperado);
        log.AppendLine($"  foto {ARG}_{a.poste}_perto (_desl e _lig): câmera {camPerto:F2}, {Vector3.Distance(camPerto, a.foco):F1} m do foco | {Tela(cam, a.foco)} | na frente: {obsPerto}"); etapa = 3; tEtapa = t; }
    } else if (etapa == 3) {   // mantém a câmera 0,5 s (a captura sai no fim do quadro) e devolve a câmera ao jogo
      if (t - tEtapa > 0.5 && DevolverHudSePronto()) { Soltar(); etapa = 6; tEtapa = t; }   // HUD volta só com o PNG no disco
    } else if (etapa == 6) {   // vista do jogador: ponto no chão (8 direções, 4,5 m) em que a câmera do jogo (3,5 m atrás) não tem nada na frente do isolador
      var pt = Poste(a); jogDest = Vector3.zero; string esc = "nenhum ponto livre (usa o lado da foto de perto)";
      for (int k = 0; k < 8 && jogDest == Vector3.zero; k++) {
        var dir = Quaternion.Euler(0, k * 45f, 0) * lado; var p0 = a.pe + dir * 4.5f;
        if (!Physics.Raycast(new Vector3(p0.x, a.pe.y + 6f, p0.z), Vector3.down, out var hit, 12f, ~0, QueryTriggerInteraction.Ignore)) continue;
        if (Mathf.Abs(hit.point.y - a.pe.y) > 1.5f) continue;   // telhado/laje: fora
        var camEst = hit.point + dir * 3.5f + Vector3.up * 1.3f;
        if (NaFrente(camEst, a.foco, pt) == "nada" && NaFrente(camEst, hit.point + Vector3.up * 1.2f, pt) == "nada") { jogDest = hit.point; esc = $"direção {k * 45}°, chão {hit.collider.name}"; } }
      if (jogDest == Vector3.zero) jogDest = a.pe + lado * 4f;
      j.Teleportar(jogDest + Vector3.up * 0.5f); log.AppendLine($"  {a.poste}_jogador: ponto escolhido {jogDest:F2} ({esc})"); etapa = 7; tEtapa = t;
    } else if (etapa == 7) {   // só segue com o teleporte terminado (jogador a < 1 m do ponto, parado 3 s)
      var dxz = new Vector2(j.transform.position.x - jogDest.x, j.transform.position.z - jogDest.z).magnitude;
      if ((dxz < 1f && t - tEtapa > 3.0) || t - tEtapa > 12.0) { log.AppendLine($"  {a.poste}_jogador: teleporte {(dxz < 1f ? "terminou" : "NÃO terminou")} ({dxz:F2} m do ponto, {t - tEtapa:F0} s)"); etapa = 4; tEtapa = t; }
    } else if (etapa == 4 || (etapa >= 40 && etapa <= 46)) {   // jogador: câmera do jogo, de baixo, olhando o poste (40–43: chave e fps)
      var olhar = a.pe - j.transform.position; olhar.y = 0; olhar.Normalize(); j.facing = PipaVerse.Tri.YawDe(olhar);
      var rig = Rig(); if (rig != null) { rig.yaw = Mathf.Atan2(olhar.x, -olhar.z); rig.pitch = 0.6f; rig.distancia = 3.5f; }
      if (etapa >= 40) { Jogador40(a, t); return; }
      if (t - tEtapa > 4.0 && CartaoAtivo()) { if (t - tEtapa > 14.0) { log.AppendLine($"  {a.poste}_jogador: cartão ATIVO por 10 s — foto NÃO salva"); etapa = 5; tEtapa = t; } return; }
      if (t - tEtapa > 3.7) EsconderHud();
      if (t - tEtapa > 4.0) { Shader.SetGlobalFloat("_FioDesligado", 1f); etapa = 40; tEtapa = t; }
    } else if (etapa == 5 && t - tEtapa > 1.5 && DevolverHudSePronto()) { i++; etapa = 0; }
  }
  // 40: foto desligado | 41: espera PNG, liga | 42: foto ligado | 43: fps, 6 janelas alternadas (desl, lig, desl, lig, desl, lig)
  static int jan, fIni; static float rIni; static bool medindo; static List<float> fpsDesl = new List<float>(), fpsLig = new List<float>();
  static void Jogador40(Alvo a, double t) {
    var cam = Camera.main;
    if (etapa == 40 && t - tEtapa > 0.4) { pngEsperado = $"{FOTOS}{ARG}_{a.poste}_jogador_desl.png"; ScreenCapture.CaptureScreenshot(pngEsperado, 2); etapa = 41; tEtapa = t; }
    else if (etapa == 41 && t - tEtapa > 0.5 && System.IO.File.Exists(pngEsperado)) { Shader.SetGlobalFloat("_FioDesligado", 0f); etapa = 42; tEtapa = t; }
    else if (etapa == 42 && t - tEtapa > 0.4) { pngEsperado = $"{FOTOS}{ARG}_{a.poste}_jogador_lig.png"; ScreenCapture.CaptureScreenshot(pngEsperado, 2);
      var j = Object.FindFirstObjectByType<PipaVerse.Jogador>();
      log.AppendLine($"  foto {ARG}_{a.poste}_jogador (_desl e _lig): jogador {j.transform.position:F2}, câmera {cam.transform.position:F2}, {Vector3.Distance(cam.transform.position, a.foco):F1} m do foco | {Tela(cam, a.foco)} | na frente: {NaFrente(cam.transform.position, a.foco, Poste(a))}");
      etapa = 44; tEtapa = t; }
    else if (etapa == 44 && t - tEtapa > 0.5 && System.IO.File.Exists(pngEsperado)) { Shader.SetGlobalFloat("_FioDebug", 1f); etapa = 45; tEtapa = t; }
    else if (etapa == 45 && t - tEtapa > 0.4) { pngEsperado = $"{FOTOS}{ARG}_{a.poste}_jogador_debug.png"; ScreenCapture.CaptureScreenshot(pngEsperado, 2); etapa = 46; tEtapa = t; }
    else if (etapa == 46 && t - tEtapa > 0.5 && System.IO.File.Exists(pngEsperado)) { Shader.SetGlobalFloat("_FioDebug", 0f);
      var pm = cam.projectionMatrix; log.AppendLine($"  diagnóstico {a.poste}: foto _debug (fio VERMELHO = P._m11 < 0; VERDE = acréscimo > 0) | P[1,1] câmera {pm[1, 1]:F3}, GPU p/ textura {GL.GetGPUProjectionMatrix(pm, true)[1, 1]:F3}, GPU p/ tela {GL.GetGPUProjectionMatrix(pm, false)[1, 1]:F3} | {SystemInfo.graphicsDeviceType}, UV no topo {SystemInfo.graphicsUVStartsAtTop} | tela {Screen.width}×{Screen.height}");
      etapa = 43; tEtapa = t; jan = 0; medindo = false; fpsDesl.Clear(); fpsLig.Clear(); }
    else if (etapa == 43) {
      if (!medindo && t - tEtapa > 1.0) { Shader.SetGlobalFloat("_FioDesligado", jan % 2 == 0 ? 1f : 0f); medindo = true; tEtapa = t; fIni = -1; }
      else if (medindo && fIni < 0 && t - tEtapa > 0.5) { fIni = Time.frameCount; rIni = Time.realtimeSinceStartup; }
      else if (medindo && fIni >= 0 && Time.realtimeSinceStartup - rIni >= 1.0f) {
        float fps = (Time.frameCount - fIni) / (Time.realtimeSinceStartup - rIni); (jan % 2 == 0 ? fpsDesl : fpsLig).Add(fps);
        jan++; medindo = false; tEtapa = t;
        if (jan >= 6) { Shader.SetGlobalFloat("_FioDesligado", 0f);
          float Med(List<float> l) { var o = l.OrderBy(x => x).ToList(); return o[o.Count / 2]; }
          log.AppendLine($"  fps {a.poste} (vista do jogador, 3 janelas de 1,0 s cada): desligado mediana {Med(fpsDesl):F1} ({string.Join(", ", fpsDesl.Select(x => x.ToString("F1")))}) | ligado mediana {Med(fpsLig):F1} ({string.Join(", ", fpsLig.Select(x => x.ToString("F1")))})");
          etapa = 5; tEtapa = t; } } }
  }
  static bool CartaoAtivo() { foreach (var t in Object.FindObjectsByType<RectTransform>(FindObjectsSortMode.None)) if (t.name == "start" && t.Find("card") != null && t.gameObject.activeInHierarchy) return true; return false; }
  static List<Canvas> escondidos = new List<Canvas>(); static string pngEsperado = null; static bool hudFora;
  // 25/11 15:20: desligar uma vez não basta (o jogo religa a HUD a cada quadro — ficou nas fotos da Vila). Agora: a cada quadro, todo Canvas
  // raiz (HUD de HudUI.cs:55, BaloesDeFala de BalaoCartoon.cs:93, dialogo de Dialogo.cs:84 dentro da HUD, etiquetas) desligado e com
  // CanvasGroup alfa 0; volta só com o PNG no disco.
  static void EsconderHud() { hudFora = true; ManterHudFora(); }
  static bool hudFalhou; static int erros;
  // 25/11 16:25: try/catch — na 1ª exceção desiste de esconder a HUD e a foto sai COM HUD (foto com HUD é melhor que nenhuma; nada de laço)
  static void ManterHudFora() {
    if (!hudFora || hudFalhou) return;
    try {
      foreach (var cv in Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None)) {
        if (cv == null || !cv.isRootCanvas) continue; if (!escondidos.Contains(cv)) escondidos.Add(cv);
        cv.enabled = false;
        var cg = cv.GetComponent<CanvasGroup>(); if (cg == null) cg = cv.gameObject.AddComponent<CanvasGroup>(); if (cg != null) cg.alpha = 0f; }
    } catch (System.Exception e) {
      hudFalhou = true; log.AppendLine($"  esconder HUD falhou ({e.GetType().Name}: {e.Message}) — fotos seguem COM HUD");
      foreach (var cv in escondidos) if (cv != null) { cv.enabled = true; var g = cv.GetComponent<CanvasGroup>(); if (g != null) g.alpha = 1f; }
    } }
  static bool DevolverHudSePronto() {
    if (pngEsperado != null && !System.IO.File.Exists(pngEsperado)) { ManterHudFora(); return false; }
    hudFora = false; foreach (var cv in escondidos) if (cv != null) { cv.enabled = true; var g = cv.GetComponent<CanvasGroup>(); if (g != null) g.alpha = 1f; }
    escondidos.Clear(); pngEsperado = null; return true; }
  static void Soltar() { fixar = false; RenderPipelineManager.beginCameraRendering -= AntesDeDesenhar; }
  static void Dlg() {
    var jogo = Object.FindFirstObjectByType<PipaVerse.Jogo>(); if (jogo == null) return;
    var f = typeof(PipaVerse.Jogo).GetField("dialogo", BF); var d = f?.GetValue(jogo) as PipaVerse.Demo.Dialogo; if (d != null && d.Ativo) d.Cancelar(); }
  static void Fim(string porque) {
    Shader.SetGlobalFloat("_FioDesligado", 0f); Shader.SetGlobalFloat("_FioDebug", 0f); EditorApplication.update -= Tick; pngEsperado = null; DevolverHudSePronto(); Soltar(); log.AppendLine("fim: " + porque);
    System.IO.File.WriteAllText(LOG + ARG + (CEL != "" ? "_" + CEL : "") + "_fotos_log.txt", log.ToString().Replace("\r", ""), new System.Text.UTF8Encoding(false));
  }
}
