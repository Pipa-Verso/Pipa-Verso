// 30/10/2026 — teste da jogabilidade da pipa pedida pelo Eduardo em 30/10 (Pipa.cs, Jogo.cs, Entrada.cs, ColisaoLinhas.cs, RedePipas.cs).
// Rodar EM PLAY (pela fila do tools/ue/rs, como os outros teste_*.cs), com o jogador no chão, a pé, e a pipa guardada.
// Não grava o save (EstadoDemo.SemGravar durante o teste) e não usa a pipa do jogador no poste (isso desgastaria a linha dele).
//  A. F segurado: o toque que solta não recolhe; segurando 1 s recolhe ~15 m; soltando, volta a Voando e a linha fica parada;
//     segurando de novo até o fim, a pipa é guardada.
//  B. Linhas (duas pipas de teste a 120 m acima do jogador, longe de tudo): uma passa POR BAIXO da outra → enroscam, se arrastam
//     juntas, o CombateLinha não desgasta; recolhendo uma, desenroscam em ~2 s. Outra dupla passa POR CIMA → não enroscam, não se
//     atravessam (o lado nunca troca) e o desgaste do CombateLinha continua valendo.
//  C. Pipa de teste voando contra o poste mais perto do jogador → presa (pendurada no poste, volta para a mão: pipa de NPC).
//  D. Linha de uma pipa de teste passando pelo fio mais perto do jogador → presa; o NPC não solta outra antes de 7 s.
//  E. Custo do passo (marcador PV.LinhasRede) e números do mundo (pipas, pares enroscados, NPCs que perderam pipa no poste).
// Resultado: tools/jogabilidade_3010/log_teste_pipa_3010.txt (OK/FALHA por item). Leva ~80 s.
using UnityEngine; using UnityEngine.InputSystem; using UnityEngine.InputSystem.LowLevel; using System.Reflection;
using PipaVerse;
public static class Script {
  const string LOG = "D:/Pipa Verse/Pipa-Verse/tools/jogabilidade_3010/log_teste_pipa_3010.txt";
  const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;

  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    var jogo = Object.FindFirstObjectByType<Jogo>(); var j = Object.FindFirstObjectByType<Jogador>();
    if (jogo == null || j == null) return "sem Jogo/Jogador (Play?)";
    if (System.IO.File.Exists(LOG)) System.IO.File.Delete(LOG);
    jogo.StartCoroutine(Rodar(jogo, j));
    return "teste iniciado (~80 s) → " + LOG;
  }

  static void TeclaF(bool apertada) {
    var kb = Keyboard.current; if (kb == null) return;
    InputSystem.QueueStateEvent(kb, apertada ? new KeyboardState(Key.F) : new KeyboardState());
  }

  /// <summary>Leva a pipa de teste para o alvo (como o Rival: assist) com a linha esticada até a mão.</summary>
  static void Pilotar(Pipa p, Vector3 mao, Vector3 alvo, ControlesPipa c, float dt, bool linhaFixa = true) {
    if (!p.Active) return;
    p.assistActive = true; p.assistTarget = alvo; p.assistSpeed = 11f; p.assistStrength = 8f;
    if (linhaFixa && p.state != EstadoPipa.Recolhendo) p.lineLength = Mathf.Min(p.maxLine, Vector3.Distance(mao, alvo) + 0.3f);
    p.Update(dt, mao, c);
  }

  /// <summary>Se o Jogo não rodou o passo das linhas neste quadro (menu, cena), roda aqui.</summary>
  static void GarantirPasso(int antes, float dt) {
    if (ColisaoLinhas.Passos == antes) { ColisaoLinhas.Passo(dt); RedePipas.Passo(dt); }
  }

  static System.Collections.IEnumerator Rodar(Jogo jogo, Jogador j) {
    var sb = new System.Text.StringBuilder(); int ok = 0, falha = 0;
    void Item(bool passou, string txt) { if (passou) ok++; else falha++; sb.AppendLine((passou ? "OK     " : "FALHA  ") + txt); }
    bool semGravar = PipaVerse.Demo.EstadoDemo.SemGravar;
    PipaVerse.Demo.EstadoDemo.SemGravar = true;
    var pipa = (Pipa)typeof(Jogo).GetField("pipa", F).GetValue(jogo);
    var fEmp = typeof(Jogo).GetField("empinando", F);
    int presasNpc0 = RedePipas.PresasNpc, enroscos0 = ColisaoLinhas.TotalEnroscos;
    int penduradasDoTeste = 0;
    var c0 = new ControlesPipa();
    sb.AppendLine($"teste_pipa_3010 {System.DateTime.Now:dd/MM/yyyy HH:mm:ss} | jogador {j.Posicao:F1} chão={j.grounded} | pipa {pipa.state}");

    // ------------------------------------------------------------------ A. F segurado
    sb.AppendLine("\n== A. F segurado ==");
    if (pipa.state == EstadoPipa.Guardada) {
      TeclaF(true); float t0 = Time.time; bool lancou = false, recolheu = false;
      while (Time.time - t0 < 1.2f) { yield return null; if (pipa.Active) lancou = true; if (pipa.state == EstadoPipa.Recolhendo) recolheu = true; }
      TeclaF(false); yield return null; yield return null;
      if (lancou) Item(!recolheu, $"soltar no F e continuar segurando 1,2 s: não recolheu (estado {pipa.state})");
      else { sb.AppendLine("  (o F não soltou a pipa: não liberada, fora do chão ou sem equipamento — soltando direto pelo código)"); pipa.Lancar(j.PosicaoMao()); fEmp.SetValue(jogo, true); }
    } else if (!pipa.Active) { sb.AppendLine($"  pipa em {pipa.state}: soltando direto"); pipa.Lancar(j.PosicaoMao()); fEmp.SetValue(jogo, true); }
    // dá linha (clique direito simulado) até ter ≥ 30 m
    Jogo.SoltarTeste = true; float td = Time.time;
    while (pipa.Active && pipa.lineLength < 32f && Time.time - td < 15f) yield return null;
    Jogo.SoltarTeste = null;
    yield return new WaitForSeconds(1f);
    if (!pipa.Active) { Item(false, $"a pipa não ficou no ar para o teste do F (estado {pipa.state})"); }
    else {
      float L0 = pipa.lineLength; bool poseRec = false;
      TeclaF(true); float t1 = Time.time;
      while (Time.time - t1 < 1f) { yield return null; if (j.PoseClipe == CarretelNaMao.ClipeRecolher) poseRec = true; }
      float L1 = pipa.lineLength; var estSegurando = pipa.state;
      TeclaF(false); yield return new WaitForSeconds(0.2f);
      var estSolto = pipa.state; float L2 = pipa.lineLength;
      yield return new WaitForSeconds(2f);
      float L3 = pipa.lineLength;
      Item(estSegurando == EstadoPipa.Recolhendo && L0 - L1 > 8f, $"F segurado 1 s: {estSegurando}, linha {L0:F1} → {L1:F1} m (≈ 15 m/s)");
      Item(estSolto == EstadoPipa.Voando, $"soltou o F: estado {estSolto} (esperado Voando)");
      Item(Mathf.Abs(L3 - L2) < 0.6f, $"linha parada depois de soltar: {L2:F2} → {L3:F2} m em 2 s");
      sb.AppendLine($"  pose segurando = recolher? {poseRec} | pose 2 s depois de soltar = {j.PoseClipe} (esperado {CarretelNaMao.ClipeEmpinar}; só com o jogador no chão: {j.grounded})");
      TeclaF(true); float t2 = Time.time;
      while (pipa.Active && Time.time - t2 < 12f) yield return null;
      TeclaF(false); yield return null;
      Item(pipa.state == EstadoPipa.Guardada, $"segurando o F até o fim: {pipa.state} em {Time.time - t2:F1} s");
    }

    // ------------------------------------------------------------------ B. linhas: por baixo enrosca, por cima não atravessa
    sb.AppendLine("\n== B. Linhas ==");
    var vento = new Vento { velocidade = 2f };
    var b0 = j.Posicao + Vector3.up * 120f;
    var HA = b0 + new Vector3(-20f, 0f, 0f); var TA = b0 + new Vector3(20f, 10f, 0f);   // A: ao longo de X, passa em (0, +5, 0)
    var HB = b0 + new Vector3(0f, 0f, -20f);                                             // B: ao longo de Z, cruza A em x = 0, z = 0
    {
      var A = new Pipa(vento, Color.red) { maxLine = 100f }; var B = new Pipa(vento, Color.blue) { maxLine = 100f };
      var comb = new CombateLinha();
      A.Lancar(HA); A.MoverPara(TA); B.Lancar(HB); var TB = b0 + new Vector3(0f, -10f, 20f); B.MoverPara(TB);
      bool enroscou = false; float tEnrosco = -1f, desgasteEnroscada = 0f; Vector3 aNoEnrosco = Vector3.zero; float arrasto = 0f, distMaxEnroscada = 0f;
      float wA0 = 0f, wB0 = 0f;   // desgaste no instante do enrosco (o que veio antes, encostando, não conta)
      float t0 = Time.time;
      while (Time.time - t0 < 9f) {
        float dt = Mathf.Min(Time.deltaTime, 0.05f);
        if (!enroscou || Time.time - tEnrosco < 2f) TB.y = Mathf.Min(TB.y + 4f * dt, b0.y + 30f);   // B sobe por baixo de A
        Pilotar(A, HA, TA, c0, dt); Pilotar(B, HB, TB, c0, dt);
        int antes = ColisaoLinhas.Passos; yield return null; GarantirPasso(antes, dt);
        comb.Update(dt, new[] { A, B });
        if (!enroscou && ColisaoLinhas.Enroscadas(A, B)) { enroscou = true; tEnrosco = Time.time; aNoEnrosco = A.position; wA0 = A.lineWear; wB0 = B.lineWear; }
        if (enroscou && ColisaoLinhas.Enroscadas(A, B)) {
          desgasteEnroscada = Mathf.Max(desgasteEnroscada, A.lineWear - wA0, B.lineWear - wB0);
          wA0 = Mathf.Min(wA0, A.lineWear); wB0 = Mathf.Min(wB0, B.lineWear);   // o desgaste velho cai sozinho; só subida conta
          arrasto = Mathf.Max(arrasto, (A.position - aNoEnrosco).magnitude);
          distMaxEnroscada = Mathf.Max(distMaxEnroscada, ColisaoLinhas.DistanciaEntre(A, B, out _, out _));
        }
      }
      Item(enroscou, $"B passando POR BAIXO de A: enroscou ({(enroscou ? (tEnrosco - t0).ToString("F1") + " s" : "não")})");
      Item(enroscou && distMaxEnroscada < 0.8f, $"enroscadas, as linhas ficam juntas no nó (maior distância {distMaxEnroscada:F2} m)");
      Item(enroscou && arrasto > 0.3f, $"enroscadas se arrastam juntas: a pipa A andou {arrasto:F2} m puxada pela B");
      Item(desgasteEnroscada <= 1e-4f, $"enroscadas, o CombateLinha não desgasta (subida máx do desgaste {desgasteEnroscada:F4})");
      // desenroscar: B recolhe (como F segurado)
      if (enroscou) {
        B.Recolher(); float t1 = Time.time; bool soltou = false;
        while (Time.time - t1 < 5f && B.Active) {
          float dt = Mathf.Min(Time.deltaTime, 0.05f);
          Pilotar(A, HA, TA, c0, dt); Pilotar(B, HB, TB, c0, dt, false);
          int antes = ColisaoLinhas.Passos; yield return null; GarantirPasso(antes, dt);
          if (!ColisaoLinhas.Enroscadas(A, B)) { soltou = true; break; }
        }
        Item(soltou && Time.time - t1 <= ColisaoLinhas.DESENROSCA_PUXANDO + 1f, $"recolhendo a B: desenroscou em {Time.time - t1:F1} s (regra: {ColisaoLinhas.DESENROSCA_PUXANDO:0} s puxando)");
        B.PararRecolher();
      }
      A.Destruir(); B.Destruir();
    }
    yield return null;
    {
      var C = new Pipa(vento, Color.red) { maxLine = 100f }; var D = new Pipa(vento, Color.blue) { maxLine = 100f };
      var comb = new CombateLinha();
      C.Lancar(HA); C.MoverPara(TA); D.Lancar(HB); var TD = b0 + new Vector3(0f, 30f, 20f); D.MoverPara(TD);
      bool enroscou = false, atravessou = false, cortou = false; float minDist = float.MaxValue, desgaste = 0f; int ladoAntes = 0;
      float t0 = Time.time;
      while (Time.time - t0 < 9f && C.Active && D.Active) {
        float dt = Mathf.Min(Time.deltaTime, 0.05f);
        TD.y = Mathf.Max(TD.y - 4f * dt, b0.y - 10f);   // D desce por cima de C
        Pilotar(C, HA, TA, c0, dt); Pilotar(D, HB, TD, c0, dt);
        int antes = ColisaoLinhas.Passos; yield return null; GarantirPasso(antes, dt);
        foreach (var ev in comb.Update(dt, new[] { C, D })) if (ev.corte) cortou = true;
        desgaste = Mathf.Max(desgaste, C.lineWear, D.lineWear);
        if (ColisaoLinhas.Enroscadas(C, D)) enroscou = true;
        float d = ColisaoLinhas.DistanciaEntre(C, D, out var pc, out var pd);
        if (d < 1.5f) {
          minDist = Mathf.Min(minDist, d);
          int lado = pd.y >= pc.y ? 1 : -1;
          if (ladoAntes != 0 && lado != ladoAntes && d > 0.02f) atravessou = true;
          ladoAntes = lado;
        }
      }
      Item(!enroscou, "D passando POR CIMA de C: não enroscou");
      Item(!atravessou, $"por cima: as linhas não se atravessaram (D ficou por cima; menor distância {(minDist < 1e6f ? minDist.ToString("F3") : "—")} m)");
      Item(cortou || desgaste > 0f, $"por cima o corte segue valendo (CombateLinha: desgaste máx {desgaste:F3}, cortou={cortou})");
      C.Destruir(); D.Destruir();
    }

    // ------------------------------------------------------------------ C. pipa batendo no poste
    sb.AppendLine("\n== C/D. Postes e fios ==");
    float tw = Time.time; while (!RedePipas.Pronta && Time.time - tw < 30f) { int antes = ColisaoLinhas.Passos; yield return null; GarantirPasso(antes, Time.deltaTime); }
    Item(RedePipas.Pronta && RedePipas.Postes > 0 && RedePipas.TrechosFio > 0, $"rede lida: {RedePipas.Postes} postes, {RedePipas.TrechosFio} trechos de fio");
    if (RedePipas.MaisPerto(j.Posicao, true, out var pA, out var pB, out _)) {
      float alt = Mathf.Min(pB.y - 1f, pA.y + 6f);
      var eixoP = new Vector3(pA.x, alt, pA.z);
      // um lado sem nada entre a mão e o poste (o primeiro colisor no caminho é o próprio poste)
      Vector3 lado = Vector3.right; bool achou = false;
      for (int k = 0; k < 16 && !achou; k++) {
        var dd = Quaternion.Euler(0f, k * 22.5f, 0f) * Vector3.forward;
        var de = eixoP + dd * 14f;
        if (Physics.CheckSphere(de, 0.8f, Tri.MascaraCenario, QueryTriggerInteraction.Ignore)) continue;
        if (Physics.Linecast(de, eixoP, out var h, Tri.MascaraCenario, QueryTriggerInteraction.Ignore) && !RedePipas.EhPoste(h.collider)) continue;
        lado = dd; achou = true;
      }
      sb.AppendLine($"  poste mais perto: pé {pA:F1}, topo {pB.y:F1}; teste a {alt:F1} m, lado livre={achou}");
      var mao = eixoP + lado * 14f; var alvo = eixoP - lado * 14f;
      var P = new Pipa(vento, Color.green) { maxLine = 100f };
      P.Lancar(mao); P.MoverPara(eixoP + lado * 4f);
      int presas0 = RedePipas.PresasNpc, pend0 = RedePipas.Penduradas;
      float t0 = Time.time;
      while (P.Active && Time.time - t0 < 6f) { float dt = Mathf.Min(Time.deltaTime, 0.05f); Pilotar(P, mao, alvo, c0, dt); int antes = ColisaoLinhas.Passos; yield return null; GarantirPasso(antes, dt); }
      bool presa = RedePipas.PresasNpc > presas0;
      if (presa) penduradasDoTeste++;
      Item(presa && P.state == EstadoPipa.Guardada, $"pipa contra o poste: presa={presa} ({RedePipas.UltimoMotivo}), estado {P.state} (NPC: volta para a mão)");
      yield return new WaitForSeconds(2.5f);
      if (presa) {
        var pend = RedePipas.UltimaPendurada; var eixoXZ = new Vector2(pA.x, pA.z);
        Item(Vector2.Distance(new Vector2(pend.x, pend.z), eixoXZ) < 3f && pend.y > pA.y + 1f, $"pendurada no poste: {pend:F1} (pé do poste {pA:F1}), penduradas {pend0} → {RedePipas.Penduradas}");
      }
      P.Destruir();
    } else Item(false, "nenhum poste lido perto do jogador");

    // ------------------------------------------------------------------ D. linha passando pelo fio
    if (RedePipas.MaisPerto(j.Posicao, false, out var fA, out var fB, out float rf)) {
      var M = (fA + fB) * 0.5f; var ao = fB - fA; ao.y = 0f; ao = ao.sqrMagnitude > 1e-4f ? ao.normalized : Vector3.right;
      var perp = Vector3.Cross(Vector3.up, ao);
      var mao = M + perp * 12f + Vector3.down * 3f; var alvo = M - perp * 12f + Vector3.up * 3f;   // a linha mão → pipa passa pelo meio do fio
      sb.AppendLine($"  fio mais perto: meio {M:F1}, raio do feixe {rf:F2} m");
      var Q = new Pipa(vento, Color.yellow) { maxLine = 100f };
      Q.Lancar(mao); Q.MoverPara(alvo);
      int presas0 = RedePipas.PresasNpc;
      float t0 = Time.time;
      while (Q.Active && Time.time - t0 < 4f) { float dt = Mathf.Min(Time.deltaTime, 0.05f); Pilotar(Q, mao, alvo, c0, dt); int antes = ColisaoLinhas.Passos; yield return null; GarantirPasso(antes, dt); }
      bool presa = RedePipas.PresasNpc > presas0;
      if (presa) penduradasDoTeste++;
      Item(presa, $"linha passando pelo fio: presa={presa} ({RedePipas.UltimoMotivo}) em {Time.time - t0:F1} s, estado {Q.state}");
      if (presa) {
        Q.Lancar(mao);
        Item(Q.state == EstadoPipa.Guardada, $"NPC que perdeu a pipa não solta outra antes de {Pipa.RELANCAR_NPC:0} s (estado {Q.state})");
      }
      Q.Destruir();
    } else Item(false, "nenhum fio lido perto do jogador");

    // ------------------------------------------------------------------ E. custo e números do mundo
    sb.AppendLine("\n== E. Custo e mundo ==");
    var rec = Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Scripts, "PV.LinhasRede");
    double soma = 0; int n = 0; long pior = 0;
    for (int i = 0; i < 120; i++) { yield return null; if (rec.Valid && rec.LastValue > 0) { soma += rec.LastValue; n++; pior = System.Math.Max(pior, rec.LastValue); } }
    rec.Dispose();
    int ativas = 0; foreach (var p in Pipa.Todas) if (p.Active) ativas++;
    sb.AppendLine(n > 0 ? $"  PV.LinhasRede: média {soma / n / 1e6:F3} ms por quadro, pior {pior / 1e6:F3} ms ({n} quadros)" : "  PV.LinhasRede: sem leitura do Profiler (marcador não gravou)");
    sb.AppendLine($"  pipas no mundo {Pipa.Todas.Count} (no ar {ativas}); pares enroscados agora {ColisaoLinhas.ParesEnroscados}; enroscos durante o teste {ColisaoLinhas.TotalEnroscos - enroscos0}");
    sb.AppendLine($"  NPCs que perderam pipa no poste/fio durante o teste (fora as do teste): {RedePipas.PresasNpc - presasNpc0 - penduradasDoTeste}; penduradas no mundo {RedePipas.Penduradas}/{RedePipas.MAX_PENDURADAS}");

    RedePipas.RemoverMaisNovas(penduradasDoTeste);   // as do teste saem (as do jogo ficam)
    PipaVerse.Demo.EstadoDemo.SemGravar = semGravar;
    sb.Insert(0, $"RESUMO: {ok} OK, {falha} FALHA\n");
    System.IO.File.WriteAllText(LOG, sb.ToString());
    Debug.Log("[teste_pipa_3010] " + ok + " OK, " + falha + " FALHA → " + LOG);
  }
}
