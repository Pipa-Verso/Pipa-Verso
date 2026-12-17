// 11/11/2026 (agente 2A-reu-codigo): teste em PLAY do réu (JogoReu.cs / ReuPipa / ReuFisica). Para o COORDENADOR rodar (com a
// trava, save copiado, sem_gravar.cs antes do play_on.cs, fundo_on.cs etc., como em tools/AGENTES_REGRAS_20-10.md).
// Roda numa corrotina no Jogo e escreve em tools/reu/teste_play.txt (ler com: cat). Fotos (ScreenCapture da câmera do jogo, sem
// câmera própria) em tools/reu/fotos_play/.
//  Parte 1 — pipa de NPC: uma pipa de teste (dona "Teste NPC") passa a linha num cabo de verdade e enrosca; o jogador vai para 12 m
//            do cabo, a câmera olha para a pipa: confere o aviso "E  jogar réu", joga (até 6 tentativas), fotografa cada fase
//            (girando, no ar, enroscado, puxando, pipa na mão) e confere: pipa saiu do fio, "Pipa achada de Teste NPC" no equipamento.
//  Parte 2 — pipa do jogador: a pipa do jogador enrosca no mesmo cabo (vai "para o poste" no equipamento, com o "E resgatar" no pé
//            do poste); réu; confere que ela voltou (bag/equipada), RASGADA (reu_config resgatadaRasga=true) e sem o resgate do poste.
// ARG: "tudo" (padrão), "npc" ou "jogador". No fim o jogador volta para onde estava. DEVOLVER O SAVE depois (o teste mexe na bag).
using System.Collections; using System.IO; using System.Linq; using System.Reflection; using UnityEngine; using UnityEngine.AI; using PipaVerse; using PipaVerse.Demo;
public static class Script {
  const string ARQ = "D:/Pipa Verse/Pipa-Verse/tools/reu/teste_play.txt";
  const string FOTOS = "D:/Pipa Verse/Pipa-Verse/tools/reu/fotos_play/";
  const string ARG = "@ARG@";
  static readonly BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
  static void Log(string s) { File.AppendAllText(ARQ, s + "\n"); }
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    Directory.CreateDirectory(FOTOS); File.WriteAllText(ARQ, "início " + System.DateTime.Now + "\n");
    var j = Object.FindFirstObjectByType<Jogo>(); j.StartCoroutine(Tudo(j));
    return "teste do réu começou (ler tools/reu/teste_play.txt)";
  }
  static Vector3 Nav(Vector3 p, float raio = 6f) => NavMesh.SamplePosition(p, out var h, raio, NavMesh.AllAreas) ? h.position : new Vector3(float.NaN, 0, 0);
  static bool Ok(Vector3 p) => !float.IsNaN(p.x);
  static IEnumerator SemCartao() {
    var hud = Object.FindFirstObjectByType<PipaVerse.UI.HudUI>();
    var f = typeof(PipaVerse.UI.HudUI).GetField("start", F);
    while (true) { var st = f?.GetValue(hud) as Component; if (st != null) st.gameObject.SetActive(false); yield return null; }
  }
  static void Foto(string nome) { ScreenCapture.CaptureScreenshot(FOTOS + nome + ".png"); Log($"  foto {FOTOS}{nome}.png"); }

  /// <summary>Câmera do jogo (CameraRig) olhando para o ponto.</summary>
  static void Olhar(Jogo j, Jogador jog, Vector3 alvo) {
    var rig = (CameraRig)typeof(Jogo).GetField("rig", F).GetValue(j);
    var pe = jog.Posicao; float dx = alvo.x - pe.x, dz = alvo.z - pe.z;
    rig.yaw = Mathf.Atan2(dx, -dz);
    rig.pitch = Mathf.Atan2(alvo.y - (pe.y + 1.62f), Mathf.Sqrt(dx * dx + dz * dz)) * 0.95f;
    var d = alvo - pe; d.y = 0; jog.facing = Tri.YawDe(d); jog.transform.rotation = Tri.Rot(jog.facing);
  }

  static IEnumerator Tudo(Jogo j) {
    var jog = (Jogador)typeof(Jogo).GetField("jogador", F).GetValue(j);
    var vento = (Vento)typeof(Jogo).GetField("vento", F).GetValue(j);
    var pipa = (Pipa)typeof(Jogo).GetField("pipa", F).GetValue(j);
    var estado = (EstadoDemo)typeof(Jogo).GetField("estado", F).GetValue(j);
    var inicio = jog.Posicao;
    j.StartCoroutine(SemCartao());
    // ---- vão de cabo mais perto com chão (NavMesh) a 12 m do lado
    var fia = GameObject.Find("ReeloCityBairros/RedeEletrica/RE_Fiacao");
    if (fia == null) { Log("sem RE_Fiacao"); yield break; }
    Vector3 W = default, eixo = default, H = default; bool achou = false; float melhor = float.MaxValue;
    foreach (Transform t in fia.transform) {
      var r = t.GetComponentInChildren<Renderer>(); if (r == null) continue;
      var c = r.bounds.center; float d = Vector3.Distance(c, jog.Posicao); if (d > melhor || d > 500f) continue;
      if (!ObstaculosPipa.Toca(c + Vector3.up * 3f, c - Vector3.up * 3f, 0.6f, out var pw, out var ex)) continue;
      if (Mathf.Abs(ex.y) > 0.7f) continue;
      var perp = Vector3.Cross(Vector3.up, ex).normalized;
      var h = Nav(pw + perp * 12f - Vector3.up * (pw.y - 0.5f), 3f); if (!Ok(h)) continue;
      var olho = h + Vector3.up * 1.62f; var dv = pw - olho;
      if (Physics.Raycast(olho, dv.normalized, dv.magnitude - 0.5f, Tri.MascaraCenario, QueryTriggerInteraction.Ignore)) continue;
      melhor = d; W = pw; eixo = ex; H = h; achou = true;
    }
    if (!achou) { Log("não achei vão de cabo com chão e linha de visão a 12 m"); yield break; }
    Log($"cabo em {W:F1} (altura {W.y - H.y:F1} m do chão), jogador em {H:F1} ({Vector3.Distance(new Vector3(W.x, 0, W.z), new Vector3(H.x, 0, H.z)):F1} m)");
    if (ARG != "jogador") yield return Parte(j, jog, vento, pipa, estado, W, H, false);
    if (ARG != "npc") yield return Parte(j, jog, vento, pipa, estado, W, H, true);
    jog.Teleportar(inicio);
    Log($"contagens: arremessos {Jogo.ReuArremessos}, acertos {Jogo.ReuAcertos}, erros {Jogo.ReuErros}, resgatadas {Jogo.ReuResgatadas}");
    Log("FIM " + System.DateTime.Now);
  }

  /// <summary>Faz uma pipa (de teste ou a do jogador) enroscar pela linha no cabo e devolve a pendurada.</summary>
  static IEnumerator Enroscar(Pipa k, Vector3 W, Vector3 H, System.Action<Pipa> pronta) {
    var mao = H + Vector3.up * 1.3f; var c0 = new ControlesPipa();
    Vector3 K1 = mao + (W + Vector3.up * 2.5f - mao) * 2.2f, K2 = mao + (W - Vector3.up * 2.5f - mao) * 2.2f;
    k.Lancar(mao); k.position = K1; k.lineLength = Vector3.Distance(mao, K1);
    for (float t = 0f; t < 1.2f && k.Active; t += Time.fixedDeltaTime) {
      var K = Vector3.Lerp(K1, K2, t / 1.2f); k.position = K; k.velocity = Vector3.zero; k.lineLength = Vector3.Distance(mao, K);
      k.Update(Time.fixedDeltaTime, mao, c0);
      yield return new WaitForFixedUpdate();
    }
    pronta(k.UltimaEnroscada);
  }

  static IEnumerator Parte(Jogo j, Jogador jog, Vento vento, Pipa pipa, EstadoDemo estado, Vector3 W, Vector3 H, bool doJogador) {
    string tag = doJogador ? "jogador" : "npc";
    Log($"==== parte {(doJogador ? "2: pipa do JOGADOR" : "1: pipa de NPC")}");
    jog.Teleportar(H); yield return new WaitForSeconds(1f);
    Pipa presa = null; Pipa teste = null;
    int achadasAntes = estado.equip.itens.Count(i => i.tipo == "pipa" && i.nome == "Pipa achada de Teste NPC");
    if (doJogador) {
      if (Equip.PipaEquipada(estado.equip) == null) { Log("  jogador sem pipa equipada: parte 2 pulada"); yield break; }
      yield return Enroscar(pipa, W, H, p => presa = p);
      yield return null;
      var noPoste = Equip.NoPoste(estado.equip).ToList();
      Log($"  pipa do jogador enroscou: {(presa != null && presa.Enroscada ? "SIM" : "NÃO")}; itens 'no poste' no equipamento: {noPoste.Count}");
    } else {
      teste = new Pipa(vento, new Color(0.95f, 0.45f, 0.1f)) { owner = "Teste NPC" };
      yield return Enroscar(teste, W, H, p => presa = p);
      Log($"  pipa de teste enroscou: {(presa != null && presa.Enroscada ? "SIM" : "NÃO")}; penduradas {PipasEnroscadas.Quantas}");
    }
    if (presa == null || !presa.Enroscada) { teste?.Destruir(); yield break; }
    yield return new WaitForSeconds(3f);   // assenta pendurada
    var no = presa.PontoPreso.Value;
    Log($"  nó da pipa no cabo {no:F2}; pipa {presa.position:F2}");
    bool ok = false;
    for (int tent = 1; tent <= 6 && !ok; tent++) {
      Olhar(j, jog, Vector3.Lerp(no, presa.position, 0.3f)); yield return new WaitForSeconds(0.6f);
      Olhar(j, jog, Vector3.Lerp(no, presa.position, 0.3f)); yield return null;
      var alvo = j.PipaParaReu(out var mira);
      Log($"  tentativa {tent}: aviso 'E  jogar réu' {(alvo == presa ? "APARECEU" : alvo == null ? "NÃO apareceu" : "apareceu para OUTRA pipa")}; mira a {Vector3.Distance(mira, no):F2} m do nó");
      if (tent == 1) Foto($"{tag}_0_aviso");
      if (alvo == null) alvo = presa;
      if (!j.JogarReu(alvo, mira)) { Log("  JogarReu recusou (ver o aviso na tela)"); Foto($"{tag}_recusou"); break; }
      var f = j.ReuAtual.Fisica; var fase = FaseReu.Nenhuma; float t0 = Time.time; bool fG = false, fV = false, fE = false, fP = false;
      string fases = "";
      while (j.ReuEmAndamento && Time.time - t0 < 30f) {
        if (f.Fase != fase) { fase = f.Fase; fases += $"{fase}@{Time.time - t0:F2} "; }
        if (tent <= 2) {
          if (!fG && f.Fase == FaseReu.Girar && f.TempoNaFase > 0.9f) { fG = true; Foto($"{tag}_t{tent}_1_girando"); }
          if (!fV && f.Fase == FaseReu.Voo && f.TempoNaFase > 0.4f) { fV = true; Foto($"{tag}_t{tent}_2_no_ar"); }
          if (!fE && f.Fase == FaseReu.Enroscou && f.TempoNaFase > 0.3f) { fE = true; Foto($"{tag}_t{tent}_3_enroscado"); }
          if (!fP && f.Fase == FaseReu.Puxar && f.PuxandoPipa && Vector3.Distance(f.NoPipa, jog.Posicao) < 6f) { fP = true; Foto($"{tag}_t{tent}_4_puxando"); }
        }
        yield return null;
      }
      Log($"  tentativa {tent}: {Jogo.ReuUltimo} em {Time.time - t0:F2} s; fases {fases}; folgas pedra×corpo {f.MinPedraCorpo * 1000f:F0} mm, pedra×chão girando {f.MinPedraChaoGiro * 1000f:F0} mm, pedra×fio {f.MinPedraFio * 1000f:F1} mm; congelado={jog.congelado}");
      ok = Jogo.ReuUltimo == "acertou" || Jogo.ReuUltimo == "caiu perto";
      yield return new WaitForSeconds(ok ? 0.8f : 0.5f);
      if (ok) Foto($"{tag}_5_pipa_na_mao");
    }
    Log($"  pipa ainda no fio: {(presa.Enroscada ? "SIM (falhou)" : "não")}; penduradas {PipasEnroscadas.Quantas}");
    if (doJogador) {
      var eq = Equip.PipaEquipada(estado.equip);
      Log($"  pipa equipada: {(eq != null ? eq.nome + " local=" + eq.local + " rasgada=" + eq.rasgada : "NENHUMA")}; itens no poste {Equip.NoPoste(estado.equip).Count()}; 'resgatar a pipa' no mundo: {Interativo.Todos.Count(i => i != null && i.rotulo == "resgatar a pipa")}");
    } else {
      int achadas = estado.equip.itens.Count(i => i.tipo == "pipa" && i.nome == "Pipa achada de Teste NPC");
      var it = estado.equip.itens.LastOrDefault(i => i.tipo == "pipa" && i.nome == "Pipa achada de Teste NPC");
      Log($"  'Pipa achada de Teste NPC' no equipamento: {achadasAntes} → {achadas}{(it != null ? $" (local {it.local}, nível {it.nivel}, origem {it.origem})" : "")}");
      teste?.Destruir();
    }
  }
}
