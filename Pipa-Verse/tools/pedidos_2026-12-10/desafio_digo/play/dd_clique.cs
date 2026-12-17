// 10/12/2026: teste em PLAY do desafio do Digo na Praça do Vento. Nada grava (EstadoDemo.SemGravar). ARG em cada cópia.
using UnityEngine; using System.Reflection; using System.Text; using System.Linq;
using PipaVerse; using PipaVerse.Demo;
public static class Script {
  const string ARG = "clique"; const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Static;
  static object G(object o, string n) { for (var t = o?.GetType(); t != null; t = t.BaseType) { var f = t.GetField(n, F); if (f != null) return f.GetValue(o); var p = t.GetProperty(n, F); if (p != null) return p.GetValue(o); } return null; }
  static void S(object o, string n, object v) { for (var t = o.GetType(); t != null; t = t.BaseType) { var f = t.GetField(n, F); if (f != null) { f.SetValue(o, v); return; } } }
  static object M(object o, string n, params object[] a) { for (var t = o.GetType(); t != null; t = t.BaseType) { var m = t.GetMethod(n, F); if (m != null) return m.Invoke(o, a); } return null; }
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    EstadoDemo.SemGravar = true;
    var j = Object.FindFirstObjectByType<Jogo>(); if (j == null) return "sem Jogo";
    var jog = (Jogador)G(j, "jogador"); var mis = (Missao)G(j, "missao"); var pipa = (Pipa)G(j, "pipa");
    var d = mis?.digo; var est = (EstadoDemo)G(j, "estado");
    var sb = new StringBuilder();
    var praca = new Vector3(775f, 0.4f, 36f);
    if (ARG == "prep") {
      var dlg = G(j, "dialogo") as Dialogo; if (dlg != null && dlg.Ativo) dlg.Cancelar();
      S(j, "emPrologo", false);
      typeof(PipaVerse.Historia.MotorHistoria).GetField("emMissao", F)?.SetValue(null, false);
      PipaVerse.Historia.MotorHistoria.EmCena = false;
      if (mis.fase != Missao.Fase.Livre) mis.IniciarLivre();
      var rv = G(j, "RV"); if (rv != null) S(rv, "tutorialFeito", true);
      if (pipa.InWorld) pipa.Sumir();
      // longe da praça (100 m a favor do vento), de costas para ela: o Digo só muda de lugar sem ninguém ver
      var vt = (Vento)G(j, "vento"); var w = vt.DirecaoBase(); w.y = 0; w.Normalize();
      var longe = praca + w * 110f;
      if (UnityEngine.AI.NavMesh.SamplePosition(longe, out var h, 20f, UnityEngine.AI.NavMesh.AllAreas)) longe = h.position;
      jog.Teleportar(longe); jog.Virar(Tri.YawDe(w));
      return $"prep: jogador {longe} digo {(d != null ? d.transform.position.ToString() : "null")} coins {est.reeloCoins} itens {est.itens.Count} rv={(rv != null)}";
    }
    if (ARG == "perto") {
      var dp = d.transform.position; var vt = (Vento)G(j, "vento"); var w = vt.DirecaoBase(); w.y = 0; w.Normalize();
      var alvo = dp + Vector3.Cross(Vector3.up, w).normalized * 7f;   // 7 m ao lado do Digo (mesma frente de vento)
      if (UnityEngine.AI.NavMesh.SamplePosition(alvo, out var h, 4f, UnityEngine.AI.NavMesh.AllAreas)) alvo = h.position;
      jog.Teleportar(alvo); var para = dp - alvo; para.y = 0; jog.Virar(Tri.YawDe(para.normalized));
      return $"perto: jogador {alvo} a {Vector3.Distance(alvo, dp):0.0} m do Digo";
    }
    if (ARG == "aceitar" || ARG == "recusar") {
      foreach (var e in Object.FindObjectsByType<PipaVerse.Historia.EscolhaUI>(FindObjectsSortMode.None))
        if (e.Ativa) { M(e, "Escolher", ARG == "aceitar" ? 0 : 1); return ARG + ": escolhido"; }
      return ARG + ": nenhuma escolha aberta";
    }
    if (ARG == "soltar") { pipa.Lancar(jog.PosicaoMao()); S(j, "empinando", true); return "soltar: " + pipa.state; }
    if (ARG == "piloto") { Jogo.AlvoPilotoTeste = (Pipa)G(j, "digoKite"); Jogo.PilotoTeste = true; var k = pipa; k.nivelLinha = 6; return "piloto ligado contra a pipa do Digo"; }
    if (ARG == "pilotofora") { Jogo.PilotoTeste = false; Jogo.AlvoPilotoTeste = null; return "piloto desligado"; }
    if (ARG == "foto") {
      // jogador 6 m atrás do Digo, de frente para o vento (o Digo e a pipa dele no quadro); foto da tela do jogo
      var vt = (Vento)G(j, "vento"); var w = vt.DirecaoBase(); w.y = 0; w.Normalize();
      var lado = Vector3.Cross(Vector3.up, w).normalized;
      var alvo = d.transform.position - w * 5f + lado * 2.5f;
      if (UnityEngine.AI.NavMesh.SamplePosition(alvo, out var h2, 3f, UnityEngine.AI.NavMesh.AllAreas)) alvo = h2.position;
      jog.Teleportar(alvo); var para = d.transform.position + w * 3f - alvo; para.y = 0; jog.Virar(Tri.YawDe(para.normalized));
      return "foto: posicionado";
    }
    if (ARG == "clique") { ScreenCapture.CaptureScreenshot("D:/Pipa Verse/Pipa-Verse/production/qa/evidence/desafio_digo_2026-12-10/d03_digo_empinando_" + Time.frameCount + ".png", 1); return "capturado"; }
    if (ARG == "longe") { var p0 = jog.Posicao; var dd = p0 - d.transform.position; dd.y = 0; jog.Teleportar(d.transform.position + dd.normalized * 80f); return "longe"; }
    // estado
    var dk = (Pipa)G(j, "digoKite"); var cer = (CerebroEmpinador)G(j, "digoCerebro"); var pd = (Personagem)G(j, "npcDigo");
    var vis = d != null ? d.GetComponent<PipaVerse.Avatares.DigoNovoVisual>() : null;
    var emp = d != null ? d.GetComponent<EmpinarComoJogador>() : null;
    var voz = d != null ? d.GetComponent<VozDigo>() : null; var fonte = voz != null ? voz.GetComponentInChildren<AudioSource>() : null;
    var esc = Object.FindObjectsByType<PipaVerse.Historia.EscolhaUI>(FindObjectsSortMode.None).Any(e => e.Ativa);
    var posto = (Vector3?)G(j, "digoPostoPraca");
    sb.Append($"t={Time.time:0.0} naPraca={G(j, "digoNaPraca")} posto={(posto.HasValue ? posto.Value.ToString("0.0") : "-")} digo={(d ? d.transform.position.ToString("0.0") : "-")} dPraca={(d ? Vector3.Distance(d.transform.position, praca) : -1):0.0} ");
    sb.Append($"dJog={(d ? Vector3.Distance(d.transform.position, jog.Posicao) : -1):0.0} ocupado={G(j, "desafioDigoOcupado")} armado={G(j, "desafioDigoArmado")} lutando={G(j, "desafioDigoLutando")} escolha={esc} ");
    sb.Append($"voz={(fonte != null && fonte.isPlaying ? fonte.clip.name : "-")} balao={(d ? PipaVerse.UI.BalaoCartoon.Falando(d.transform) : false)} ");
    sb.Append($"| corpoNpc={(vis ? vis.AnimandoComoNpc : false)} clipe={pd?.Animacao} anim={(pd?.Animator ? pd.Animator.name : "-")} pose={(emp ? emp.PoseAtiva + ":" + emp.PoseClipe : "-")} carretel={(pd?.carretel ? pd.carretel.enabled : false)} ");
    sb.Append($"| digoKite={(dk != null ? dk.state + " L" + dk.lineLength.ToString("0") + " h" + dk.position.y.ToString("0") : "-")} modelo={(dk != null ? dk.ModeloAtual : "-")} cerebro={(cer != null ? cer.modo + "/" + cer.manobra + " at" + cer.Ataques : "-")} ");
    sb.Append($"| pipa={pipa.state} L{pipa.lineLength:0} corta={pipa.canCutLines}/{pipa.canBeCut} fora={mis.jogadorForaDoCombate} | ult={G(j, "DesafioDigoUltimo")} motivo={G(j, "DesafioDigoMotivo")} coins={est.reeloCoins} itens={est.itens.Count} premio={G(j, "ddSkinId")}");
    var hud = G(j, "hud"); var obj = hud != null ? G(hud, "objetivoTexto") : null;
    return sb.ToString();
  }
}
