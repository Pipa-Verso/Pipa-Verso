// 06/12 prova CQ item 1 (sem gravar): pipa do jogador a L m de linha e elevação ~61° (cenário da foto do Eduardo), 3ª pessoa.
// Põe a pipa a favor do vento (posição = âncora + L·(cos e·vento + sen e·cima)), vento 12 m/s; deixa a física seguir 14 s e
// tira foto aos 10 s. O log [CAM3P] do Jogo mede a pipa na tela a cada 0,5 s; [T06h] diz L, elevação real (da mão) e a foto.
using UnityEngine; using System.Reflection; using System.Collections;
public static class Script { const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
  const string DIR = "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-12-06/correcoes_2005/provas/";
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); var jog = (PipaVerse.Jogador)j.GetType().GetField("jogador", F).GetValue(j);
    var mis = Object.FindFirstObjectByType<PipaVerse.Demo.Missao>(); var p = mis.pipaJogador;
    var rig = (PipaVerse.CameraRig)j.GetType().GetField("rig", F).GetValue(j);
    var vento = (PipaVerse.Vento)j.GetType().GetField("vento", F).GetValue(j);
    if (p.state == PipaVerse.EstadoPipa.Perdida) p.Pegar();
    if (p.state == PipaVerse.EstadoPipa.Guardada) { p.Lancar(jog.PosicaoMao()); j.GetType().GetField("empinando", F).SetValue(j, true); }
    j.StartCoroutine(Roteiro(p, rig, vento)); return $"pipa {p.state} vento {vento.velocidade}";
  }
  static IEnumerator Roteiro(PipaVerse.Pipa p, PipaVerse.CameraRig rig, PipaVerse.Vento vento) {
    float v0 = vento.velocidade; vento.velocidade = 12f;
    yield return new WaitForSeconds(4f); rig.primeiraPessoa = false;
    foreach (float L in new[] { 10f, 30f, 44f, 50f }) {
      var w = vento.DirecaoBase(); w.y = 0; w.Normalize(); var lado = Vector3.Cross(Vector3.up, w);
      // pior caso primeiro: pipa salta de 5° para 61° num quadro (mais rápido que qualquer subida real); depois fica presa a 61° ± 4°
      // girando devagar (0,25 Hz), como pipa no alto balançando — a câmera tem de manter 100% dentro
      p.position = p.Ancora + (w * Mathf.Cos(0.087f) + Vector3.up * Mathf.Sin(0.087f)) * L; p.lineLength = L; p.state = PipaVerse.EstadoPipa.Voando; yield return new WaitForSeconds(1.5f);
      Debug.Log($"[T06h] L={L} salto 5°→61°");
      float minE = 90f, maxE = 0f; bool fotoL = false;
      for (float t = 0; t < 14f; t += Time.deltaTime) {
        float e = (61f + 4f * Mathf.Sin(t * 1.57f)) * Mathf.Deg2Rad; float az = 6f * Mathf.Cos(t * 1.57f) * Mathf.Deg2Rad;
        var hdir = (w * Mathf.Cos(az) + lado * Mathf.Sin(az)).normalized;
        p.position = p.Ancora + (hdir * Mathf.Cos(e) + Vector3.up * Mathf.Sin(e)) * L; p.velocity = Vector3.zero; p.lineLength = L; p.state = PipaVerse.EstadoPipa.Voando;
        var d = p.position - p.Ancora; float el = Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg; minE = Mathf.Min(minE, el); maxE = Mathf.Max(maxE, el);
        if (!fotoL && t >= 10f) { fotoL = true; ScreenCapture.CaptureScreenshot(DIR + $"i1_3p_{L:0}m.png"); Debug.Log($"[T06h] foto L={L} elev={el:F1}°"); }
        yield return null; }
      Debug.Log($"[T06h] L={L} elevação (da mão) {minE:F1}…{maxE:F1}° estado {p.state}");
    }
    vento.velocidade = v0; Debug.Log("[T06h] fim");
  }
}
