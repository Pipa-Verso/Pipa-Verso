// 06/12 prova CQ item 4 (sem gravar, já na Arena): 40 s medindo as 26 pipas da turma (grupo 2): pulo no quadro em que enrosca
// (posição antes × depois de Embolada virar verdadeiro), linha visível (LineRenderer ligado, alfa) e fotos da disputa com a
// pipa do jogador no ar (a câmera olha o céu). [T06d] no log.
using UnityEngine; using System.Linq; using System.Reflection; using System.Collections; using System.Collections.Generic;
public static class Script { const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
  const string DIR = "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-12-06/correcoes_2005/provas/";
  static object G(object o, string n) { for (var t = o.GetType(); t != null; t = t.BaseType) { var f = t.GetField(n, F); if (f != null) return f.GetValue(o); var p = t.GetProperty(n, F); if (p != null) return p.GetValue(o); } return null; }
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); var jog = (PipaVerse.Jogador)j.GetType().GetField("jogador", F).GetValue(j);
    var mis = Object.FindFirstObjectByType<PipaVerse.Demo.Missao>(); var p = mis.pipaJogador; var rig = (PipaVerse.CameraRig)j.GetType().GetField("rig", F).GetValue(j);
    var ks = new List<PipaVerse.Pipa>(); foreach (var e in (IList)G(mis, "praca_")) if ((int)G(e, "grupo") == 2) ks.Add((PipaVerse.Pipa)G(e, "kite"));
    if (p.state == PipaVerse.EstadoPipa.Perdida) p.Pegar();
    if (p.state != PipaVerse.EstadoPipa.Voando) { p.Lancar(jog.PosicaoMao()); j.GetType().GetField("empinando", F).SetValue(j, true); }
    rig.primeiraPessoa = false; j.StartCoroutine(Roteiro(ks, p)); return $"{ks.Count} pipas da turma";
  }
  static IEnumerator Roteiro(List<PipaVerse.Pipa> ks, PipaVerse.Pipa p) {
    yield return new WaitForSeconds(2f);
    var w = p.position - p.Ancora; w.y = 0; w.Normalize(); float e = 50f * Mathf.Deg2Rad; p.position = p.Ancora + (w * Mathf.Cos(e) + Vector3.up * Mathf.Sin(e)) * 40f; p.velocity = Vector3.zero; p.lineLength = 40f;
    var ant = new Vector3[ks.Count]; var emb = new bool[ks.Count]; for (int i = 0; i < ks.Count; i++) { ant[i] = ks[i].position; emb[i] = ks[i].Embolada; }
    int enroscos = 0; float piorPulo = 0f, piorVel = 0f; int fotos = 0; int amostras = 0, semLinha = 0; float alfaMin = 1f;
    for (float t = 0; t < 40f; t += Time.deltaTime) {
      for (int i = 0; i < ks.Count; i++) { var k = ks[i]; bool eb = k.Embolada;
        if (eb && !emb[i]) { enroscos++; float d = Vector3.Distance(k.position, ant[i]); float esperado = ks[i].velocity.magnitude * Time.deltaTime; piorPulo = Mathf.Max(piorPulo, d - esperado); piorVel = Mathf.Max(piorVel, d);
          Debug.Log($"[T06d] enroscou {i}: deslocamento no quadro {d * 100f:F1} cm (vel×dt {esperado * 100f:F1} cm)"); }
        emb[i] = eb; ant[i] = k.position;
        if (k.state == PipaVerse.EstadoPipa.Voando && k.InWorld) { amostras++; var l = k.Linha; if (l == null || !l.enabled || l.positionCount < 2) semLinha++; else alfaMin = Mathf.Min(alfaMin, l.startColor.a); } }
      if (fotos < 3 && t >= 8f + fotos * 10f) { ScreenCapture.CaptureScreenshot(DIR + $"i4_arena_{fotos}.png"); Debug.Log($"[T06d] foto {fotos} no ar {ks.Count(k => k.state == PipaVerse.EstadoPipa.Voando)}/{ks.Count}"); fotos++; }
      yield return null; }
    Debug.Log($"[T06d] fim: enroscos {enroscos}, maior deslocamento no quadro do enrosco {piorVel * 100f:F1} cm (acima do vel×dt: {piorPulo * 100f:F1} cm); amostras de pipa no ar {amostras}, sem linha {semLinha}, alfa mínimo da linha {alfaMin:F2}");
  }
}
