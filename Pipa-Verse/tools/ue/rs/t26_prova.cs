using UnityEngine; using System.Collections; using System.Reflection; using System.Text; using System.Linq;
using UnityEngine.InputSystem; using UnityEngine.InputSystem.LowLevel;
// t26_prova (12/11/2026): roda DENTRO de um Play já aberto com a cidade carregada (não entra/sai do Play, não grava nada). Em Play: elevador das 12 torres = E na porta → corte direto para o topo e volta. Tecla E REAL (Input System).
// Mede tempo do E até chegar com controle livre, chão sob o pé, cápsula livre (sem parede), chão em volta (sem cair), deriva em 1 s.
// Fotos de T3, T1, T8 no topo. No fim: teste com a bike na T3. Saída: tools/agentes_12-11/t26_elevador/fotos + registro.txt
public static class Script {
  const string F = "D:/Pipa Verse/Pipa-Verse/tools/agentes_12-11/t26_elevador/fotos/";
  const int MASK = ~((1<<8)|(1<<9)|(1<<10)|(1<<11)|(1<<12));
  static float fimE;
  static void B(){ var kb=Keyboard.current; if(kb==null) return; if(!Application.isPlaying||Time.realtimeSinceStartup>=fimE){ InputSystem.onBeforeUpdate-=B; InputState.Change(kb,new KeyboardState(),InputUpdateType.Dynamic); return; }
    if(InputState.currentUpdateType==InputUpdateType.Dynamic) InputState.Change(kb,new KeyboardState(Key.E),InputUpdateType.Dynamic); }
  static void ApertarE(){ fimE=Time.realtimeSinceStartup+0.12f; InputSystem.onBeforeUpdate-=B; InputSystem.onBeforeUpdate+=B; }

