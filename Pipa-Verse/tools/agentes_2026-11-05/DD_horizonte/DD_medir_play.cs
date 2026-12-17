// agente DD (horizonte) 05/11/2026 — EM PLAY, editor PRINCIPAL. Para cada vista: põe o jogador no ponto, vira a câmera do jogo,
// e mede (UnityStats, 60 quadros) em 3 configurações: ANTES (como a cena está), HORIZONTE (Horizonte.cs do perfil atual: corte
// distante + névoa casada + corte por tamanho da GPU + oclusão da GPU) e HORIZONTE sem a oclusão da GPU (para separar o ganho dela).
// Na config ANTES também varre o corte distante (100/200/300/450/650/original) para mostrar quanto custa cada faixa de distância,
// e conta luzes/moradores por faixa. Fotos com ScreenCapture (sem câmera nova). Saída: production/qa/evidence/horizonte-2026-11-05/.
// Arquivo DD_modo.txt na saída (opcional): 1ª linha = prefixo, 2ª = "so_antes" | "aplicado" (código novo já compilado: compara
// Horizonte.Ligado=false × true).
using System.Collections.Generic; using System.Globalization; using System.IO; using System.Linq; using System.Reflection; using System.Text;
using UnityEditor; using UnityEngine; using UnityEngine.Rendering.Universal;
public static class Script {
  const string Saida = "D:/Pipa Verse/Pipa-Verse/production/qa/evidence/horizonte-2026-11-05/";
  static string PREFIXO = "editor_";
  struct Vista { public string nome; public Vector3 pe; public float yaw, pitch, dist; }
  static List<Vista> vistas; static int iv, cfg, fase, ic, sub, espera; static double t0; static int quadros;
  static double sB, sD, sS, sT, sR, sF; static StringBuilder sb, sbc; static Camera cam;
  static readonly float[] CORTES = { 100, 200, 300, 450, 650 };
  // estado original
  static float far0, fogI0, fogF0, small0; static bool occ0; static float[] lcd0; static object vpa; static FieldInfo fCorteBase;
  static UniversalRenderPipelineAsset urp; static readonly CultureInfo BR = CultureInfo.GetCultureInfo("pt-BR");
  static readonly string[] NOMES = { "ANTES", "HORIZONTE", "HORIZONTE_sem_oclusao_GPU" };

