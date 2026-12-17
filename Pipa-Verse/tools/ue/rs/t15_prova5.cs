// t15 RODADA 5 (13/11, só prova; nada a aplicar). Fase E: às 10h ainda 4 parados fora = a família do Piquenique_3, cujo lugar
// (742,9; 53,4 na ReeloCity.unity) fica a 17–22 m da câmera com o jogador parado em (735; 36): dentro dos 25 m de
// distanciaSumir, VistaCamera.Escondido dá false olhando para QUALQUER lado — a regra 'ninguém aparece a menos de 25 m' segurou a
// volta (a rodada3 está certa). Agora, enquanto a câmera olha para fora (7h e 10h), o jogador vai para LONGE (705; 36), a ~40 m do
// piquenique, e volta ao ponto de ver para contar. Também lista cada parado ainda fora (estado, distância do lugar à câmera, escondido?).
// t15 RODADA 3 (cópia da prova2, saída em rodada3/; confere a volta de manhã depois da correção) — era RODADA 2 (12/11/2026, NPCs à noite) — PROVA dentro de um Play já aberto com a cidade carregada (não entra/sai do Play,
// não grava .cs, não troca o save). Rodar SÓ depois do rodada2/aplicar.sh (RecolherNoite sem o bloqueio da missão da campanha).
// Antes: db_modo_livre.cs + fechar_dialogo.cs (ORDEM.txt). Com diálogo aberto a prova ABORTA (diálogo congela o recolher de
// propósito). Para valer no estado real do Eduardo (save em cap01/1.2 = MotorHistoria.EmMissao=True o tempo todo), a prova LIGA
// EmMissao=True durante o teste (o db_modo_livre desliga) e devolve o valor de antes no FIM.
// Diferenças da prova 1 (que falhou com fração 0,00): registra POR QUE estaria congelado (EmMissao, EmCena, MundoLivreParaCaes,
// RecolherNoite.Congelado) e SEGURA a hora (DefinirHora a cada 1 s) — a noite nova (t33) dura 5 min reais e a prova 1 andou
// 23h→5h sozinha. Leva ~5 min; nada de outra prova ao mesmo tempo (a prova 1 foi atropelada pela t32 e pela t36, que levou o
// jogador para o Centro). Andamento: tools/agentes_12-11/t15_npcs_noite/rodada3/prova3.txt (última linha FIM).
using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic; using System.Reflection;
public static class Script {
  const string P = "D:/Pipa Verse/Pipa-Verse/tools/agentes_12-11/t15_npcs_noite/rodada5/";
  static readonly Vector3 C = new Vector3(775f, 0f, 36f); const float R = 110f;
  static readonly Vector3 DE = new Vector3(735f, 0f, 36f), VER = new Vector3(785f, 0f, 36f), FORA = new Vector3(690f, 0f, 36f), LONGE = new Vector3(705f, 0f, 36f);
  static double t0, tHora; static int passo; static float horaAntes; static float? horaFixa; static Vector3? olhar; static MethodInfo mi; static PipaVerse.Jogo jogo;
  static void Log(string s) { System.IO.File.AppendAllText(P + "prova5.txt", System.DateTime.Now.ToString("HH:mm:ss") + " " + s + "\n"); }

