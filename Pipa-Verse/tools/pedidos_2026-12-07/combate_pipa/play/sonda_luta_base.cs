// 07/12/2026: briga real no Play — o piloto (IA do Rival) leva a pipa do jogador à linha da criança; o jogador puxa no Espaço a TOQUES/s
// (0 = não puxa) com a linha no NIVEL (0 = a instalada). Loga desgaste das duas a cada 0,25 s até o corte (ou 40 s). sonda_luta_NOME.txt
using System.Reflection; using UnityEngine; using UnityEditor; using PipaVerse;
public static class Script {
  const float TOQUES = __TOQUES__; const int NIVEL = __NIVEL__; const string NOME = "__NOME__";
  const BindingFlags F = BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
  static object Get(object o, string n) { for (var t = o.GetType(); t != null; t = t.BaseType) { var f = t.GetField(n, F); if (f != null) return f.GetValue(o); } return null; }
  static string ARQ => "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-12-07/combate_pipa/play/sonda_luta_" + NOME + ".txt";
  static float t0, prox, proxLog, tContato = -1f; static Jogo j; static Pipa p, alvo; static Jogador jog; static EditorApplication.CallbackFunction cb; static int fase, nivel0, corte0;
  static void Log(string s) { System.IO.File.AppendAllText(ARQ, $"{Time.time - t0:0.00} {s}\n"); }
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    PipaVerse.Demo.EstadoDemo.SemGravar = true;
    j = Object.FindFirstObjectByType<Jogo>(); jog = Object.FindFirstObjectByType<Jogador>(); p = (Pipa)Get(j, "pipa");
    alvo = Jogo.AlvoPilotoTeste;
    if (alvo == null || !Jogo.PilotoTeste) return "rode t06_piloto antes";
    if (p.state != EstadoPipa.Voando) return "pipa do jogador " + p.state;
    nivel0 = p.nivelLinha; if (NIVEL > 0) p.nivelLinha = NIVEL; corte0 = p.corteId;
    System.IO.File.WriteAllText(ARQ, $"jogador nivel={p.nivelLinha} (instalada {nivel0}) toques={TOQUES}/s | alvo {alvo.owner} nivel={alvo.nivelLinha} ritmo={alvo.frequenciaPuxoes:0.0}/s cortaLinhas={alvo.canCutLines}\n");
    t0 = Time.time; prox = 0f; proxLog = 0f; fase = 0; tContato = -1f;
    if (cb != null) EditorApplication.update -= cb; cb = Passo; EditorApplication.update += cb;
    return "luta instalada " + NOME;
  }
  static void Fim(string s) { Log(s); p.nivelLinha = nivel0; Jogo.PilotoTeste = false; EditorApplication.update -= cb; cb = null; }
  static void Passo() {
    if (!Application.isPlaying || p == null) { EditorApplication.update -= cb; cb = null; return; }
    float t = Time.time - t0;
    var e = (ControleEspacoPipa)Get(j, "espacoPipa");
    bool contato = p.emCorteT > 0f;
    if (contato && tContato < 0f) { tContato = t; Log("CONTATO começou"); }
    if (TOQUES > 0f && fase == 0 && contato) { Jogo.ToqueEspacoTeste = true; prox = t + 0.25f; fase = 1; }
    else if (TOQUES > 0f && fase >= 1 && t >= prox && p.state == EstadoPipa.Voando) { Jogo.ToqueEspacoTeste = true; prox += 1f / TOQUES; }
    if (t >= proxLog) { proxLog += 0.25f;
      Log($"{p.state} contato={contato} desgasteJog={p.lineWear:0.00} desgasteAlvo={alvo.lineWear:0.00} alvo={alvo.state} espaco={(e != null ? e.Estado.ToString() : "-")} puxoes={(e != null ? e.Puxoes : 0)} freq={p.frequenciaPuxoes:0.0} linha={p.lineLength:0.0} solta={p.linhaSolta:0.0} pose={Get(j, "poseAnt")} carretelChao={((CarretelNaMao)Get(j, "carretelJogador")).noChao}"); }
    if (p.state != EstadoPipa.Voando) { Fim($"JOGADOR CORTADO em {t:0.00}s (contato desde {tContato:0.00}) corteId={p.corteId} trecho={p.TrechoCortado:0.0} perda={p.PerdaCorte:0.0} estado={p.state}"); return; }
    if (alvo.state != EstadoPipa.Voando) { Fim($"ALVO CORTADO em {t:0.00}s (contato desde {tContato:0.00}) estado={alvo.state} trecho={alvo.TrechoCortado:0.0} perda={alvo.PerdaCorte:0.0}"); return; }
    if (t >= 90f) Fim("SEM CORTE em 90 s");
  }
}
