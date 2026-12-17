// 30/10/2026: teste em Play da jogabilidade da pipa e da bike (tools/pipa_jogabilidade). Roda numa corrotina no Jogo e escreve
// o resultado em tools/pipa_jogabilidade/teste_play4.txt (ler com pj_ver.cs). Teletransporte só para pontos do NavMesh.
// Pipas de teste próprias (não mexe na pipa/bag do jogador), menos no teste do F (pipa do jogador, guardada no fim).
using System.Collections; using System.IO; using System.Reflection; using UnityEngine; using UnityEngine.AI; using PipaVerse;
public static class Script {
  const string ARQ = "D:/Pipa Verse/Pipa-Verse/tools/pipa_jogabilidade/teste_play4.txt";
  const string FOTOS = "D:/Pipa Verse/Pipa-Verse/tools/pipa_jogabilidade/fotos4/";
  static readonly BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
  static void Log(string s) { File.AppendAllText(ARQ, s + "\n"); }
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    Directory.CreateDirectory(FOTOS); File.WriteAllText(ARQ, "início " + System.DateTime.Now + "\n");
    var j = Object.FindFirstObjectByType<Jogo>(); j.StartCoroutine(Tudo(j));
    return "teste começou (ler pj_ver.cs)";
  }

  static Vector3 Nav(Vector3 p, float raio = 6f) => NavMesh.SamplePosition(p, out var h, raio, NavMesh.AllAreas) ? h.position : new Vector3(float.NaN, 0, 0);
  static bool Ok(Vector3 p) => !float.IsNaN(p.x);

  static int nEnr; static float t0;
  static void Viu(Pipa dona, Pipa presa) {
    nEnr++; Log($"  enroscou {Time.time - t0,5:F1} s: {dona.owner} ({(dona.leve ? "NPC" : "jogador/teste")}) em {presa.position:F1}");
  }
  /// <summary>Esconde o cartão "Clique para jogar" a cada quadro (depois do Update do Jogo, antes do desenho), sem travar o mouse.</summary>
  static IEnumerator SemCartao() {
    var hud = Object.FindFirstObjectByType<PipaVerse.UI.HudUI>();
    var f = typeof(PipaVerse.UI.HudUI).GetField("start", F);
    while (true) { var st = f?.GetValue(hud) as Component; if (st != null) st.gameObject.SetActive(false); yield return null; }
  }
  static IEnumerator Tudo(Jogo j) {
    var jog = Object.FindFirstObjectByType<Jogador>();
    var vento = (Vento)typeof(Jogo).GetField("vento", F).GetValue(j);
    var pipa = (Pipa)typeof(Jogo).GetField("pipa", F).GetValue(j);
    var inicio = jog.Posicao;
    j.StartCoroutine(SemCartao());
    ObstaculosPipa.Toca(Vector3.zero, Vector3.one, 0.1f, out _, out _);
    Log($"obstáculos: postes/faixas de torre {ObstaculosPipa.Postes}, trechos de cabo {ObstaculosPipa.TrechosFio}");
    var w = vento.DirecaoBase(); w.y = 0f; w.Normalize(); var lado = Vector3.Cross(Vector3.up, w);
    // ---- 1) 90 s de mundo livre: quantas pipas enroscam
    nEnr = 0; t0 = Time.time; Pipa.AoEnroscar -= Viu; Pipa.AoEnroscar += Viu;
    int noAr = 0;
    for (int s = 0; s < 90; s++) {
      yield return new WaitForSeconds(1f);
      if (s == 45 || s == 89) { noAr = 0; foreach (var r in Object.FindObjectsByType<EmpinarComoJogador>(FindObjectsSortMode.None)) noAr++; }
    }
    Pipa.AoEnroscar -= Viu;
    Log($"90 s: {nEnr} enroscaram; penduradas {PipasEnroscadas.Quantas}; empinadores {noAr}");
    // ---- 2) fotos de cada função
    yield return Bike(j, jog);
    Vector3 aberto = new Vector3(float.NaN, 0, 0);
    for (int i = 0; i < 1500 && !Ok(aberto); i++) {
      var c = Nav(inicio + new Vector3(Random.Range(-400f, 400f), 0f, Random.Range(-400f, 400f)), 4f);
      if (!Ok(c)) continue;
      bool livre = true;
      for (int k = -2; k <= 2 && livre; k++) livre = !ObstaculosPipa.Toca(c + Vector3.up * 1.3f, c + w * 45f + lado * (k * 9f) + Vector3.up * 35f, 2.5f, out _, out _);
      if (livre && !Physics.CheckCapsule(c + Vector3.up * 3f, c + w * 45f + Vector3.up * 35f, 1.5f, Tri.MascaraCenario, QueryTriggerInteraction.Ignore)) aberto = c;
    }
    Log($"lugar aberto: {(Ok(aberto) ? aberto.ToString("F1") : "NÃO ACHOU")}");
    if (Ok(aberto)) yield return SegurarF(j, jog, pipa, aberto);
    yield return LinhaNoCabo(j, jog, vento, w, lado);
    yield return PipaNoPoste(j, jog, vento, w);
    if (Ok(aberto)) yield return Linhas(j, jog, vento, aberto, w, lado);
    Log("FIM " + System.DateTime.Now);
  }

  // ======================================================================= bike
  static IEnumerator Bike(Jogo j, Jogador jog) {
    var ped = (Pedalar)typeof(Jogo).GetField("pedalar", F).GetValue(j);
    Bicicleta b = null; float melhor = float.MaxValue;
    foreach (var x in Bicicleta.Todos) { if (x == null || x.Montada) continue; float d = Vector3.Distance(x.transform.position, jog.Posicao); if (d < melhor) { melhor = d; b = x; } }
    if (b == null || ped == null) { Log("bike: sem bike/Pedalar"); yield break; }
    var ladoB = -b.transform.right; var p = Nav(b.transform.position + ladoB * 1.0f, 1.5f);
    if (!Ok(p)) { Log("bike: sem chão do lado da bike"); yield break; }
    jog.Teleportar(p); yield return new WaitForSeconds(0.6f);
    var faseF = typeof(Pedalar).GetField("fase", F);
    float t0 = Time.time;
    bool usou = ped.AlternarMontar(true);
    if (!usou) { Log($"bike: E não montou (bike a {Vector3.Distance(b.transform.position, jog.Posicao):F2} m)"); yield break; }
    while (faseF.GetValue(ped).ToString() == "Montando" && Time.time - t0 < 5f) yield return null;
    float tMontar = Time.time - t0;
    Log($"bike: SUBIU em {tMontar:F2} s (pedido: < 1 s) — fase agora {faseF.GetValue(ped)}");
    yield return new WaitForSeconds(0.3f);
    ScreenCapture.CaptureScreenshot(FOTOS + "bike_montada.png");
    yield return new WaitForSeconds(0.3f);
    ped.AlternarMontar(true);   // desce
    float t1 = Time.time; while (ped.Ativo && Time.time - t1 < 6f) yield return null;
    Log($"bike: desceu em {Time.time - t1:F2} s (desce como antes, 30 q/s)");
  }

  // ======================================================================= F segurado
  static IEnumerator SegurarF(Jogo j, Jogador jog, Pipa pipa, Vector3 aberto) {
    jog.Teleportar(aberto); yield return new WaitForSeconds(1f);
    typeof(Jogo).GetField("empinando", F).SetValue(j, true);
    pipa.Lancar(jog.PosicaoMao());
    Jogo.SoltarTeste = true; yield return new WaitForSeconds(7f); Jogo.SoltarTeste = null;
    yield return new WaitForSeconds(1.5f);
    if (!pipa.Active) { Log($"F: a pipa não ficou no ar ({pipa.state}, enroscou {Time.time - pipa.EnroscouEm:F0} s atrás)"); yield break; }
    float L0 = pipa.lineLength;
    typeof(Jogo).GetField("recolhendoPeloF", F).SetValue(j, true);
    pipa.Recolher(); Jogo.RecolherSegurandoTeste = true;
    yield return new WaitForSeconds(1f);
    float L1 = pipa.lineLength; var e1 = pipa.state;
    Jogo.RecolherSegurandoTeste = null;   // "soltou o F" (o teclado não está apertado)
    yield return new WaitForSeconds(0.15f);
    float L2 = pipa.lineLength; var e2 = pipa.state;
    yield return new WaitForSeconds(2.5f);
    float L3 = pipa.lineLength; var e3 = pipa.state;
    Log($"F: linha {L0:F1} m → segurando 1 s: {L1:F1} m ({e1}) → soltou: {L2:F1} m ({e2}) → 2,5 s depois: {L3:F1} m ({e3}). " +
        $"Esperado: segurando encurta ~15 m/s, soltou = Voando e a linha fica (≈ {L2:F1}).");
    ScreenCapture.CaptureScreenshot(FOTOS + "f_soltou.png"); yield return new WaitForSeconds(0.3f);
    pipa.Guardar(); typeof(Jogo).GetField("empinando", F).SetValue(j, false);
  }

  // ======================================================================= linha no cabo
  static IEnumerator LinhaNoCabo(Jogo j, Jogador jog, Vento vento, Vector3 w, Vector3 lado) {
    var fia = GameObject.Find("ReeloCityBairros/RedeEletrica/RE_Fiacao");
    if (fia == null) { Log("cabo: sem RE_Fiacao"); yield break; }
    // vão de cabo mais perto do jogador, com chão (NavMesh) dos dois lados
    Vector3 W = default, eixo = default, H = default; bool achou = false; float melhor = float.MaxValue;
    foreach (Transform t in fia.transform) {
      var r = t.GetComponentInChildren<Renderer>(); if (r == null) continue;
      float d = Vector3.Distance(r.bounds.center, jog.Posicao); if (d > melhor || d > 400f) continue;
      var c = r.bounds.center;
      if (!ObstaculosPipa.Toca(c + Vector3.up * 3f, c - Vector3.up * 3f, 0.6f, out var pw, out var ex)) continue;
      var perp = Vector3.Cross(Vector3.up, ex).normalized;
      var h = Nav(pw + perp * 7f - Vector3.up * (pw.y - 0.5f), 3f);
      if (!Ok(h)) continue;
      melhor = d; W = pw; eixo = ex; H = h; achou = true;
    }
    if (!achou) { Log("cabo: não achei vão com chão do lado"); yield break; }
    jog.Teleportar(H); yield return new WaitForSeconds(1f);
    var mao = H + Vector3.up * 1.3f;
    var k = new Pipa(vento, new Color(0.2f, 0.6f, 0.95f)) { owner = "teste" };
    var c0 = new ControlesPipa();
    var K1 = mao + (W + Vector3.up * 2.5f - mao) * 2.2f;   // a linha passa 2,5 m acima do cabo
    var K2 = mao + (W - Vector3.up * 2.5f - mao) * 2.2f;   // ... e depois 2,5 m abaixo
    k.Lancar(mao); k.position = K1; k.lineLength = Vector3.Distance(mao, K1);
    int antes = PipasEnroscadas.Quantas; float t0 = Time.time;
    for (float t = 0f; t < 1.2f && k.Active; t += Time.fixedDeltaTime) {
      var K = Vector3.Lerp(K1, K2, t / 1.2f);
      k.position = K; k.velocity = Vector3.zero; k.lineLength = Vector3.Distance(mao, K);
      k.Update(Time.fixedDeltaTime, mao, c0);
      yield return new WaitForFixedUpdate();
    }
    Log($"cabo: cabo em {W:F1} (altura {W.y - H.y:F1} m do chão); pipa de teste {k.state}, enroscou {(k.EnroscouEm >= t0 ? "SIM" : "NÃO")}, penduradas {antes} → {PipasEnroscadas.Quantas}");
    yield return new WaitForSeconds(3f);
    Mirar(jog, W); yield return new WaitForSeconds(0.5f);
    ScreenCapture.CaptureScreenshot(FOTOS + "linha_no_cabo.png"); yield return new WaitForSeconds(0.3f);
    k.Destruir();
  }

  // ======================================================================= pipa no poste
  static IEnumerator PipaNoPoste(Jogo j, Jogador jog, Vento vento, Vector3 w) {
    var post = GameObject.Find("ReeloCityBairros/RedeEletrica/RE_Postes");
    if (post == null) { Log("poste: sem RE_Postes"); yield break; }
    Transform P = null; float melhor = float.MaxValue; Vector3 H = default;
    foreach (Transform t in post.transform) {
      float d = Vector3.Distance(t.position, jog.Posicao); if (d > melhor) continue;
      var h = Nav(t.position + Vector3.Cross(Vector3.up, t.forward) * 12f, 3f); if (!Ok(h)) continue;
      melhor = d; P = t; H = h;
    }
    if (P == null) { Log("poste: nenhum com chão perto"); yield break; }
    jog.Teleportar(H); yield return new WaitForSeconds(1f);
    var mao = H + Vector3.up * 1.3f;
    var dirP = P.position - H; dirP.y = 0f; dirP.Normalize(); var ld = Vector3.Cross(Vector3.up, dirP);
    var K1 = P.position + Vector3.up * 6f + ld * 3f; var K2 = P.position + Vector3.up * 6f - ld * 3f;   // passa pelo poste a 6 m de altura
    var k = new Pipa(vento, new Color(0.95f, 0.5f, 0.1f)) { owner = "teste" };
    var c0 = new ControlesPipa();
    k.Lancar(mao); k.position = K1; k.lineLength = Vector3.Distance(mao, K1) + 0.5f;
    float t0 = Time.time; int antes = PipasEnroscadas.Quantas;
    for (float t = 0f; t < 1.5f && k.Active; t += Time.fixedDeltaTime) {
      var K = Vector3.Lerp(K1, K2, t / 1.5f);
      k.velocity = (K2 - K1) / 1.5f;   // a pipa anda de verdade (o teste do corpo é do ponto anterior ao novo)
      k.lineLength = Vector3.Distance(mao, K) + 0.5f;
      k.Update(Time.fixedDeltaTime, mao, c0);
      yield return new WaitForFixedUpdate();
    }
    Log($"poste: {P.name} em {P.position:F1}; pipa de teste {k.state} em {k.position:F1}, enroscou {(k.EnroscouEm >= t0 ? "SIM" : "NÃO")}, penduradas {antes} → {PipasEnroscadas.Quantas}");
    yield return new WaitForSeconds(3f);
    Mirar(jog, P.position + Vector3.up * 6f); yield return new WaitForSeconds(0.5f);
    ScreenCapture.CaptureScreenshot(FOTOS + "pipa_no_poste.png"); yield return new WaitForSeconds(0.3f);
    k.Destruir();
  }

  // ======================================================================= linha com linha
  static IEnumerator Linhas(Jogo j, Jogador jog, Vento vento, Vector3 aberto, Vector3 w, Vector3 lado) {
    jog.Teleportar(aberto); yield return new WaitForSeconds(1f);
    var hA = aberto + Vector3.up * 1.3f - lado * 5f; var hB = aberto + Vector3.up * 1.3f + lado * 5f;
    var A = new Pipa(vento, new Color(0.9f, 0.15f, 0.2f)) { owner = "A (por cima)" };
    var B = new Pipa(vento, new Color(0.15f, 0.4f, 0.95f)) { owner = "B (por baixo)" };
    var cA = new ControlesPipa(); var cB = new ControlesPipa();
    var comb = new CombateLinha();
    // A: linha cruzando para o lado de B, alta; B: linha cruzando para o lado de A, subindo de baixo da linha de A até passar por ela
    var KA = hA + w * 28f + lado * 16f + Vector3.up * 22f;
    var KB1 = hB + w * 28f - lado * 16f + Vector3.up * 6f; var KB2 = hB + w * 28f - lado * 16f + Vector3.up * 34f;
    A.Lancar(hA); B.Lancar(hB);
    A.position = KA; A.lineLength = Vector3.Distance(hA, KA); B.position = KB1; B.lineLength = Vector3.Distance(hB, KB1);
    for (int i = 0; i < 3; i++) { A.Update(Time.fixedDeltaTime, hA, cA); B.Update(Time.fixedDeltaTime, hB, cB); yield return new WaitForFixedUpdate(); }
    bool engatou = false; float tEng = -1f;
    for (float t = 0f; t < 3f; t += Time.fixedDeltaTime) {
      A.position = KA; A.velocity = Vector3.zero; A.lineLength = Vector3.Distance(hA, KA);
      if (B.EngateEm == null) { var K = Vector3.Lerp(KB1, KB2, t / 3f); B.position = K; B.velocity = Vector3.zero; B.lineLength = Vector3.Distance(hB, K); }
      else { B.assistActive = true; B.assistTarget = KB2; B.assistSpeed = 8f; }   // engatada: ela continua querendo subir
      A.Update(Time.fixedDeltaTime, hA, cA); B.Update(Time.fixedDeltaTime, hB, cB);
      comb.Update(Time.fixedDeltaTime, new[] { A, B });
      if (!engatou && B.EngateEm == A) { engatou = true; tEng = t; }
      yield return new WaitForFixedUpdate();
    }
    // B passou para cima da linha de A? (a linha de B tem de estar presa embaixo)
    var nos = new Vector3[33]; B.PontosLinha(nos);
    Log($"linhas: B (subindo por baixo) engarranchou na A: {(engatou ? $"SIM em {tEng:F2} s" : "NÃO")}; agora EngateEm = {(B.EngateEm == A ? "A" : "ninguém")}, B {B.state} a {B.position.y - hB.y:F1} m de altura (queria {KB2.y - hB.y:F1}), desgaste B {B.lineWear:F2}");
    Mirar(jog, (KA + KB1) * 0.5f); yield return new WaitForSeconds(0.4f);
    ScreenCapture.CaptureScreenshot(FOTOS + "linhas_engarranchadas.png"); yield return new WaitForSeconds(0.3f);
    // a de cima serra (recolhendo a linha, esticada): corta a de baixo
    float tc = 0f; bool cortou = false; CombateLinha.Evento ev = default;
    for (; tc < 12f && !cortou; tc += Time.fixedDeltaTime) {
      cA.pull = true; A.assistActive = true; A.assistTarget = KA; A.assistSpeed = 6f;
      A.Update(Time.fixedDeltaTime, hA, cA); B.Update(Time.fixedDeltaTime, hB, cB);
      foreach (var e in comb.Update(Time.fixedDeltaTime, new[] { A, B })) if (e.corte) { cortou = true; ev = e; }
      yield return new WaitForFixedUpdate();
    }
    yield return new WaitForSeconds(0.6f); ScreenCapture.CaptureScreenshot(FOTOS + "linha_cortada.png"); yield return new WaitForSeconds(0.3f);
    Log($"linhas: a de cima (A) serrando: {(cortou ? $"CORTOU a {ev.loser.owner} em {tc:F1} s (vencedor {ev.winner.owner})" : $"não cortou em {tc:F0} s (desgaste B {B.lineWear:F2})")}");
    A.Destruir(); B.Destruir();
  }

  /// <summary>Vira o jogador para o ponto (a câmera de trás olha para lá).</summary>
  static void Mirar(Jogador jog, Vector3 alvo) {
    var d = alvo - jog.Posicao; d.y = 0f; if (d.sqrMagnitude < 1e-4f) return;
    jog.facing = Tri.YawDe(d); jog.transform.rotation = Tri.Rot(jog.facing);
  }
}