  public static string Run() {
    if (!Application.isPlaying) return "ERRO: precisa estar em Play";
    Directory.CreateDirectory(Saida);
    var arq = Saida + "DD_modo.txt"; if (File.Exists(arq)) { var ls = File.ReadAllLines(arq); PREFIXO = ls[0].Trim(); if (ls.Length > 1 && int.TryParse(ls[1].Trim(), out int nv)) PipaVerse.Mundo.Horizonte.Aplicar(nv); }
    cam = Camera.main; urp = UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
    far0 = cam.farClipPlane; fogI0 = RenderSettings.fogStartDistance; fogF0 = RenderSettings.fogEndDistance;
    occ0 = urp.gpuResidentDrawerEnableOcclusionCullingInCameras; small0 = urp.smallMeshScreenPercentage; lcd0 = (float[])cam.layerCullDistances.Clone();
    vpa = cam.GetComponent("VisaoPorAltura"); fCorteBase = vpa?.GetType().GetField("corteBase", BindingFlags.NonPublic | BindingFlags.Instance);
    if (fCorteBase != null) far0 = (float)fCorteBase.GetValue(vpa);
    vistas = new List<Vista>();
    float Chao(float x, float z) => Physics.Raycast(new Vector3(x, 400, z), Vector3.down, out var h, 800, PipaVerse.Tri.MascaraCenario, QueryTriggerInteraction.Ignore) ? h.point.y : 0f;
    float Yaw(Vector3 de, Vector3 para) { var d = para - de; return Mathf.Atan2(d.x, -d.z); }
    var centro = new Vector3(371, 20, 371);
    var rua = new Vector3(4, 0, 62); rua.y = Chao(rua.x, rua.z);
    vistas.Add(new Vista { nome = "rua_vila_para_centro", pe = rua, yaw = Yaw(rua, centro), pitch = 0.05f, dist = 5.5f });
    Vector3 morro = Vector3.zero; float my = -1e9f;
    for (float x = -200; x <= 1000; x += 8) for (float z = -250; z <= 540; z += 8)
      if (Physics.Raycast(new Vector3(x, 400, z), Vector3.down, out var h, 800, PipaVerse.Tri.MascaraCenario, QueryTriggerInteraction.Ignore)) { var n = h.collider.name.ToLower(); if ((n.Contains("morro") || n.Contains("terreno") || n.Contains("colina") || n.Contains("chao")) && h.point.y > my) { my = h.point.y; morro = h.point; } }
    var praca = new Vector3(771, 0, 125); praca.y = Chao(praca.x, praca.z);   // (o "morro" caía dentro de uma árvore: troquei pela Praça)
    vistas.Add(new Vista { nome = "praca_para_centro", pe = praca, yaw = Yaw(praca, centro), pitch = 0.05f, dist = 5.5f });
    Vector3 alto = Vector3.zero; float ay = -1e9f;
    for (float x = 200; x <= 450; x += 6) for (float z = 200; z <= 560; z += 6) { float y = Chao(x, z); if (y > ay && y < 150) { ay = y; alto = new Vector3(x, y, z); } }
    vistas.Add(new Vista { nome = "alto_centro_para_vila", pe = alto, yaw = Yaw(alto, new Vector3(0, 0, 0)), pitch = -0.3f, dist = 9f });
    var lage = new Vector3(-80, 0, 280); lage.y = Chao(lage.x, lage.z);
    vistas.Add(new Vista { nome = "laje_nova_para_vila", pe = lage, yaw = Yaw(lage, new Vector3(0, 0, 0)), pitch = 0.02f, dist = 5.5f });
    sb = new StringBuilder(); sbc = new StringBuilder();
    int q = QualitySettings.GetQualityLevel();
    sb.AppendLine($"medição em Play, editor PRINCIPAL, {System.DateTime.Now:dd/MM HH:mm}; tela {Screen.width}x{Screen.height}; qualidade {QualitySettings.names[q]} (nível Unity {q}); lodBias {QualitySettings.lodBias}; hora do jogo {PipaVerse.CicloDiaNoite.Hora:F1}; GRD {urp.gpuResidentDrawerMode}; corte distante original {far0} m; névoa {fogI0:F0}–{fogF0:F0} m; oclusão GPU {occ0}; smallMesh {small0}%; layerCull14 {lcd0[14]}; Horizonte nível {PipaVerse.Mundo.Horizonte.Nivel} corte {PipaVerse.Mundo.Horizonte.Corte} tela mínima {PipaVerse.Mundo.Horizonte.TelaMinima}%");
    sb.AppendLine("vista | config | batches | draw calls | setpass | triângulos mil | render ms | quadro ms | corte m | névoa m");
    sbc.AppendLine("custo por faixa (config ANTES, corte distante variado; mesmo enquadramento): vista | corte m | batches | setpass | triângulos mil | render ms");
    iv = 0; cfg = 0; fase = 0; ic = 0; sub = 0; t0 = EditorApplication.timeSinceStartup;
    EditorApplication.update -= Tick; EditorApplication.update += Tick;
    return $"medindo {vistas.Count} vistas × {NOMES.Length} configs; morro {morro}; alto {alto}; corte {far0}; névoa {fogI0}-{fogF0}";
  }

