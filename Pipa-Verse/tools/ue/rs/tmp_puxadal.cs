// 08/12/2026 (sessão 0f182f76): prova da correção do PoseCalculadaGenies (48c81cc53). Solta a pipa do jogador onde ele está, espera 3 s
// e dá 12 toques de Espaço (Jogo.ToqueEspacoTeste) a cada 0,25 s: a puxada (pose_reu_puxar, 70 ossos) entra misturada com a pose da pipa
// (58 ossos). Conta os quadros em que essa mistura aconteceu. Arg "ler" devolve o resumo.
using UnityEngine;
public static class Script { const string K = "tmp_puxada";
  public static string Run() {
    string arg = "ler";
    if (arg == "ler") { var f = System.AppDomain.CurrentDomain.GetData(K) as System.Func<string>; return f == null ? "nada" : f(); }
    var fl = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic;
    var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); var jog = PipaVerse.Jogador.Atual;
    var p = (PipaVerse.Pipa)typeof(PipaVerse.Jogo).GetField("pipa", fl).GetValue(j);
    p.Lancar(jog.PosicaoMao()); typeof(PipaVerse.Jogo).GetField("empinando", fl).SetValue(j, true);
    float t0 = Time.time, prox = t0 + 3f; int toques = 0, mistura = 0, puxada = 0; string estados = "";
    System.AppDomain.CurrentDomain.SetData(K, (System.Func<string>)(() => $"toques {toques} | quadros com a puxada {puxada} | quadros puxada(70)×pose da pipa(58) misturadas {mistura} | estado da pipa {p.state} | modos {estados}"));
    UnityEngine.Events.UnityAction cb = null;
    cb = () => { if (Time.time > t0 + 8f) { Application.onBeforeRender -= cb; return; }
      if (Time.time >= prox && toques < 12 && Time.time > t0 + 3f) { PipaVerse.Jogo.ToqueEspacoTeste = true; toques++; prox = Time.time + 0.25f; }
      if (jog.PoseClipe == "pose_reu_puxar") { puxada++; if (jog.PoseTransicao && !string.IsNullOrEmpty(jog.PoseClipe2) && jog.PoseClipe2 != "pose_reu_puxar") mistura++; }
      var m = j.EspacoPipa != null ? j.EspacoPipa.Estado.ToString() : "-"; if (!estados.EndsWith(m)) estados += (estados.Length > 0 ? ">" : "") + m; };
    Application.onBeforeRender += cb; return "solta, estado " + p.state;
  } }
