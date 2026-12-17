// 06/12 teste itens 1/2 (sem gravar): lança a pipa do jogador, solta linha até 60 m (câmera 3ª pessoa) e recolhe segurando (F)
using UnityEngine; using System.Reflection; using System.Collections;
public static class Script { const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    PipaVerse.Demo.EstadoDemo.SemGravar = true;
    var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); var jog = (PipaVerse.Jogador)j.GetType().GetField("jogador", F).GetValue(j);
    var mis = Object.FindFirstObjectByType<PipaVerse.Demo.Missao>(); var p = mis.pipaJogador;
    if (p.state == PipaVerse.EstadoPipa.Perdida) p.Pegar();
    if (p.state == PipaVerse.EstadoPipa.Guardada) { p.Lancar(jog.PosicaoMao()); j.GetType().GetField("empinando", F).SetValue(j, true); }
    j.StartCoroutine(Roteiro(p)); return $"pipa {p.state} linha {p.lineLength:0}";
  }
  static IEnumerator Roteiro(PipaVerse.Pipa p) {
    float t = 0; while (p.lineLength < 60f && t < 90f) { PipaVerse.Jogo.SoltarTeste = true; t += Time.deltaTime; yield return null; }
    PipaVerse.Jogo.SoltarTeste = null; Debug.Log($"[T06] soltou até {p.lineLength:0} m em {t:0} s; segurando 10 s");
    yield return new WaitForSeconds(10f);
    PipaVerse.Jogo.RecolherSegurandoTeste = true; p.Recolher(); Debug.Log("[T06] recolhendo");
    t = 0; while (p.state == PipaVerse.EstadoPipa.Recolhendo && t < 60f) { t += Time.deltaTime; yield return null; }
    PipaVerse.Jogo.RecolherSegurandoTeste = null; Debug.Log($"[T06] fim recolher em {t:0.0} s estado {p.state} linha {p.lineLength:0.0}");
  }
}