  static void Corte(float m) { if (fCorteBase != null) fCorteBase.SetValue(vpa, m); cam.farClipPlane = m; }
  static void Config(int c) {
    // ANTES = Horizonte desligado + os valores do asset de antes (oclusão GPU desligada, tamanho mínimo 0): VisaoPorAltura volta ao
    // corte da cena (corteBase = 1 200 m), ClimaHorario volta à névoa da cena, DistanciaDeCorte às distâncias antigas.
    var dc = cam.GetComponent<PipaVerse.DistanciaDeCorte>();
    if (c == 0) {
      PipaVerse.Mundo.Horizonte.Ligado = false;
      urp.gpuResidentDrawerEnableOcclusionCullingInCameras = false; urp.smallMeshScreenPercentage = 0f;
      if (dc != null) dc.Aplicar();
      return;
    }
    PipaVerse.Mundo.Horizonte.Ligado = true; PipaVerse.Mundo.Horizonte.Aplicar(PipaVerse.Mundo.Horizonte.Nivel);
    if (c == 2) urp.gpuResidentDrawerEnableOcclusionCullingInCameras = false;
  }
  static void Pose(Vista v) {
    var j = PipaVerse.Jogador.Atual; var jogo = Object.FindFirstObjectByType<PipaVerse.Jogo>();
    var rig = jogo.GetType().GetField("rig", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(jogo) as PipaVerse.CameraRig;
    j.Teleportar(v.pe + Vector3.up * 0.05f);
    rig.distancia = v.dist; rig.pitch = v.pitch; rig.yaw = v.yaw; rig.primeiraPessoa = false;
  }
  static void Zerar() { quadros = 0; sB = sD = sS = sT = sR = sF = 0; }
  static void Somar() { sB += UnityStats.batches; sD += UnityStats.drawCalls; sS += UnityStats.setPassCalls; sT += UnityStats.triangles; sR += UnityStats.renderTime * 1000.0; sF += UnityStats.frameTime * 1000.0; quadros++; }
  static string Contagem(Vista v) {
    // luzes e moradores por faixa de distância da câmera, dentro do frustum com o corte original
    float f = cam.farClipPlane; cam.farClipPlane = far0; var pl = GeometryUtility.CalculateFrustumPlanes(cam); cam.farClipPlane = f;
    var p = cam.transform.position; float[] fx = { 50, 100, 200, 300, 450, 650, 99999 };
    var luz = new int[fx.Length]; var luzS = new int[fx.Length]; var mor = new int[fx.Length]; var todos = new int[fx.Length];
    foreach (var l in Object.FindObjectsByType<Light>(FindObjectsSortMode.None)) {
      if (!l.isActiveAndEnabled || l.type == LightType.Directional) continue;
      var b = new Bounds(l.transform.position, Vector3.one * l.range * 2f); if (!GeometryUtility.TestPlanesAABB(pl, b)) continue;
      float d = Vector3.Distance(p, l.transform.position); int i = System.Array.FindIndex(fx, x => d < x); luz[i]++; if (l.shadows != LightShadows.None) luzS[i]++;
    }
    foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None)) {
      if (!r.enabled || !r.gameObject.activeInHierarchy || !GeometryUtility.TestPlanesAABB(pl, r.bounds)) continue;
      float d = Mathf.Sqrt(r.bounds.SqrDistance(p)); int i = System.Array.FindIndex(fx, x => d < x); todos[i]++;
      if (r.gameObject.layer == PipaVerse.Tri.CamadaMoradores) mor[i]++;
    }
    string L(int[] a) => string.Join(" / ", a);
    return $"{v.nome}: faixas <50/<100/<200/<300/<450/<650/além — luzes pontuais/spot no frustum {L(luz)} (com sombra {L(luzS)}); renderizadores no frustum (sem LOD/oclusão) {L(todos)}; deles na camada Moradores {L(mor)}";
  }
  static void Tick() {
    if (!Application.isPlaying) { EditorApplication.update -= Tick; return; }
    double t = EditorApplication.timeSinceStartup - t0; var v = vistas[iv];
    if (fase == 0) { Config(cfg); Pose(v); fase = 1; t0 = EditorApplication.timeSinceStartup; return; }
    if (fase == 1) { Pose(v); if (t < 4.0) return; fase = 2; Zerar(); return; }
    if (fase == 2) {
      Somar(); if (quadros < 60) return; double n = quadros;
      sb.AppendLine(string.Format(BR, "{0} | {1} | {2:F0} | {3:F0} | {4:F0} | {5:F0} | {6:F2} | {7:F2} | {8:F0} | {9:F0}–{10:F0}", v.nome, NOMES[cfg], sB / n, sD / n, sS / n, sT / n / 1000, sR / n, sF / n, cam.farClipPlane, RenderSettings.fogStartDistance, RenderSettings.fogEndDistance));
      ScreenCapture.CaptureScreenshot($"{Saida}{PREFIXO}{v.nome}_{NOMES[cfg]}.png");
      fase = cfg == 0 ? 4 : 3; ic = 0; t0 = EditorApplication.timeSinceStartup; return;
    }
    if (fase == 4) {   // varredura do corte (só na config ANTES)
      if (t < 1.0) return;
      if (sub == 0) { sbc.AppendLine(Contagem(v)); sub = 1; espera = 0; return; }
      if (ic < CORTES.Length) {
        Pose(v);
        if (sub == 1) { Corte(CORTES[ic]); espera = 0; sub = 2; return; }
        if (sub == 2) { if (++espera < 20) return; Zerar(); sub = 3; return; }   // 20 quadros para assentar
        Somar(); if (quadros < 30) return; double n = quadros;
        sbc.AppendLine(string.Format(BR, "{0} | {1} | {2:F0} | {3:F0} | {4:F0} | {5:F2}", v.nome, CORTES[ic], sB / n, sS / n, sT / n / 1000, sR / n));
        ic++; sub = 1; return;
      }
      Corte(far0); sub = 0; fase = 3; t0 = EditorApplication.timeSinceStartup; return;
    }
    if (fase == 3) { if (t < 1.0) return;
      cfg++;
      if (cfg >= NOMES.Length) { cfg = 0; iv++; }
      if (iv >= vistas.Count) { Config(1); File.WriteAllText($"{Saida}{PREFIXO}medidas.txt", sb.ToString() + "\n" + sbc.ToString()); EditorApplication.update -= Tick; return; }
      fase = 0; }
  }
}
