using UnityEngine; using System.Collections; using System.Reflection; using System.Text; using System.Linq;
using UnityEngine.InputSystem; using UnityEngine.InputSystem.LowLevel;
// t26_prova2 (12/11/2026, rodada 2): roda DENTRO de um Play já aberto com a cidade carregada (não entra/sai do Play, não grava nada,
// não troca o save). Elevador das 12 torres = E na porta → corte direto para o topo e volta.
// Por que a prova 1 foi inválida: o E simulado (InputState.Change no onBeforeUpdate) só "pegou" em 3 de 26 apertos — o HUD mostrava
// "E subir para o topo do prédio" (foto t26_T8_1) e nada acontecia; em T3/T5 o jogador subiu só no aperto SEGUINTE. O wasPressedThisFrame
// do teclado só vê a borda quando o teclado recebe evento naquele passo (borda injetada antes da troca de buffer se perde).
// Agora, para cada viagem: 1º tenta o E simulado (segurado 0,3 s, espera 3 s); se não chegou, registra "E simulado não pegou" e
// aciona o MESMO caminho do E do jogo (JogoDemo.DemoDepoisDaEntrada: InterativoDoE().aoInteragir), conferindo antes que o
// interativo do E é a botoeira certa. Mede cada caso separado. Também tira o cartão "Clique para jogar" das fotos (revisaoFotos).
// Saída: tools/agentes_12-11/t26_elevador/rodada2/fotos + registro2.txt (linha FIM = acabou, ~3 min).
public static class Script {
  const string F = "D:/Pipa Verse/Pipa-Verse/tools/agentes_12-11/t26_elevador/rodada2/fotos/";
  const string REG = "D:/Pipa Verse/Pipa-Verse/tools/agentes_12-11/t26_elevador/rodada2/registro2.txt";
  const int MASK = ~((1<<8)|(1<<9)|(1<<10)|(1<<11)|(1<<12));
  const BindingFlags BF = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
  static float fimE;
  static void B(){ var kb=Keyboard.current; if(kb==null) return; if(!Application.isPlaying||Time.realtimeSinceStartup>=fimE){ InputSystem.onBeforeUpdate-=B; InputState.Change(kb,new KeyboardState(),InputUpdateType.Dynamic); return; }
    if(InputState.currentUpdateType==InputUpdateType.Dynamic) InputState.Change(kb,new KeyboardState(Key.E),InputUpdateType.Dynamic); }
  static void ApertarE(){ fimE=Time.realtimeSinceStartup+0.3f; InputSystem.onBeforeUpdate-=B; InputSystem.onBeforeUpdate+=B; }

