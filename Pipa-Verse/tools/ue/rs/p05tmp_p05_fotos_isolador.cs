// 25/11/2026 (P05, prova cabo × isolador no Play por setores). ARG = "prefixo" (todos) ou "prefixo|celula" (só os da célula).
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
  const string ARG0 = "isolador2"; static string ARG => ARG0.Split('|')[0]; static string CEL => ARG0.Contains("|") ? ARG0.Split('|')[1] : "";
  const string FOTOS = "D:/Pipa Verse/Pipa-Verse/production/qa/evidence/pedidos_2026-11-23/p05_postes_fios/";
  const string LOG = "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-23/p05_postes_fios/medidas/";
  class Alvo { public string rotulo, poste, cabo; public Vector3 pe, foco, outra; public float dCenso; }
  static Alvo reserva; static List<Alvo> lista; static int i, etapa; static double t0, tEtapa; static Vector3 lado, camPerto; static string obsPerto = ""; static Vector3 focoAtual; static bool fixar;
  static void AntesDeDesenhar(ScriptableRenderContext ctx, Camera c) {
    if (!fixar || c != Camera.main) return; c.transform.position = camPerto; c.transform.rotation = Quaternion.LookRotation(focoAtual - camPerto, Vector3.up); }
  static System.Text.StringBuilder log = new System.Text.StringBuilder();
  static readonly BindingFlags BF = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance;
  static Alvo A(string r, string p, string c, Vector3 pe, Vector3 foco, Vector3 outra, float d) => new Alvo { rotulo = r, poste = p, cabo = c, pe = pe, foco = foco, outra = outra, dCenso = d };

  public static string Run() {
    if (!EditorApplication.isPlaying) return "ERRO: fora do Play";
    System.IO.Directory.CreateDirectory(FOTOS); System.IO.Directory.CreateDirectory(LOG);
    lista = new List<Alvo> {   // Praça do Vento/Campão (setor mais leve); 1º o do meio (13_2), onde o teleporte entra
      A("rua", "Poste_RE_0654", "Fios_RE_0653_0654", new Vector3(682.23f, 0.15f, 135.90f), new Vector3(682.107f, 9.405f, 135.90f), new Vector3(716.047f, 9.405f, 135.90f), 0.01f),
      A("praca", "Poste_RE_0653", "Fios_RE_0652_0653", new Vector3(716.17f, 0.15f, 135.90f), new Vector3(716.047f, 9.405f, 135.90f), new Vector3(750.141f, 9.405f, 135.459f), 0.01f),
      A("ramal", "Poste_RE_0655", "Ramal_RE_0487.007_1", new Vector3(648.29f, 0.15f, 135.90f), new Vector3(648.449f, 7.55f, 135.898f), new Vector3(657.07f, 3.35f, 136.70f), 0.04f),
    };
    reserva = A("rua_reserva", "Poste_RE_0652", "Fios_RE_0651_0652", new Vector3(750.11f, 0.15f, 135.90f), new Vector3(749.849f, 9.405f, 136.257f), new Vector3(783.927f, 9.405f, 135.9f), 0.01f);   // só se o 0654 não carregar
    if (CEL != "") lista = lista.Where(x => $"{Mathf.FloorToInt(x.pe.x / 50f)}_{Mathf.FloorToInt(x.pe.z / 50f)}" == CEL).ToList();
    i = 0; etapa = 0; log.Clear(); log.AppendLine("P05 fotos isolador " + ARG0 + " " + System.DateTime.Now + " | pipeline: " + (GraphicsSettings.currentRenderPipeline ? GraphicsSettings.currentRenderPipeline.name : "NENHUM (a câmera de perto não seria aplicada)"));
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
  static string Tela(Camera c, Vector3 foco) {
    var v = c.WorldToViewportPoint(foco); bool dentro = v.z > 0 && v.x > 0.05f && v.x < 0.95f && v.y > 0.05f && v.y < 0.95f;
    return $"foco na tela ({v.x:F2}, {v.y:F2}) {(dentro ? "DENTRO do quadro" : "FORA do quadro")}, a {v.z:F1} m";
  }
  static void Tick() {
    if (!EditorApplication.isPlaying) { Fim("saiu do Play"); return; }
    double t = EditorApplication.timeSinceStartup - t0;
    if (i >= lista.Count) { Fim("ok"); return; }
    var a = lista[i]; var j = Object.FindFirstObjectByType<PipaVerse.Jogador>(); if (j == null) { Fim("sem Jogador"); return; }
    Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false;   // tira o cartão "Clique para jogar" (em 25/11 11:28 ele tapou o foco no meio do quadro)
    if (etapa == 0) {   // lado: perpendicular ao cabo (ramal: perpendicular à reta poste→foco); o jogador vai para o chão desse lado
      var dc = a.outra != Vector3.zero ? a.outra - a.foco : a.foco - a.pe; dc.y = 0; dc.Normalize(); if (dc == Vector3.zero) dc = Vector3.forward;
      lado = Vector3.Cross(Vector3.up, dc).normalized;
      var sk = j.GetComponent<PipaVerse.Skate>(); if (sk != null && sk.Ativo) sk.Desmontar();
      var pd = j.GetComponent<PipaVerse.Pedalar>(); if (pd != null && pd.Ativo) pd.Desmontar();
      j.Teleportar(a.pe + lado * 4f + Vector3.up * 1.0f); etapa = 1; tEtapa = t;
    } else if (etapa == 1) {   // espera o poste e o cabo-alvo carregarem (mín. 10 s, máx. 150 s)
      Dlg(); bool ok = Poste(a) != null && Cabo(a) != null;
      if ((ok && t - tEtapa > 10.0) || t - tEtapa > 150.0) {
        log.AppendLine($"{a.rotulo}: alvo {(ok ? "CARREGADO" : "NÃO CARREGADO em 150 s")} após {t - tEtapa:F0} s | poste {a.poste} {(Poste(a) ? Poste(a).position.ToString("F2") : "-")} | cabo {a.cabo} {(Cabo(a) ? "achado" : "-")} | censo: ponta a {a.dCenso:F2} cm do isolador");
        if (!ok) { if (a.rotulo == "rua" && reserva != null) { lista.Insert(i + 1, reserva); reserva = null; } i++; etapa = 0; return; }
        // lado da câmera de perto sem nada na frente (tenta os dois lados e 3 distâncias)
        var pt = Poste(a); camPerto = Vector3.zero; obsPerto = "";
        foreach (var s in new[] { 1f, -1f }) foreach (var dist in new[] { 4f, 3.2f, 5.5f }) {
          var c = a.foco + lado * s * dist + Vector3.down * 1.2f; var ob = NaFrente(c, a.foco, pt);
          if (ob == "nada") { camPerto = c; obsPerto = ob; break; } if (camPerto == Vector3.zero && s == -1f && dist == 5.5f) { camPerto = a.foco + lado * 4f + Vector3.down * 1.2f; obsPerto = ob; } }
        if (camPerto == Vector3.zero) { camPerto = a.foco + lado * 4f + Vector3.down * 1.2f; obsPerto = NaFrente(camPerto, a.foco, pt); }
        etapa = 2; tEtapa = t;
      }
    } else if (etapa == 2) {   // perto: rig parado, câmera no lugar escolhido
      var cam = Camera.main; focoAtual = a.foco;
      if (!fixar) { fixar = true; RenderPipelineManager.beginCameraRendering -= AntesDeDesenhar; RenderPipelineManager.beginCameraRendering += AntesDeDesenhar; }
      cam.transform.position = camPerto; cam.transform.rotation = Quaternion.LookRotation(a.foco - camPerto, Vector3.up);
      if (t - tEtapa > 1.0 && CartaoAtivo()) { if (t - tEtapa > 11.0) { log.AppendLine($"  {a.poste}_perto: cartão 'Clique para jogar' ATIVO por 10 s — foto NÃO salva"); etapa = 3; tEtapa = t; } return; }
      if (t - tEtapa > 1.0) { ScreenCapture.CaptureScreenshot($"{FOTOS}{ARG}_{a.poste}_perto.png");
        log.AppendLine($"  foto {ARG}_{a.poste}_perto: câmera {camPerto:F2}, {Vector3.Distance(camPerto, a.foco):F1} m do foco | {Tela(cam, a.foco)} | na frente: {obsPerto}"); etapa = 3; tEtapa = t; }
    } else if (etapa == 3) {   // mantém a câmera 0,5 s (a captura sai no fim do quadro) e devolve a câmera ao jogo
      if (t - tEtapa > 0.5) { Soltar(); etapa = 4; tEtapa = t; }
    } else if (etapa == 4) {   // jogador: câmera do jogo, de baixo, olhando o poste
      var olhar = a.pe - j.transform.position; olhar.y = 0; olhar.Normalize(); j.facing = PipaVerse.Tri.YawDe(olhar);
      var rig = Rig(); if (rig != null) { rig.yaw = Mathf.Atan2(olhar.x, -olhar.z); rig.pitch = 0.6f; rig.distancia = 3.5f; }
      if (t - tEtapa > 4.0 && CartaoAtivo()) { if (t - tEtapa > 14.0) { log.AppendLine($"  {a.poste}_jogador: cartão ATIVO por 10 s — foto NÃO salva"); etapa = 5; tEtapa = t; } return; }
      if (t - tEtapa > 4.0) { ScreenCapture.CaptureScreenshot($"{FOTOS}{ARG}_{a.poste}_jogador.png"); var cam = Camera.main;
        log.AppendLine($"  foto {ARG}_{a.poste}_jogador: jogador {j.transform.position:F2}, câmera {cam.transform.position:F2}, {Vector3.Distance(cam.transform.position, a.foco):F1} m do foco | {Tela(cam, a.foco)} | na frente: {NaFrente(cam.transform.position, a.foco, Poste(a))}");
        etapa = 5; tEtapa = t; }
    } else if (etapa == 5 && t - tEtapa > 1.5) { i++; etapa = 0; }
  }
  static bool CartaoAtivo() { foreach (var t in Object.FindObjectsByType<RectTransform>(FindObjectsSortMode.None)) if (t.name == "start" && t.Find("card") != null && t.gameObject.activeInHierarchy) return true; return false; }
  static void Soltar() { fixar = false; RenderPipelineManager.beginCameraRendering -= AntesDeDesenhar; }
  static void Dlg() {
    var jogo = Object.FindFirstObjectByType<PipaVerse.Jogo>(); if (jogo == null) return;
    var f = typeof(PipaVerse.Jogo).GetField("dialogo", BF); var d = f?.GetValue(jogo) as PipaVerse.Demo.Dialogo; if (d != null && d.Ativo) d.Cancelar(); }
  static void Fim(string porque) {
    EditorApplication.update -= Tick; Soltar(); log.AppendLine("fim: " + porque);
    System.IO.File.WriteAllText(LOG + ARG + (CEL != "" ? "_" + CEL : "") + "_fotos_log.txt", log.ToString().Replace("\r", ""), new System.Text.UTF8Encoding(false));
  }
}
