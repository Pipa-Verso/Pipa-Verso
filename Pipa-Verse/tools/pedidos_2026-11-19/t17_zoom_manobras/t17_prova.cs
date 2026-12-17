// 19/11/2026 T17 — PROVA da câmera nas manobras de skate (Eduardo: "ele dá zoom no cara... mantém a câmera, ele só pula e faz a manobra").
// Rodar com o Play aberto e a cidade carregada (db_entrar_cidade + db_modo_livre): bash tools/rs.sh <este> 60; o resultado sai ~20 s
// depois em tools/pedidos_2026-11-19/t17_zoom_manobras/prova_<antes|depois>.txt (+ quadros.csv) e as fotos em
// production/qa/evidence/pedidos_2026-11-19/t17/. "antes" = a CameraRig ainda tem Enquadrar (código velho), "depois" = sem.
// Roteiro: acha uma reta livre perto do jogador, estaciona o skate do jogador, sobe, rema, OLLIE (Espaço), rema, KICKFLIP (vaga),
// rema, POP SHOVE-IT (vaga). A cada quadro desenhado pela câmera do jogo: distância câmera↔cabeça e câmera↔pés, FOV, altura da
// câmera sobre os pés, ângulo de mira, estado do skate e o peso do enquadramento (só no código velho).
using UnityEngine; using UnityEditor; using UnityEngine.Rendering; using System.Linq; using System.Reflection; using System.Collections.Generic;
public static class Script {
  const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Static;
  const string PASTA = "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-19/t17_zoom_manobras/";
  const string FOTOS = "D:/Pipa Verse/Pipa-Verse/production/qa/evidence/pedidos_2026-11-19/t17/";
  static string tag; static int fase; static float tM; static System.Text.StringBuilder log, csv; static Camera cam; static object rig;
  static PipaVerse.Jogador J; static PipaVerse.Skate SK; static PipaVerse.Jogo JG; static System.Func<int, string> vagaOrig; static string manobra;
  static readonly List<float[]> linhas = new List<float[]>(); static readonly List<string> estados = new List<string>();
  static readonly HashSet<string> fotos = new HashSet<string>();
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    PipaVerse.Demo.EstadoDemo.SemGravar = true;
    tag = typeof(PipaVerse.CameraRig).GetMethod("Enquadrar", F) != null ? "antes" : "depois";
    JG = Object.FindFirstObjectByType<PipaVerse.Jogo>(); if (JG == null) return "sem Jogo";
    J = Object.FindFirstObjectByType<PipaVerse.Jogador>(); SK = J.GetComponent<PipaVerse.Skate>();
    rig = typeof(PipaVerse.Jogo).GetField("rig", F).GetValue(JG); cam = (Camera)rig.GetType().GetField("camera", F).GetValue(rig);
    typeof(PipaVerse.Jogo).GetField("revisaoFotos", F)?.SetValue(JG, true);
    System.IO.Directory.CreateDirectory(FOTOS);
    log = new System.Text.StringBuilder(); csv = new System.Text.StringBuilder(); linhas.Clear(); estados.Clear(); fotos.Clear();
    csv.AppendLine("t;quadro;fase;anim;noAr;emManobra;pesoEnq;fov;d_cabeca;d_pes;alt_cam_sobre_pes;mira_graus;cam_x;cam_y;cam_z;pes_y");
    log.AppendLine($"T17 prova ({tag}) {System.DateTime.Now:dd/MM HH:mm:ss} | Enquadrar na CameraRig: {(tag == "antes" ? "SIM" : "NÃO")}");
    // sem diálogo/cena: a câmera de conversa (CameraCena) tomava a câmera no 1º teste
    var dlg = typeof(PipaVerse.Jogo).GetField("dialogo", F)?.GetValue(JG) as PipaVerse.Demo.Dialogo; if (dlg != null && dlg.Ativo) dlg.Cancelar();
    PipaVerse.Historia.MotorHistoria.EmCena = false;
    // reta livre de 30 m: primeiro em volta do jogador; se não houver, procura um ponto de partida até 120 m e leva o jogador para lá
    var p0 = J.Posicao; Vector3 p = p0, melhor = Vector3.zero; float melhorLivre = 0f;
    for (float r = 0f; r <= 120f && melhorLivre < 30f; r += 6f)
      for (int a = 0; a < (r == 0f ? 1 : 24) && melhorLivre < 30f; a++) {
        var c0 = p0 + Quaternion.Euler(0, a * 15f, 0) * Vector3.forward * r;
        if (!Physics.Raycast(c0 + Vector3.up * 3f, Vector3.down, out var gh, 6f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) continue;
        var pc = gh.point + Vector3.up * 0.05f;
        if (Physics.CheckCapsule(pc + Vector3.up * 0.45f, pc + Vector3.up * 1.6f, 0.35f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) && r > 0f) continue;
        for (int k = 0; k < 16; k++) {
          var d = Quaternion.Euler(0, k * 22.5f, 0) * Vector3.forward; float livre = 45f;
          if (Physics.CapsuleCast(pc + d * 0.8f + Vector3.up * 0.45f, pc + d * 0.8f + Vector3.up * 1.6f, 0.4f, d, out var h, 45f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) livre = h.distance;
          for (float s2 = 2f; s2 < livre; s2 += 2f) {
            var q = pc + d * s2 + Vector3.up * 1.5f;
            if (!Physics.Raycast(q, Vector3.down, out var c, 3f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) || Mathf.Abs(c.point.y - pc.y) > 0.12f) { livre = s2 - 2f; break; } }
          if (livre > melhorLivre) { melhorLivre = livre; melhor = d; p = pc; } } }
    if ((p - p0).sqrMagnitude > 0.01f) J.Teleportar(p);
    log.AppendLine($"jogador em {p0:F2} → partida {p:F2}; reta {melhor:F2} com {melhorLivre:0} m livres");
    var meu = (PipaVerse.Skateboard)typeof(PipaVerse.Jogo).GetField("meuSkate", F).GetValue(JG);
    if (meu == null) return "sem o skate do jogador";
    if (SK.Ativo) SK.Desmontar();
    float yaw = PipaVerse.Tri.YawDe(melhor);
    meu.Estacionar(p + melhor * 0.7f + Vector3.up * 0.05f, yaw);
    J.facing = yaw;
    rig.GetType().GetField("yaw", F).SetValue(rig, Mathf.Atan2(melhor.x, -melhor.z));   // câmera atrás, olhando a reta
    rig.GetType().GetField("pitch", F).SetValue(rig, 0.12f);
    vagaOrig = PipaVerse.Skate.ManobraNaVaga; manobra = null; PipaVerse.Skate.ManobraNaVaga = i => manobra;
    fase = 0; tM = Time.time;
    RenderPipelineManager.endCameraRendering -= Quadro; RenderPipelineManager.endCameraRendering += Quadro;
    EditorApplication.update -= Passo; EditorApplication.update += Passo;
    return $"prova t17 ({tag}) começou (~16 s); resultado em {PASTA}prova_{tag}.txt";
  }
  static string F_(object o, string n) { var f = o.GetType().GetField(n, F); return f != null ? f.GetValue(o)?.ToString() : "-"; }
  static string Fase() => fase <= 1 ? "remando" : fase <= 3 ? "ollie" : fase <= 5 ? "kickflip" : fase <= 7 ? "pop_shove_it" : "fim";
  static void Quadro(ScriptableRenderContext ctx, Camera c) {
    if (c != cam || J == null || fase < 1 || fase > 8) return;
    var pes = J.Posicao; var cab = pes + Vector3.up * 1.55f; var cp = c.transform.position;
    float dCab = Vector3.Distance(cp, cab), dPes = Vector3.Distance(cp, pes), alt = cp.y - pes.y;
    float mira = Vector3.Angle(c.transform.forward, (cab - cp).normalized);
    var pf = rig.GetType().GetField("pesoEnq", F); float peso = pf != null ? (float)pf.GetValue(rig) : 0f;
    string anim = F_(SK, "anim");
    float t = Time.time - tM;
    linhas.Add(new[] { t, Time.frameCount, peso, c.fieldOfView, dCab, dPes, alt, mira, SK.EmManobra ? 1f : 0f }); estados.Add(Fase());
    csv.AppendLine($"{t:0.000};{Time.frameCount};{Fase()};{anim};{SK.NoAr};{SK.EmManobra};{peso:0.000};{c.fieldOfView:0.00};{dCab:0.000};{dPes:0.000};{alt:0.000};{mira:0.00};{cp.x:0.000};{cp.y:0.000};{cp.z:0.000};{pes.y:0.000}");
  }
  static void Foto(string nome) { if (!fotos.Add(nome)) return; ScreenCapture.CaptureScreenshot(FOTOS + $"t17_{tag}_{nome}.png"); log.AppendLine($"  foto t17_{tag}_{nome}.png em t={Time.time - tM:0.00}s"); }
  static void Passo() {
    try {
      if (!Application.isPlaying) { Fim("saiu do Play"); return; }
      float t = Time.time - tM;
      { var dg = typeof(PipaVerse.Jogo).GetField("dialogo", F)?.GetValue(JG) as PipaVerse.Demo.Dialogo; if (dg != null && dg.Ativo) dg.Cancelar(); }   // a fala da missão do Cap. 1 tapava o skatista na foto
      switch (fase) {
        case 0: if (t > 0.3f) { bool ok = SK.AlternarMontar(true); log.AppendLine($"subiu no skate: {ok}"); if (!ok) { Fim("não subiu"); return; } fase = 1; tM = Time.time; } break;
        case 1: // rema 1,8 s e solta
          if (t > 0.4f && t < 2.2f) PipaVerse.Skate.FrenteTeste = 1f; if (t >= 2.2f) PipaVerse.Skate.FrenteTeste = 0f;
          if (t > 2.45f) Foto("1_rolando_antes_do_ollie");
          if (t > 2.6f) { log.AppendLine($"OLLIE em t={t:0.00} v={SK.Velocidade:0.00} m/s"); PipaVerse.Skate.PularTeste = true; fase = 2; } break;
        case 2: if (t > 2.95f) Foto("2_ollie_no_ar"); if (t > 4.2f) { fase = 3; } break;
        case 3: if (t > 4.3f && t < 5.0f) PipaVerse.Skate.FrenteTeste = 1f; else PipaVerse.Skate.FrenteTeste = 0f;
          if (t > 5.3f) { manobra = "kickflip"; SK.vaga = 0; log.AppendLine($"KICKFLIP em t={t:0.00} v={SK.Velocidade:0.00} m/s"); fase = 4; } break;
        case 4: if (t > 5.65f) Foto("3_kickflip_no_ar"); if (t > 6.9f) fase = 5; break;
        case 5: if (t > 7.0f && t < 7.7f) PipaVerse.Skate.FrenteTeste = 1f; else PipaVerse.Skate.FrenteTeste = 0f;
          if (t > 8.0f) { manobra = "pop_shove_it"; SK.vaga = 0; log.AppendLine($"POP SHOVE-IT em t={t:0.00} v={SK.Velocidade:0.00} m/s"); fase = 6; } break;
        case 6: if (t > 8.35f) Foto("4_shove_it_no_ar"); if (t > 9.6f) fase = 7; break;
        case 7: if (t > 10.3f) Foto("5_depois_de_pousar"); if (t > 10.8f) { fase = 8; } break;
        case 8: Fim("ok"); return;
      }
    } catch (System.Exception e) { Fim("ERRO " + e); }
  }
  static void Fim(string como) {
    EditorApplication.update -= Passo; RenderPipelineManager.endCameraRendering -= Quadro;
    PipaVerse.Skate.FrenteTeste = null; PipaVerse.Skate.ManobraNaVaga = vagaOrig;
    try { typeof(PipaVerse.Jogo).GetField("revisaoFotos", F)?.SetValue(JG, false); } catch { }
    log.AppendLine("fim: " + como + $" | {linhas.Count} quadros medidos");
    // resumo por fase: fora da manobra (no chão) × dentro (EmManobra)
    void Resumo(string nome, System.Func<int, bool> sel) {
      var ix = Enumerable.Range(0, linhas.Count).Where(sel).ToList(); if (ix.Count == 0) { log.AppendLine($"{nome}: sem quadros"); return; }
      float Mn(int c) => ix.Min(i => linhas[i][c]); float Mx(int c) => ix.Max(i => linhas[i][c]);
      log.AppendLine($"{nome} ({ix.Count} quadros): d_cabeça {Mn(4):0.000}..{Mx(4):0.000} m | d_pés {Mn(5):0.000}..{Mx(5):0.000} m | FOV {Mn(3):0.00}..{Mx(3):0.00}° | altura da câmera sobre os pés {Mn(6):0.000}..{Mx(6):0.000} m | mira fora da cabeça {Mn(7):0.0}..{Mx(7):0.0}° | peso do enquadramento {Mn(2):0.00}..{Mx(2):0.00}");
    }
    Resumo("NO CHÃO (fora de manobra)", i => linhas[i][8] < 0.5f);
    Resumo("EM MANOBRA (ollie/kickflip/shove-it)", i => linhas[i][8] > 0.5f);
    foreach (var fn in new[] { "ollie", "kickflip", "pop_shove_it" }) Resumo("  fase " + fn, i => estados[i] == fn);
    // salto de um quadro para o outro
    float sD = 0, sF = 0, sA = 0, sM = 0; int qD = -1;
    for (int i = 1; i < linhas.Count; i++) {
      float dd = Mathf.Abs(linhas[i][4] - linhas[i - 1][4]); if (dd > sD) { sD = dd; qD = (int)linhas[i][1]; }
      sF = Mathf.Max(sF, Mathf.Abs(linhas[i][3] - linhas[i - 1][3])); sA = Mathf.Max(sA, Mathf.Abs(linhas[i][6] - linhas[i - 1][6])); sM = Mathf.Max(sM, Mathf.Abs(linhas[i][7] - linhas[i - 1][7])); }
    log.AppendLine($"MAIOR SALTO entre 2 quadros: d_cabeça {sD * 1000:0} mm (quadro {qD}) | FOV {sF:0.00}° | altura da câmera sobre os pés {sA * 1000:0} mm | mira {sM:0.00}°");
    System.IO.File.WriteAllText(PASTA + $"prova_{tag}.txt", log.ToString());
    System.IO.File.WriteAllText(PASTA + $"quadros_{tag}.csv", csv.ToString());
  }
}
