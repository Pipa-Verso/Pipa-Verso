// 07/12/2026 (CQ): briga REAL no Play — criança de verdade do Missao (no ar, < 60 m), o combate do Missao e a pipa do jogador do Jogo.
// A cada quadro a linha do jogador é posta passando pelo meio da linha da criança (técnica do t25/sonda_corte: linha reta mão → pipa),
// então elas ficam cruzadas; o jogador puxa no Espaço a TOQUES/s (0 = parado). Registra contato, desgastes, quem cortou, forcado e a
// perda. sai em briga_NOME.txt. O [Corte] e o [PerdaLinha] vão para o Editor.log.
using System.Linq; using System.Reflection; using UnityEngine; using UnityEditor; using PipaVerse;
public static class Script {
  const float TOQUES = __TOQUES__; const string NOME = "__NOME__";
  const BindingFlags F = BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
  static object Get(object o, string n) { for (var t = o.GetType(); t != null; t = t.BaseType) { var f = t.GetField(n, F); if (f != null) return f.GetValue(o); } return null; }
  static string ARQ => "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-12-07/combate_pipa/play/briga_" + NOME + ".txt";
  static float t0, prox, proxLog; static Jogo j; static Pipa p, k; static Jogador jog; static EditorApplication.CallbackFunction cb; static int fase, contatos, corte0; static string nomeK;
  static void Log(string s) { System.IO.File.AppendAllText(ARQ, $"{Time.time - t0:0.00} {s}\n"); }
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    PipaVerse.Demo.EstadoDemo.SemGravar = true;
    j = Object.FindFirstObjectByType<Jogo>(); jog = Object.FindFirstObjectByType<Jogador>(); p = (Pipa)Get(j, "pipa");
    Jogo.PilotoTeste = false; Jogo.SoltarTeste = null; Jogo.PuxarTeste = null; Jogo.RecolherSegurandoTeste = null;
    var mis = Object.FindFirstObjectByType<PipaVerse.Demo.Missao>();
    var lista = ((System.Collections.IEnumerable)Get(mis, "praca_")).Cast<object>().ToList();
    var mao = jog.PosicaoMao(); k = null; float md = 1e9f;
    foreach (var e in lista) {
      var kk = (Pipa)Get(e, "kite"); if (kk == null || kk.state != EstadoPipa.Voando || kk.lineLength < 32f || (bool)Get(e, "parada")) continue;
      if (kk.nivelLinha > p.nivelLinha + 2) continue;   // o jogador também pode cortar (até 2 níveis acima)
      float d = Vector3.Distance(kk.PontoNaLinha(0.5f, out _), mao); if (d < md && d < 60f) { md = d; k = kk; nomeK = (string)Get(e, "nome"); }
    }
    if (k == null) {   // ninguém perto: vai a pé (teleporte) para 12 m ao lado da mão da criança mais próxima
      object eMin = null; float dMin = 1e9f;
      foreach (var e in lista) { var kk = (Pipa)Get(e, "kite"); if (kk == null || kk.state != EstadoPipa.Voando || kk.lineLength < 32f || (bool)Get(e, "parada") || kk.nivelLinha > p.nivelLinha + 2) continue;
        float d = Vector3.Distance(kk.Ancora, mao); if (d < dMin) { dMin = d; eMin = e; } }
      if (eMin == null) return "nenhuma criança no ar com linha ≥ 32 m";
      k = (Pipa)Get(eMin, "kite"); nomeK = (string)Get(eMin, "nome");
      var lado = Vector3.Cross(Vector3.up, (k.position - k.Ancora).normalized).normalized;
      var alvo = k.Ancora + lado * 12f; alvo.y = jog.transform.position.y;
      jog.Teleportar(alvo); mao = jog.PosicaoMao(); md = Vector3.Distance(k.PontoNaLinha(0.5f, out _), alvo);
    }
    if (p.state != EstadoPipa.Voando) { if (p.state == EstadoPipa.Perdida) p.Pegar(); else if (p.state != EstadoPipa.Guardada) p.Guardar(); p.Lancar(mao); typeof(Jogo).GetField("empinando", F).SetValue(j, true); }
    corte0 = p.corteId; contatos = 0; fase = 0;
    System.IO.File.WriteAllText(ARQ, $"jogador nivel={p.nivelLinha} toques={TOQUES}/s | criança {nomeK} nivel={k.nivelLinha} ritmo={k.frequenciaPuxoes:0.0}/s cortaLinhas={k.canCutLines} linha={k.lineLength:0} meio da linha a {md:0} m\n");
    t0 = Time.time; prox = 0f; proxLog = 0f;
    if (cb != null) EditorApplication.update -= cb; cb = Passo; EditorApplication.update += cb;
    return $"briga {NOME}: contra {nomeK} (nível {k.nivelLinha}, ritmo {k.frequenciaPuxoes:0.0}/s) a {md:0} m";
  }
  static void Prender() {
    // linha do jogador: da mão, passando pelo meio da linha da criança, até a pipa (≥ 35 m)
    var mao = jog.PosicaoMao(); var M = k.PontoNaLinha(0.55f, out _);
    var dir = M - mao; float dm = dir.magnitude; dir /= Mathf.Max(0.01f, dm);
    float L = Mathf.Max(35f, dm * 1.6f); var P = mao + dir * L;
    var pts = (Vector3[])Get(p, "linePts");
    for (int i = 0; i < pts.Length; i++) pts[i] = Vector3.Lerp(mao, P, i / (float)(pts.Length - 1));
    typeof(Pipa).GetField("anchor", F).SetValue(p, mao);
    p.position = P; p.velocity = Vector3.zero; p.lineLength = L; p.taut = 1f; p.slack = false;
  }
  static void Fim(string s) { Log(s); EditorApplication.update -= cb; cb = null; }
  static void Passo() {
    if (!Application.isPlaying || p == null) { EditorApplication.update -= cb; cb = null; return; }
    float t = Time.time - t0;
    if (p.state == EstadoPipa.Voando && k.state == EstadoPipa.Voando) Prender();
    bool contato = p.emCorteT > 0f; if (contato) contatos++;
    if (TOQUES > 0f && fase == 0 && t >= 0.3f) { Jogo.ToqueEspacoTeste = true; prox = t + 0.3f; fase = 1; }
    else if (TOQUES > 0f && fase == 1 && t >= prox && p.state == EstadoPipa.Voando) { Jogo.ToqueEspacoTeste = true; prox += 1f / TOQUES; }
    if (t >= proxLog) { proxLog += 0.25f; var e = (ControleEspacoPipa)Get(j, "espacoPipa");
      Log($"jog={p.state} contato={contato} desgasteJog={p.lineWear:0.00} desgasteCrianca={k.lineWear:0.00} crianca={k.state} espaco={(e != null ? e.Estado.ToString() : "-")} puxoesJog={p.puxoesCombate} linhaJog={p.lineLength:0.0} linhaCri={k.lineLength:0.0}"); }
    if (p.state != EstadoPipa.Voando) { Fim($"JOGADOR CORTADO em {t:0.00}s quadros_em_contato={contatos} corteId {corte0}->{p.corteId} linha_no_corte≈{p.lineLength:0.0} trecho={p.TrechoCortado:0.00} perda={p.PerdaCorte:0.00} (60% = {0.6f * p.TrechoCortado:0.00}) estado={p.state}"); return; }
    if (k.state != EstadoPipa.Voando) { Fim($"CRIANÇA CORTADA em {t:0.00}s quadros_em_contato={contatos} estado={k.state} trecho={k.TrechoCortado:0.00} perda={k.PerdaCorte:0.00} (60% = {0.6f * k.TrechoCortado:0.00})"); return; }
    if (t >= 60f) Fim($"SEM CORTE em 60 s (quadros_em_contato={contatos})");
  }
}
