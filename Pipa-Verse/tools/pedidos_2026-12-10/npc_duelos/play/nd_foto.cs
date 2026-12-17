// 10/12/2026: mediÃ§Ã£o em PLAY â€” os NPCs da PraÃ§a do Vento brigam entre si com a pipa do jogador no ar? Nada grava (SemGravar).
using UnityEngine; using System.Reflection; using System.Text; using System.Linq;
using PipaVerse; using PipaVerse.Demo;
public static class Script {
  const string ARG = "foto"; const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Static;
  static object G(object o, string n) { for (var t = o?.GetType(); t != null; t = t.BaseType) { var f = t.GetField(n, F); if (f != null) return f.GetValue(o); var p = t.GetProperty(n, F); if (p != null) return p.GetValue(o); } return null; }
  static void S(object o, string n, object v) { for (var t = o.GetType(); t != null; t = t.BaseType) { var f = t.GetField(n, F); if (f != null) { f.SetValue(o, v); return; } } }
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    EstadoDemo.SemGravar = true;
    var j = Object.FindFirstObjectByType<Jogo>(); if (j == null) return "sem Jogo";
    var jog = (Jogador)G(j, "jogador"); var mis = (Missao)G(j, "missao"); var pipa = (Pipa)G(j, "pipa");
    var praca = new Vector3(775f, 0.4f, 36f);
    if (ARG == "prep") {
      var dlg = G(j, "dialogo") as Dialogo; if (dlg != null && dlg.Ativo) dlg.Cancelar();
      S(j, "emPrologo", false);
      typeof(PipaVerse.Historia.MotorHistoria).GetField("emMissao", F)?.SetValue(null, false);
      PipaVerse.Historia.MotorHistoria.EmCena = false;
      if (mis.fase != Missao.Fase.Livre) mis.IniciarLivre();
      var vt = (Vento)G(j, "vento"); var w = vt.DirecaoBase(); w.y = 0; w.Normalize();
      var p = praca - w * 12f;
      if (UnityEngine.AI.NavMesh.SamplePosition(p, out var h, 10f, UnityEngine.AI.NavMesh.AllAreas)) p = h.position;
      jog.Teleportar(p); jog.Virar(Tri.YawDe(w));
      return "prep: jogador no meio da praÃ§a " + p;
    }
    if (ARG == "soltar") { if (!pipa.Active) { pipa.Lancar(jog.PosicaoMao()); S(j, "empinando", true); } Jogo.AlvoPilotoTeste = null; Jogo.PilotoTeste = true; pipa.nivelLinha = 6; return "soltar: " + pipa.state; }
    if (ARG == "foto") { ScreenCapture.CaptureScreenshot("D:/Pipa Verse/Pipa-Verse/production/qa/evidence/npc_duelos_2026-12-10/n01_ceu_" + Time.frameCount + ".png", 1); return "capturado"; }
    if (ARG == "fora") { Jogo.PilotoTeste = false; return "piloto desligado"; }
    // medir: contadores de todos os cÃ©rebros + quem estÃ¡ caÃ§ando quem agora
    var sb = new StringBuilder();
    int at = 0, atJ = 0, cacJ = 0, cacN = 0, voando = 0;
    var nomes = new StringBuilder();
    foreach (var kv in CerebroEmpinador.PorPipa) {
      var c = kv.Value; if (c.grupo != 0 || c.nome == "Digo") continue;
      at += c.Ataques; atJ += c.AtaquesJogador; if (kv.Key.state == EstadoPipa.Voando) voando++;
      if (c.modo == CerebroEmpinador.Modo.Atacando) { if (c.alvo == pipa) cacJ++; else { cacN++; nomes.Append(c.nome + "â†’" + (CerebroEmpinador.PorPipa.TryGetValue(c.alvo, out var o) ? o.nome : "?") + " "); } }
    }
    var comb = (CombateLinha)G(mis, "combate");
    var lista = (System.Collections.IList)G(mis, "praca_"); var det = new StringBuilder(); int contatos = 0, pertoJog = 0;
    foreach (var e in lista) {
      var c = (CerebroEmpinador)G(e, "cerebro"); if (c == null || c.grupo != 0 || c.modo != CerebroEmpinador.Modo.Atacando || c.alvo == pipa) continue;
      var bot = (Rival)G(e, "bot"); var k = (Pipa)G(e, "kite"); bool ct = bot.contact; if (ct) contatos++; if ((k.position - pipa.position).magnitude < 40f) pertoJog++;
      det.Append($"[{c.nome} d{(k.position - c.alvo.position).magnitude:0} dh{k.position.y - c.alvo.position.y:0} L{k.lineLength:0}/{c.alvo.lineLength:0} fase{G(c, "faseAtaque")} t{G(c, "tAtaque"):0} ct{(ct ? 1 : 0)} cr{(comb.Cruzada(k) ? 1 : 0)}] ");
    }
    sb.Append($"cortes={comb.Cortes} semCorte={comb.SaidasSemCorte} altura={comb.SaidasAltura} abaixoMin={comb.PassagensAbaixoMin} contatosNpc={contatos} duelosPertoDaSuaPipa={pertoJog} regra={(typeof(CerebroEmpinador).GetField("VONTADE_ATACA") != null ? "nova" : "antiga")} | ");
    sb.Append($"t={Time.time:0} pipaJog={pipa.state} L{pipa.lineLength:0} voando={voando} ataques={at} aoJogador={atJ} entreNpcs={at - atJ} | agora: caÃ§amJogador={cacJ} caÃ§amNpc={cacN} {det}");
    return sb.ToString();
  }
}