  public static string Run() {
    var j = PipaVerse.Jogador.Atual; if (j == null) return "sem jogador";
    var jogo = Object.FindFirstObjectByType<PipaVerse.Jogo>();
    var fTr = typeof(PipaVerse.Jogo).GetField("emTransicao", BindingFlags.Instance|BindingFlags.NonPublic);
    var els = Object.FindObjectsByType<PipaVerse.Centro.ElevadorTorre>(FindObjectsSortMode.None).OrderBy(e => int.Parse(e.torre.Substring(1))).ToArray();
    System.IO.Directory.CreateDirectory(F); if (System.IO.File.Exists(F + "registro.txt")) System.IO.File.Delete(F + "registro.txt");
    var sb = new StringBuilder(); void Salvar() => System.IO.File.WriteAllText(F + "registro.txt", sb.ToString());
    IEnumerator Foto(string n) { yield return new WaitForEndOfFrame(); var tx = ScreenCapture.CaptureScreenshotAsTexture(); System.IO.File.WriteAllBytes(F + n + ".png", tx.EncodeToPNG()); Object.Destroy(tx); }
    string Medir(Vector3 p, float yRef) {
      string chao = Physics.Raycast(p + Vector3.up * 1f, Vector3.down, out var h, 3f, MASK, QueryTriggerInteraction.Ignore) ? $"{h.collider.name}@{h.point.y:F2}" : "NADA";
      bool parede = Physics.CheckCapsule(p + Vector3.up * 0.4f, p + Vector3.up * 1.55f, 0.3f, MASK, QueryTriggerInteraction.Ignore);
      int ok = 0; float minBorda = 9f;
      for (int k = 0; k < 8; k++) { var d = Quaternion.Euler(0, k * 45f, 0) * Vector3.forward;
        for (float r = 0.5f; r <= 2.0f; r += 0.25f) { bool tem = Physics.Raycast(p + d * r + Vector3.up * 1f, Vector3.down, out var hh, 2.5f, MASK, QueryTriggerInteraction.Ignore) && Mathf.Abs(hh.point.y - p.y) < 0.6f;
          if (!tem) { minBorda = Mathf.Min(minBorda, r); break; } if (r >= 1.0f && k >= 0) { } }
        if (Physics.Raycast(p + d * 1.0f + Vector3.up * 1f, Vector3.down, out var h1, 2.5f, MASK, QueryTriggerInteraction.Ignore) && Mathf.Abs(h1.point.y - p.y) < 0.6f) ok++; }
      return $"chão={chao} Δy_ref={p.y - yRef:+0.00;-0.00} parede_na_cápsula={(parede ? "SIM" : "não")} chão_a_1m={ok}/8 borda_mais_perto={(minBorda > 8 ? ">2,0" : minBorda.ToString("F2"))} m";
    }
    IEnumerator Ir(PipaVerse.Centro.ElevadorTorre el, bool subir, string foto) {
      var de = subir ? el.terreo : el.topo; var para = subir ? el.topo : el.terreo;
      var fr = de.frente; fr.y = 0; fr.Normalize();
      var esperado = el.Chegada(para);
      var perto = PipaVerse.Demo.Interativos.MaisProximo(j.Posicao);
      sb.AppendLine($"  {(subir ? "SUBIR" : "DESCER")}: prompt do E = \"{(perto ? perto.rotulo : "nenhum")}\" ({(perto == de.botao ? "botoeira certa" : "OUTRO")})");
      float t0 = Time.realtimeSinceStartup; ApertarE();
      // espera o jogador aparecer lá e a tela clarear (transição acabou = controle liberado)
      bool saiu = false; float tChegou = -1f;
      while (Time.realtimeSinceStartup - t0 < 4f) {
        if (!saiu && Vector3.Distance(j.Posicao, esperado) < 0.6f) saiu = true;
        if (saiu && !(bool)fTr.GetValue(jogo)) { tChegou = Time.realtimeSinceStartup - t0; break; }
        yield return null; }
      var p0 = j.Posicao;
      sb.AppendLine($"  tempo E→lá com controle livre = {(tChegou < 0 ? "NÃO CHEGOU" : tChegou.ToString("F2") + " s")}; pés em ({p0.x:F2}; {p0.y:F2}; {p0.z:F2}); distância da porta(centro cabine) {Vector3.Distance(new Vector3(p0.x,0,p0.z), new Vector3(para.centro.x,0,para.centro.z)):F2} m");
      float ang = Vector3.Angle(Vector3.ProjectOnPlane(j.transform.forward, Vector3.up), Vector3.ProjectOnPlane(para.frente, Vector3.up));
      yield return new WaitForSeconds(1.0f);
      var p1 = j.Posicao;
      sb.AppendLine($"  depois de 1 s: deriva {Vector3.Distance(p0, p1):F3} m, Δy {p1.y - p0.y:+0.000;-0.000}, no_chão={j.grounded}; olhando para fora (ângulo {ang:F0}°); {Medir(p1, para.centro.y)}");
      sb.AppendLine($"  portas de lá t={para.t:F2} (fechando atrás), prompt agora = \"{(PipaVerse.Demo.Interativos.MaisProximo(j.Posicao)?.rotulo ?? "nenhum")}\"");
      if (foto != null) yield return Foto(foto);
      Salvar();
    }
    IEnumerator Rot() {
      for (float t = 0; t < 600f; t += 0.5f) {
        bool carregando = false; foreach (var c in Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None)) if (c.GetType().Name == "TelaCarregando" && c.GetType().GetProperty("Aberta") is var pa && pa != null && (bool)pa.GetValue(c)) carregando = true;
        if (!carregando) break; yield return new WaitForSecondsRealtime(0.5f); }
      yield return new WaitForSecondsRealtime(1f);
      var hud = Object.FindFirstObjectByType<PipaVerse.UI.HudUI>(); if (hud) hud.EsconderInicio = true;
      var posAntes = j.Posicao; var yawAntes = j.facing;
      float horaAntes = PipaVerse.CicloDiaNoite.Hora; PipaVerse.CicloDiaNoite.DefinirHora(11f);
      sb.AppendLine($"t26 — elevadores das torres, {System.DateTime.Now:dd/MM HH:mm}; {els.Length} elevadores; hora do teste 11h (antes {horaAntes:F1})");
      string[] fotos = { "T3", "T1", "T8" };
      foreach (var el in els) {
        sb.AppendLine($"{el.torre}: térreo {el.terreo.centro} topo {el.topo.centro}");
        var fr = el.terreo.frente; fr.y = 0; fr.Normalize();
        j.Teleportar(el.terreo.chamar + fr * 0.2f + Vector3.up * 0.05f); j.Virar(PipaVerse.Tri.YawDe(-fr));
        yield return new WaitForSeconds(2.0f);
        bool f = fotos.Contains(el.torre);
        if (f) yield return Foto($"t26_{el.torre}_1_terreo_antes_do_E");
        yield return Ir(el, true, f ? $"t26_{el.torre}_2_topo_saindo" : null);
        yield return new WaitForSeconds(0.5f);
        // volta: E na botoeira do topo (o jogador já chega no alcance dela)
        yield return Ir(el, false, f ? $"t26_{el.torre}_3_terreo_de_volta" : null);
        Salvar();
      }
      // bike na T3: estaciona a bike ao lado, monta, E na porta → topo; a bike fica no térreo
      var t3 = els.First(e => e.torre == "T3"); var pd = j.GetComponent<PipaVerse.Pedalar>();
      var bk = PipaVerse.Bicicleta.Todos.FirstOrDefault(b => !b.Montada);
      if (pd != null && bk != null) {
        var fr = t3.terreo.frente; fr.y = 0; fr.Normalize(); var lado = Vector3.Cross(Vector3.up, fr);
        var pj = t3.terreo.chamar + fr * 0.6f;
        j.Teleportar(pj + Vector3.up * 0.05f); j.Virar(PipaVerse.Tri.YawDe(-fr));
        bk.Estacionar(pj + lado * 0.9f, PipaVerse.Tri.YawDe(-fr)); yield return new WaitForSeconds(1.0f);
        pd.AlternarMontar(true); for (float t = 0; t < 4f && (!pd.Ativo || pd.Animando); t += Time.deltaTime) yield return null;
        sb.AppendLine($"BIKE (T3): montado={pd.Ativo} em {j.Posicao}");
        yield return Foto("t26_bike_1_montado_na_porta");
        var bikeAntes = bk.transform.position;
        yield return Ir(t3, true, "t26_bike_2_topo");
        sb.AppendLine($"  na bike depois do E? {pd.Ativo}; bike ficou em {bk.transform.position} (andou {Vector3.Distance(bikeAntes, bk.transform.position):F2} m do ponto onde estava; altura {bk.transform.position.y:F2})");
        yield return Ir(t3, false, "t26_bike_3_volta_bike_ali");
        sb.AppendLine($"  de volta: bike a {Vector3.Distance(j.Posicao, bk.transform.position):F2} m do jogador; prompt = \"{(PipaVerse.Demo.Interativos.MaisProximo(j.Posicao)?.rotulo ?? "nenhum")}\" dBike={pd.DistanciaBike():F2}");
      } else sb.AppendLine($"BIKE: sem Pedalar ({pd != null}) ou bike livre ({bk != null})");
      if (hud) hud.EsconderInicio = false;
      j.Teleportar(posAntes + Vector3.up * 0.05f); j.Virar(yawAntes); PipaVerse.CicloDiaNoite.DefinirHora(horaAntes);
      sb.AppendLine("FIM (jogador devolvido ao ponto de antes, hora devolvida)"); Salvar();
    }
    j.StartCoroutine(Rot()); return $"t26_prova iniciada (resultado em tools/agentes_12-11/t26_elevador/fotos/registro.txt, linha FIM em ~2,5 min): {els.Length} elevadores";
  }
}