  public static string Run() {
    var j = PipaVerse.Jogador.Atual; if (j == null) return "sem jogador";
    var jogo = Object.FindFirstObjectByType<PipaVerse.Jogo>(); if (jogo == null) return "sem Jogo";
    var fTr = typeof(PipaVerse.Jogo).GetField("emTransicao", BF);
    var fRev = typeof(PipaVerse.Jogo).GetField("revisaoFotos", BF);
    var mDoE = typeof(PipaVerse.Jogo).GetMethod("InterativoDoE", BF);
    var fDlg = typeof(PipaVerse.Jogo).GetField("dialogo", BF);
    { var d0 = fDlg?.GetValue(jogo) as PipaVerse.Demo.Dialogo; if (d0 != null && d0.Ativo) return "ABORTADO: diálogo aberto (rode fechar_dialogo.cs e confira aberto=False)"; }
    var els = Object.FindObjectsByType<PipaVerse.Centro.ElevadorTorre>(FindObjectsSortMode.None).OrderBy(e => int.Parse(e.torre.Substring(1))).ToArray();
    System.IO.Directory.CreateDirectory(F); if (System.IO.File.Exists(REG)) System.IO.File.Delete(REG);
    var sb = new StringBuilder(); void Salvar() => System.IO.File.WriteAllText(REG, sb.ToString());
    IEnumerator Foto(string n) { yield return new WaitForEndOfFrame(); var tx = ScreenCapture.CaptureScreenshotAsTexture(); System.IO.File.WriteAllBytes(F + n + ".png", tx.EncodeToPNG()); Object.Destroy(tx); sb.AppendLine("  foto " + F + n + ".png"); }
    PipaVerse.Demo.Interativo DoE() { try { return mDoE?.Invoke(jogo, null) as PipaVerse.Demo.Interativo; } catch { return null; } }
    string Diag() {
      var dlg = fDlg?.GetValue(jogo) as PipaVerse.Demo.Dialogo;
      return $"fps {1f / Mathf.Max(1e-4f, Time.unscaledDeltaTime):F0} | emTransicao={fTr.GetValue(jogo)} diálogo={(dlg != null && dlg.Ativo)} réu={jogo.ReuEmAndamento} foco={Application.isFocused} mouseTravado={Cursor.lockState == CursorLockMode.Locked}";
    }
    string Medir(Vector3 p, float yRef) {
      string chao = Physics.Raycast(p + Vector3.up * 1f, Vector3.down, out var h, 3f, MASK, QueryTriggerInteraction.Ignore) ? $"{h.collider.name}@{h.point.y:F2}" : "NADA";
      bool parede = Physics.CheckCapsule(p + Vector3.up * 0.4f, p + Vector3.up * 1.55f, 0.3f, MASK, QueryTriggerInteraction.Ignore);
      int ok = 0; float minBorda = 9f;
      for (int k = 0; k < 8; k++) { var d = Quaternion.Euler(0, k * 45f, 0) * Vector3.forward;
        for (float r = 0.5f; r <= 2.0f; r += 0.25f) { bool tem = Physics.Raycast(p + d * r + Vector3.up * 1f, Vector3.down, out var hh, 2.5f, MASK, QueryTriggerInteraction.Ignore) && Mathf.Abs(hh.point.y - p.y) < 0.6f;
          if (!tem) { minBorda = Mathf.Min(minBorda, r); break; } }
        if (Physics.Raycast(p + d * 1.0f + Vector3.up * 1f, Vector3.down, out var h1, 2.5f, MASK, QueryTriggerInteraction.Ignore) && Mathf.Abs(h1.point.y - p.y) < 0.6f) ok++; }
      return $"chão={chao} Δy_ref={p.y - yRef:+0.00;-0.00} parede_na_cápsula={(parede ? "SIM" : "não")} chão_a_1m={ok}/8 borda_mais_perto={(minBorda > 8 ? ">2,0" : minBorda.ToString("F2"))} m";
    }
    int eReal = 0, eDireto = 0, falhas = 0, total = 0; float pior = 0f;
    // espera o jogador chegar em 'esperado' e a tela clarear; devolve o tempo (s) ou -1
    IEnumerator Esperar(Vector3 esperado, float t0, float max, float[] res) {
      bool saiu = false; res[0] = -1f;
      while (Time.realtimeSinceStartup - t0 < max) {
        if (!saiu && Vector3.Distance(j.Posicao, esperado) < 0.6f) saiu = true;
        if (saiu && !(bool)fTr.GetValue(jogo)) { res[0] = Time.realtimeSinceStartup - t0; yield break; }
        yield return null; }
    }
    IEnumerator Ir(PipaVerse.Centro.ElevadorTorre el, bool subir, string foto) {
      var de = subir ? el.terreo : el.topo; var para = subir ? el.topo : el.terreo;
      var esperado = el.Chegada(para); total++;
      var doE = DoE();
      sb.AppendLine($"  {(subir ? "SUBIR" : "DESCER")}: interativo do E (o mesmo do jogo) = \"{(doE ? doE.rotulo : "nenhum")}\" ({(doE == de.botao ? "botoeira certa" : "OUTRO: " + (doE ? doE.name : "-"))}) ativo={(doE ? doE.ativo : false)} | {Diag()}");
      var res = new float[1];
      float t0 = Time.realtimeSinceStartup; ApertarE();
      yield return Esperar(esperado, t0, 3f, res);
      string via = "E simulado";
      if (res[0] < 0f) {
        sb.AppendLine($"    E simulado não pegou em 3 s (pés em {j.Posicao}) | {Diag()}");
        doE = DoE();
        if (doE == de.botao && doE.ativo && doE.aoInteragir != null) {
          via = "E do jogo acionado direto (InterativoDoE().aoInteragir)";
          t0 = Time.realtimeSinceStartup; doE.aoInteragir.Invoke();
          yield return Esperar(esperado, t0, 3f, res);
        } else sb.AppendLine($"    NÃO acionado: o interativo do E agora é \"{(doE ? doE.rotulo : "nenhum")}\" ({(doE ? doE.name : "-")}) ativo={(doE ? doE.ativo : false)}");
      }
      if (res[0] < 0f) falhas++; else { if (via == "E simulado") eReal++; else eDireto++; pior = Mathf.Max(pior, res[0]); }
      var p0 = j.Posicao;
      sb.AppendLine($"    via {via}: tempo até lá com controle livre = {(res[0] < 0 ? "NÃO CHEGOU" : res[0].ToString("F2") + " s")}; pés em ({p0.x:F2}; {p0.y:F2}; {p0.z:F2}); distância da porta (centro da cabine) {Vector3.Distance(new Vector3(p0.x,0,p0.z), new Vector3(para.centro.x,0,para.centro.z)):F2} m");
      float ang = Vector3.Angle(Vector3.ProjectOnPlane(j.transform.forward, Vector3.up), Vector3.ProjectOnPlane(para.frente, Vector3.up));
      yield return new WaitForSeconds(1.0f);
      var p1 = j.Posicao;
      sb.AppendLine($"    depois de 1 s: deriva {Vector3.Distance(p0, p1):F3} m, Δy {p1.y - p0.y:+0.000;-0.000}, no_chão={j.grounded}; olhando para fora (ângulo {ang:F0}°); {Medir(p1, para.centro.y)}");
      sb.AppendLine($"    portas de lá t={para.t:F2} (fechando atrás), interativo do E agora = \"{(DoE()?.rotulo ?? "nenhum")}\"");
      if (foto != null) yield return Foto(foto);
      Salvar();
    }
    IEnumerator Rot() {
      for (float t = 0; t < 600f; t += 0.5f) {
        bool carregando = false; foreach (var c in Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None)) if (c.GetType().Name == "TelaCarregando" && c.GetType().GetProperty("Aberta") is var pa && pa != null && (bool)pa.GetValue(c)) carregando = true;
        if (!carregando) break; yield return new WaitForSecondsRealtime(0.5f); }
      yield return new WaitForSecondsRealtime(1f);
      fRev?.SetValue(jogo, true);   // sem o cartão "Clique para jogar" no meio das fotos
      var posAntes = j.Posicao; var yawAntes = j.facing;
      float horaAntes = PipaVerse.CicloDiaNoite.Hora; PipaVerse.CicloDiaNoite.DefinirHora(11f);
      sb.AppendLine($"t26 prova2 — elevadores das torres, {System.DateTime.Now:dd/MM HH:mm}; {els.Length} elevadores; hora do teste 11h (antes {horaAntes:F1}); EmMissao={PipaVerse.Historia.MotorHistoria.EmMissao} | {Diag()}");
      string[] fotos = { "T3", "T1", "T8" };
      foreach (var el in els) {
        sb.AppendLine($"{el.torre}: térreo {el.terreo.centro} topo {el.topo.centro}");
        var fr = el.terreo.frente; fr.y = 0; fr.Normalize();
        j.Teleportar(el.terreo.chamar + fr * 0.2f + Vector3.up * 0.05f); j.Virar(PipaVerse.Tri.YawDe(-fr));
        yield return new WaitForSeconds(3.0f);
        bool f = fotos.Contains(el.torre);
        if (f) yield return Foto($"t26r2_{el.torre}_1_terreo_antes_do_E");
        yield return Ir(el, true, f ? $"t26r2_{el.torre}_2_topo_saindo" : null);
        yield return new WaitForSeconds(0.5f);
        yield return Ir(el, false, f ? $"t26r2_{el.torre}_3_terreo_de_volta" : null);
        Salvar();
      }
      // bike na T3: estaciona a bike ao lado, monta, E na porta → topo; a bike fica no térreo
      var t3 = els.First(e => e.torre == "T3"); var pd = j.GetComponent<PipaVerse.Pedalar>();
      var bk = PipaVerse.Bicicleta.Todos.FirstOrDefault(b => !b.Montada);
      if (pd != null && bk != null) {
        var fr = t3.terreo.frente; fr.y = 0; fr.Normalize(); var lado = Vector3.Cross(Vector3.up, fr);
        var pj = t3.terreo.chamar + fr * 0.6f;
        j.Teleportar(pj + Vector3.up * 0.05f); j.Virar(PipaVerse.Tri.YawDe(-fr));
        bk.Estacionar(pj + lado * 0.9f, PipaVerse.Tri.YawDe(-fr)); yield return new WaitForSeconds(1.5f);
        pd.AlternarMontar(true); for (float t = 0; t < 4f && (!pd.Ativo || pd.Animando); t += Time.deltaTime) yield return null;
        sb.AppendLine($"BIKE (T3): montado={pd.Ativo} em {j.Posicao}");
        yield return Foto("t26r2_bike_1_montado_na_porta");
        var bikeAntes = bk.transform.position;
        yield return Ir(t3, true, "t26r2_bike_2_topo");
        sb.AppendLine($"  na bike depois do E? {pd.Ativo}; bike ficou em {bk.transform.position} (andou {Vector3.Distance(bikeAntes, bk.transform.position):F2} m do ponto onde estava; altura {bk.transform.position.y:F2})");
        yield return Ir(t3, false, "t26r2_bike_3_volta_bike_ali");
        sb.AppendLine($"  de volta: bike a {Vector3.Distance(j.Posicao, bk.transform.position):F2} m do jogador; interativo do E = \"{(DoE()?.rotulo ?? "nenhum")}\" dBike={pd.DistanciaBike():F2}");
      } else sb.AppendLine($"BIKE: sem Pedalar ({pd != null}) ou bike livre ({bk != null})");
      fRev?.SetValue(jogo, false);
      // fim em chão seco: calçada na frente da porta de vidro da T3 (o ponto de antes pode ser o lago — Fase B, depois do t04)
      var seco = els.First(e => e.torre == "T3").entrada; if (Physics.Raycast(seco + Vector3.up * 3f, Vector3.down, out var hs, 8f, MASK, QueryTriggerInteraction.Ignore)) seco.y = hs.point.y;
      j.Teleportar(seco + Vector3.up * 0.05f); j.Virar(yawAntes); PipaVerse.CicloDiaNoite.DefinirHora(horaAntes);
      sb.AppendLine($"jogador termina em chão seco: calçada da T3 {j.Posicao} (ponto de antes era {posAntes})");
      sb.AppendLine($"RESUMO: viagens {total} | chegou pelo E simulado {eReal} | chegou pelo E do jogo acionado direto {eDireto} | não chegou {falhas} | maior tempo até controle livre {pior:F2} s (critério do t26: ≤ 1,0 s; chão sob o pé; sem parede na cápsula; chão a 1 m ≥ 6/8; deriva < 0,05 m)");
      sb.AppendLine("FIM (jogador devolvido ao ponto de antes, hora devolvida)"); Salvar();
    }
    j.StartCoroutine(Rot()); return $"t26_prova2 iniciada (~3 min; resultado em tools/agentes_12-11/t26_elevador/rodada2/registro2.txt, linha FIM): {els.Length} elevadores";
  }
}
