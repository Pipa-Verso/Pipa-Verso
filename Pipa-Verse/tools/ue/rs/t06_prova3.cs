// t06 PROVA3 (rodada3 13/11 01:30): na prova2 o Centro passou (fotos t06p2_centro_21h antes/depois), mas o ponto da Vila caiu num beco
// entre muros (foto sem nenhuma janela). Agora as CASAS: 20 candidatos de spots3.txt (rua em frente a janelas de casa, fora do Centro);
// no jogo testa chão perto da altura das janelas, cápsula livre e linha de visão até a janela, e usa os 2 primeiros que passam.
// Fotos t06p3_casaN_*.png, saída prova3.txt.
// t06 PROVA2 (rodada2 12/11 23:55: a prova 1 saiu sem pontos porque spots.txt estava vazio; agora há pontos fixos de reserva, fecha o
// diálogo do Digo a cada quadro e aborta se não fechar, e termina com o jogador em chão seco x=372 z=300). Escreve prova2.txt.
// t06 (12/11/2026, janelas acesas à noite) — PROVA dentro de um Play JÁ ABERTO com a cidade carregada (não entra/sai do Play,
// não grava .cs, não mexe no save). Roda numa corrotina do Jogo e escreve em tools/agentes_12-11/t06_janelas_noite/prova.txt.
// Vila e Centro (pontos de spots.txt, calculados do bake): às 21h foto + medida SEM (JanelasNoite desligado) e COM; depois 23h, 0h30,
// 3h (janelas que apagam ao longo da noite), 12h (dia: nada aceso). No fim volta a hora e o jogador para onde estavam.
using System.Collections; using System.IO; using System.Linq; using System.Reflection; using UnityEngine; using Unity.Profiling; using PipaVerse;
public static class Script {
  const string PASTA = "D:/Pipa Verse/Pipa-Verse/tools/agentes_12-11/t06_janelas_noite/";
  static readonly BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
  static void Log(string s) { File.AppendAllText(PASTA + "prova3.txt", $"[{System.DateTime.Now:HH:mm:ss}] {s}\n"); }
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    var j = Object.FindFirstObjectByType<Jogo>(); if (j == null) return "sem Jogo (cidade não carregada)";
    Directory.CreateDirectory(PASTA + "fotos"); File.WriteAllText(PASTA + "prova3.txt", "");
    j.StartCoroutine(Tudo(j));
    return "prova3 t06 começou (ler tools/agentes_12-11/t06_janelas_noite/prova3.txt, linha FIM; ~2 min)";
  }
  static Vector3[] Ponto(string nome) {
    if (!File.Exists(PASTA + "spots.txt") || new FileInfo(PASTA + "spots.txt").Length == 0) {   // reserva = saída do spots.py (bake 14:34)
      if (nome == "vila") return new[] { new Vector3(-28.9f, 9.8f, -8.2f), new Vector3(-28.9f, 7.8f, 5.8f) };
      if (nome == "outros") return new[] { new Vector3(268.6f, 16.5f, 278.7f), new Vector3(268.6f, 14.5f, 264.7f) }; return null; }
    foreach (var l in File.ReadAllLines(PASTA + "spots.txt")) {
      var p = l.Split(' '); if (p.Length < 4 || p[0] != "SPOT" || p[1] != nome) continue;
      var v = p[3].Split(';').Select(x => float.Parse(x, System.Globalization.CultureInfo.InvariantCulture)).ToArray();
      return new[] { new Vector3(v[0], v[1], v[2]), new Vector3(v[3], v[4], v[5]) };
    }
    return null;
  }
  static void Ir(Jogo j, Jogador jog, Vector3 p, Vector3 alvo) {
    if (Physics.Raycast(p + Vector3.up * 3f, Vector3.down, out var h, 30f)) p.y = h.point.y + 0.05f;
    jog.Teleportar(p);
    Olhar(j, jog, alvo);
  }
  static void Olhar(Jogo j, Jogador jog, Vector3 alvo) {
    var rig = (CameraRig)typeof(Jogo).GetField("rig", F).GetValue(j);
    var pe = jog.Posicao; float dx = alvo.x - pe.x, dz = alvo.z - pe.z;
    rig.yaw = Mathf.Atan2(dx, -dz);
    rig.pitch = Mathf.Atan2(alvo.y - (pe.y + 1.62f), Mathf.Sqrt(dx * dx + dz * dz)) * 0.95f;
    var d = alvo - pe; d.y = 0; jog.facing = Tri.YawDe(d); jog.transform.rotation = Tri.Rot(jog.facing);
  }
  static string Info() {
    var jn = Object.FindFirstObjectByType<JanelasNoite>(FindObjectsInactive.Include);
    return $"hora {CicloDiaNoite.Hora:F2} noite {CicloDiaNoite.Noite:F2} | JanelasNoite existe={(jn != null)} ligado={(jn != null && jn.enabled)} vidros medidos {JanelasNoite.Medidas}, sorteados {JanelasNoite.Sorteadas}, acesos agora {JanelasNoite.AcesasAgora}, desenhados na tela {JanelasNoite.DesenhadasUltimo}";
  }
  static IEnumerator Foto(string nome) {
    yield return new WaitForEndOfFrame();
    ScreenCapture.CaptureScreenshot(PASTA + "fotos/t06p3_" + nome + ".png"); yield return null; yield return null;
    Log("  foto " + PASTA + "fotos/t06p3_" + nome + ".png");
  }
  static IEnumerator Medir(string rotulo) {
    var dr = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Draw Calls Count");
    var ba = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Batches Count");
    var mk = ProfilerRecorder.StartNew(ProfilerCategory.Scripts, "PV.JanelasNoite");
    var ft = new FrameTiming[1]; double sDr = 0, sBa = 0, sMain = 0, sRend = 0, sGpu = 0, sMk = 0; int n = 0, nt = 0;
    for (int i = 0; i < 10; i++) yield return null;
    for (int i = 0; i < 120; i++) {
      yield return null;
      sDr += dr.LastValue; sBa += ba.LastValue; sMk += mk.Valid ? mk.LastValue / 1e6 : 0; n++;
      FrameTimingManager.CaptureFrameTimings(); if (FrameTimingManager.GetLatestTimings(1, ft) > 0) { sMain += ft[0].cpuMainThreadFrameTime; sRend += ft[0].cpuRenderThreadFrameTime; sGpu += ft[0].gpuFrameTime; nt++; }
    }
    dr.Dispose(); ba.Dispose(); mk.Dispose(); nt = Mathf.Max(1, nt);
    Log($"  MEDIDA {rotulo}: desenhos {sDr / n:F0}, batches {sBa / n:F0} | main {sMain / nt:F2} ms, render {sRend / nt:F2} ms, GPU {sGpu / nt:F2} ms | marcador PV.JanelasNoite {sMk / n:F3} ms");
  }
  static bool FecharDialogos() { bool ab = false; foreach (var d in Object.FindObjectsByType<PipaVerse.Demo.Dialogo>(FindObjectsSortMode.None)) { if (d.Ativo) d.Cancelar(); if (d.Ativo) ab = true; } return ab; }
  static IEnumerator SemCartao() {
    var hud = Object.FindFirstObjectByType<PipaVerse.UI.HudUI>();
    var f = typeof(PipaVerse.UI.HudUI).GetField("start", F);
    for (float t = 0; t < 180f; t += Time.unscaledDeltaTime) { var st = f?.GetValue(hud) as Component; if (st != null) st.gameObject.SetActive(false); FecharDialogos(); yield return null; }
  }
  static IEnumerator Tudo(Jogo j) {
    var jog = (Jogador)typeof(Jogo).GetField("jogador", F).GetValue(j);
    var inicio = jog.Posicao; float h0 = CicloDiaNoite.Hora;
    var jn = Object.FindFirstObjectByType<JanelasNoite>(FindObjectsInactive.Include);
    Log("início: " + Info());
    if (FecharDialogos()) { Log("ABORTADO: diálogo continua aberto"); yield break; }
    if (jn == null) { Log("ERRO: JanelasNoite não existe nesta carga (o Play é de antes do APLICADO? precisa Play novo)"); yield break; }
    j.StartCoroutine(SemCartao());
    var escolhidos = new System.Collections.Generic.List<Vector3[]>(); var ci = System.Globalization.CultureInfo.InvariantCulture;
    foreach (var l in File.ReadAllLines(PASTA + "spots3.txt")) {
      if (!l.StartsWith("CAND ") || escolhidos.Count >= 2) continue; var v = l.Substring(5).Split(';').Select(x => float.Parse(x, ci)).ToArray();
      var alvo = new Vector3(v[2], v[3], v[4]);
      if (!Physics.Raycast(new Vector3(v[0], alvo.y + 30f, v[1]), Vector3.down, out var hc, 60f, Tri.MascaraCenario, QueryTriggerInteraction.Ignore)) { Log($"  cand {l}: sem chão"); continue; }
      var pe = hc.point; if (pe.y > alvo.y + 0.5f || pe.y < alvo.y - 9f) { Log($"  cand {l}: chão em y {pe.y:F1} (em cima de telhado/fora)"); continue; }
      if (Physics.CheckCapsule(pe + Vector3.up * 0.4f, pe + Vector3.up * 1.7f, 0.35f, Tri.MascaraCenario, QueryTriggerInteraction.Ignore)) { Log($"  cand {l}: cápsula bate"); continue; }
      var olho = pe + Vector3.up * 1.7f; var dd = alvo - olho;
      if (Physics.Raycast(olho, dd.normalized, out var hv, dd.magnitude - 1f, Tri.MascaraCenario, QueryTriggerInteraction.Ignore)) { Log($"  cand {l}: vista bloqueada por {hv.collider.name} a {hv.distance:F1} m"); continue; }
      Log($"  cand {l}: OK (chão {pe.y:F2})"); escolhidos.Add(new[] { pe, alvo }); }
    if (escolhidos.Count == 0) Log("ERRO: nenhum candidato de casa passou");
    for (int ie = 0; ie < escolhidos.Count; ie++) {
      var pt = escolhidos[ie]; string nome = "casa" + (ie + 1);
      Log($"==== {nome}: jogador {pt[0]} olhando para {pt[1]}");
      CicloDiaNoite.DefinirHora(21f);
      Ir(j, jog, pt[0], pt[1]); yield return new WaitForSeconds(5f); Olhar(j, jog, pt[1]); yield return new WaitForSeconds(1.5f);
      Log("  21h COM: " + Info());
      yield return Foto(nome + "_21h_depois"); yield return Medir(nome + " 21h COM janelas");
      jn.enabled = false; yield return new WaitForSeconds(0.5f);
      yield return Foto(nome + "_21h_antes"); yield return Medir(nome + " 21h SEM janelas (antes)");
      jn.enabled = true; yield return new WaitForSeconds(0.5f);
      foreach (var h in new[] { 23f, 0.5f, 3f }) {
        CicloDiaNoite.DefinirHora(h); yield return new WaitForSeconds(1.5f);
        Log($"  {h}h: " + Info()); yield return Foto($"{nome}_{h:00.0}h".Replace(",", "."));
      }
      CicloDiaNoite.DefinirHora(12f); yield return new WaitForSeconds(2f);
      Log("  12h (dia): " + Info()); yield return Foto(nome + "_12h_dia");
      yield return Medir(nome + " 12h dia COM o componente");
    }
    CicloDiaNoite.DefinirHora(h0);
    var seco = new Vector3(372f, 0.3f, 300f); if (Physics.Raycast(seco + Vector3.up * 3f, Vector3.down, out var hs, 10f)) seco.y = hs.point.y + 0.05f; jog.Teleportar(seco);
    Log($"FIM (hora devolvida, jogador em chão seco {jog.Posicao:F1}): " + Info());
  }
}