  static string Estado() {
    var pc = typeof(PipaVerse.RecolherNoite).GetProperty("Congelado", BindingFlags.Static | BindingFlags.Public);
    string cong = pc == null ? "SEM (rodada2 NÃO aplicada)" : pc.GetValue(null).ToString();
    return $"EmMissao={PipaVerse.Historia.MotorHistoria.EmMissao} EmCena={PipaVerse.Historia.MotorHistoria.EmCena} " +
           $"MundoLivreParaCaes={(jogo != null && jogo.MundoLivreParaCaes)} ChuvaPopulacao.Bloqueado={PipaVerse.GTA4.ChuvaPopulacao.Bloqueado} RecolherNoite.Congelado={cong}";
  }

  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    jogo = Object.FindFirstObjectByType<PipaVerse.Jogo>(); if (jogo == null) return "sem Jogo (cidade não carregada)";
    if (PipaVerse.RecolherNoite.Instancia == null) return "sem RecolherNoite na cena";
    var dlg = typeof(PipaVerse.Jogo).GetField("dialogo", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public)?.GetValue(jogo) as PipaVerse.Demo.Dialogo;
    if (dlg != null && dlg.Ativo) return "ABORTADO: diálogo aberto (rode fechar_dialogo.cs e confira aberto=False)";
    emMissaoAntes = (bool)(fEmMissao?.GetValue(null) ?? false); avisouDialogo = false;
    mi = typeof(PipaVerse.Jogo).GetMethod("ConferirOlhar", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
    horaAntes = PipaVerse.CicloDiaNoite.Hora; System.IO.Directory.CreateDirectory(P + "fotos"); System.IO.File.WriteAllText(P + "prova5.txt", "");
    Log($"início: hora {horaAntes:F2} | {Estado()}");
    var jog = PipaVerse.Jogador.Atual; var p = new Vector3(DE.x, 200f, DE.z);
    if (Physics.Raycast(p, Vector3.down, out var h, 400f, PipaVerse.Tri.MascaraCenario, QueryTriggerInteraction.Ignore)) p.y = h.point.y + 0.05f;
    jog.Teleportar(p);
    Cartao(true);   // tira o cartão "Clique para jogar" do meio das fotos (cobriu o centro de todas as fotos da Fase B)
    PipaVerse.RecolherNoite.Ativo = false; Hora(10f); olhar = VER;
    passo = 0; t0 = EditorApplication.timeSinceStartup; tHora = 0; EditorApplication.update -= T; EditorApplication.update += T;
    return "prova5 t15 rodando (~5 min) — ver " + P + "prova5.txt (FIM no fim). Não rodar outra prova até o FIM.";
  }

  static readonly FieldInfo fEmMissao = typeof(PipaVerse.Historia.MotorHistoria).GetField("emMissao", BindingFlags.Static | BindingFlags.NonPublic);
  static bool emMissaoAntes, avisouDialogo;
  static void EmMissao(bool v) { fEmMissao?.SetValue(null, v); }
  static readonly FieldInfo fRev = typeof(PipaVerse.Jogo).GetField("revisaoFotos", BindingFlags.Instance | BindingFlags.NonPublic);
  static void Cartao(bool esconder) { if (fRev != null && jogo != null) fRev.SetValue(jogo, esconder); }
  static void Ir(Vector3 alvo) { var p = new Vector3(alvo.x, 200f, alvo.z);
    // chão de verdade (y < 1,5 m): se o ponto LONGE cair em telhado/obstáculo, tenta 5 m mais perto do campo (até 715, ainda > 25 m do piquenique)
    for (int k = 0; k < 3; k++) { var q = new Vector3(alvo.x + (alvo == LONGE ? 5f * k : 0f), 200f, alvo.z);
      if (Physics.Raycast(q, Vector3.down, out var h, 400f, PipaVerse.Tri.MascaraCenario, QueryTriggerInteraction.Ignore)) { q.y = h.point.y + 0.05f; p = q; if (q.y < 1.5f) break; } }
    PipaVerse.Jogador.Atual.Teleportar(p); Log($"   jogador → ({p.x:F0}; {p.y:F2}; {p.z:F0})"); }
  static void ForaLista(string rot) {
    var ri = PipaVerse.RecolherNoite.Instancia; if (ri == null) return; const BindingFlags B = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    var lst = typeof(PipaVerse.RecolherNoite).GetField("parados", B)?.GetValue(ri) as System.Collections.IEnumerable; if (lst == null) { Log("   (sem lista de parados)"); return; }
    var cam = Camera.main; var linhas = new List<string>();
    foreach (var o in lst) { var t = o.GetType(); var est = t.GetField("estado", B).GetValue(o).ToString(); if (est == "Ficando") continue;
      var go = t.GetField("go", B).GetValue(o) as GameObject; var casa = (Vector3)t.GetField("casa", B).GetValue(o);
      float dc = cam != null ? Vector3.Distance(cam.transform.position, casa) : -1f;
      linhas.Add($"{(go != null ? go.name : "?")} [{est}] lugar ({casa.x:F0}; {casa.z:F0}) a {dc:F0} m da câmera, escondido={PipaVerse.GTA4.VistaCamera.Escondido(casa, PipaVerse.AjustesNoitePopulacao.Atual.distanciaSumir)}"); }
    Log($"   parados fora ({rot}): {linhas.Count}" + (linhas.Count > 0 ? " → " + string.Join(" | ", linhas.Take(12)) : "")); }
  static void Hora(float? h) { horaFixa = h; if (h.HasValue) PipaVerse.CicloDiaNoite.DefinirHora(h.Value); }

