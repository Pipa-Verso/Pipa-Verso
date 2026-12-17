// 06/12 teste item 1 (sem gravar): lança, passa para a 3ª pessoa (como a tecla V) e deixa 25 s; o log [CAM3P] mede a pipa na tela
using UnityEngine; using System.Reflection; using System.Collections;
public static class Script { const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); var jog = (PipaVerse.Jogador)j.GetType().GetField("jogador", F).GetValue(j);
    var mis = Object.FindFirstObjectByType<PipaVerse.Demo.Missao>(); var p = mis.pipaJogador;
    var rig = (PipaVerse.CameraRig)j.GetType().GetField("rig", F).GetValue(j);
    if (p.state == PipaVerse.EstadoPipa.Perdida) p.Pegar();
    if (p.state == PipaVerse.EstadoPipa.Guardada) { p.Lancar(jog.PosicaoMao()); j.GetType().GetField("empinando", F).SetValue(j, true); }
    j.StartCoroutine(Roteiro(p, rig)); return $"pipa {p.state}";
  }
  static IEnumerator Roteiro(PipaVerse.Pipa p, PipaVerse.CameraRig rig) {
    yield return new WaitForSeconds(3f); rig.primeiraPessoa = false; Debug.Log("[T06c] 3ª pessoa");
    yield return new WaitForSeconds(25f);
    PipaVerse.Jogo.RecolherSegurandoTeste = true; p.Recolher();
    float t = 0; while (p.state == PipaVerse.EstadoPipa.Recolhendo && t < 30f) { t += Time.deltaTime; yield return null; }
    PipaVerse.Jogo.RecolherSegurandoTeste = null; Debug.Log($"[T06c] fim");
  }
}