  static int Conta(string rot) {
    var jog = PipaVerse.Jogador.Atual; int emp = 0, par = 0, ped = 0, out_ = 0, bich = 0; var vistos = new HashSet<Transform>(); var nomes = new List<string>();
    foreach (var an in Object.FindObjectsByType<Animator>(FindObjectsSortMode.None)) {
      if (!an.isActiveAndEnabled) continue;
      var d = an.transform.position - C; d.y = 0; if (d.magnitude > R) continue;
      if (!an.GetComponentsInChildren<SkinnedMeshRenderer>().Any(x => x.enabled && x.gameObject.activeInHierarchy)) continue;
      if (jog != null && an.transform.IsChildOf(jog.transform)) continue;
      Transform dono = an.transform; for (var t = an.transform; t != null; t = t.parent) if (t.GetComponent<PipaVerse.Morador>() != null || t.name.StartsWith("Empinador_")) { dono = t; break; }
      if (!vistos.Add(dono)) continue;
      if (an.isHuman) { var mo = dono.GetComponent<PipaVerse.Morador>();
        if (dono.name.StartsWith("Empinador_")) emp++; else if (mo != null && mo.info != null && mo.info.kind == "parado") par++; else if (mo != null) ped++; else out_++;
        nomes.Add(dono.name); }
      else bich++;
    }
    int gente = emp + par + ped + out_;
    var jp = jog != null ? jog.Posicao : Vector3.zero;
    Log($"[{rot}] hora {PipaVerse.CicloDiaNoite.Hora:F2} noite {PipaVerse.CicloDiaNoite.Noite:F2} RecolherNoite={(PipaVerse.RecolherNoite.Ativo ? "LIGADO" : "desligado")} fração {PipaVerse.RecolherNoite.Fracao:F2} | " +
        $"Campão r{R:F0} m: GENTE {gente} (empinando {emp}, parados {par}, pedestres {ped}, outros {out_}) BICHOS {bich} | fora: empinadores {PipaVerse.RecolherNoite.EmpinadoresFora}, " +
        $"parados {PipaVerse.RecolherNoite.ParadosFora}, cães nos lugares {PipaVerse.RecolherNoite.CaesNosLugares} | jogador ({jp.x:F0}; {jp.z:F0})");
    Log("   estado: " + Estado());
    Log("   gente: " + string.Join(", ", nomes));
    return gente;
  }
  static void Foto(string n) { ScreenCapture.CaptureScreenshot(P + "fotos/" + n + ".png"); Log("foto " + P + "fotos/" + n + ".png"); }

  static int dia, noiteAntes, noiteDepois, manha, diaVolta;
  // linha do tempo (s)
  static readonly (double t, System.Action a)[] Roteiro = {
    (10,  () => { dia = Conta("DIA 10h"); Foto("t15r5_1_dia"); }),
    (12,  () => { Hora(23f); }),
    (45,  () => { noiteAntes = Conta("NOITE 23h ANTES (RecolherNoite desligado = como era)"); Foto("t15r5_2_noite_antes"); }),
    (46,  () => { EmMissao(true); Log("   missão da campanha LIGADA (EmMissao=True, como no save do Eduardo) | " + Estado()); }),
    (47,  () => { PipaVerse.RecolherNoite.Ativo = true; }),
    (80,  () => { Conta("NOITE 23h +33 s (recolhendo a pipa / indo embora)"); Foto("t15r5_3_noite_indo"); }),
    (140, () => { Conta("NOITE 23h +93 s"); olhar = FORA; }),                 // vira a câmera: quem ainda anda some fora da vista
    (175, () => { olhar = VER; }),
    (183, () => { noiteDepois = Conta("NOITE 23h DEPOIS (novo)"); Foto("t15r5_4_noite_depois"); }),
    (186, () => { Hora(7f); Ir(LONGE); olhar = FORA; }),
    (222, () => { ForaLista("7h, longe olhando para fora"); Ir(DE); }),
    (225, () => { olhar = VER; }),
    (233, () => { manha = Conta("MANHÃ 7h (metade voltando, fora da vista)"); Foto("t15r5_5_manha_7h"); }),
    (236, () => { Hora(10f); Ir(LONGE); olhar = FORA; }),
    (282, () => { ForaLista("10h, longe olhando para fora"); Ir(DE); }),
    (285, () => { olhar = VER; }),
    (293, () => { diaVolta = Conta("DIA 10h de volta"); ForaLista("10h de volta, no ponto de ver"); Foto("t15r5_6_dia_volta"); }),
    (296, () => {
      Hora(null); PipaVerse.CicloDiaNoite.DefinirHora(horaAntes); PipaVerse.RecolherNoite.Ativo = true; Cartao(false); EmMissao(emMissaoAntes);
      var jf = PipaVerse.Jogador.Atual.Posicao; Log($"jogador termina em chão seco do Campão ({jf.x:F1}; {jf.y:F2}; {jf.z:F1}); EmMissao devolvido = {emMissaoAntes}");
      Log($"RESUMO (Campão r{R:F0} m, gente): dia {dia} | noite antes {noiteAntes} | noite depois {noiteDepois} | manhã 7h {manha} | dia de volta {diaVolta}. " +
          "Critério do pedido: noite depois ≤ 2 parados/empinando (+ pedestres de passagem), cães > 0, dia de volta ≈ dia, parados fora às 10h = 0.");
      Log("FIM (hora devolvida " + horaAntes.ToString("F2") + ", RecolherNoite ligado)"); }),
  };

  static void T() {
    if (!Application.isPlaying) { EditorApplication.update -= T; Log("FIM (saiu do Play no meio)"); return; }
    var dl = typeof(PipaVerse.Jogo).GetField("dialogo", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public)?.GetValue(jogo) as PipaVerse.Demo.Dialogo;
    if (dl != null && dl.Ativo && passo < Roteiro.Length && !avisouDialogo) { avisouDialogo = true; Log("AVISO: diálogo abriu no meio da prova (passo " + passo + ") — números deste trecho não valem"); }
    double t = EditorApplication.timeSinceStartup - t0;
    if (horaFixa.HasValue && t - tHora >= 1.0) { tHora = t; PipaVerse.CicloDiaNoite.DefinirHora(horaFixa.Value); }   // segura a hora (noite de 5 min)
    if (olhar.HasValue && mi != null && jogo != null) { var j = PipaVerse.Jogador.Atual; mi.Invoke(jogo, new object[] { new Vector3(olhar.Value.x, j.Posicao.y + 1.2f, olhar.Value.z), false, 0f }); }
    while (passo < Roteiro.Length && t >= Roteiro[passo].t) { try { Roteiro[passo].a(); } catch (System.Exception e) { Log("erro passo " + passo + ": " + e.Message); } passo++; }
    if (passo >= Roteiro.Length) { EditorApplication.update -= T; olhar = null; }
  }
}
