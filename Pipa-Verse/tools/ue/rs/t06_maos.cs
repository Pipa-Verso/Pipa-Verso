// 06/12 prova CQ item 2 (sem gravar): mãos girando o carretel no recolher. (a) câmera de retrato do jogo (CameraRig.retrato, a mesma
// das fotos do .exe) de frente, a 0,9 m das mãos; (b) 1ª pessoa com a pipa baixa (15°), onde mãos e carretel ficam na tela.
// 6 fotos por câmera a cada 0,4 s; [T06m] traz pose, quadro da pose e as mãos na tela da câmera do rig.
using UnityEngine; using System.Reflection; using System.Collections;
public static class Script { const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
  const string DIR = "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-12-06/correcoes_2005/provas/";
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); var jog = (PipaVerse.Jogador)j.GetType().GetField("jogador", F).GetValue(j);
    var mis = Object.FindFirstObjectByType<PipaVerse.Demo.Missao>(); var p = mis.pipaJogador; var rig = (PipaVerse.CameraRig)j.GetType().GetField("rig", F).GetValue(j);
    var avj = (PipaVerse.Avatares.AvatarJogador)j.GetType().GetField("avatarJogador", F).GetValue(j);   // o do jogador (no objeto do Jogo), não o da criação
    j.StartCoroutine(Roteiro(j, jog, p, rig, avj.AnimatorVisivel)); return "ok";
  }
  static bool prendendo; static MethodInfo olhar = typeof(PipaVerse.Jogo).GetMethod("ConferirOlhar", F), fim = typeof(PipaVerse.Jogo).GetMethod("ConferirFim", F);
  // pipa presa na elevação baixa (só a direção; o comprimento é o da linha que o recolher vai encurtando a 3 m/s)
  static IEnumerator Prender(PipaVerse.Pipa p, Vector3 w, float e, int cam0) { prendendo = true;
    while (prendendo && p.state == PipaVerse.EstadoPipa.Recolhendo) { p.position = p.Ancora + (w * Mathf.Cos(e) + Vector3.up * Mathf.Sin(e)) * p.lineLength; p.velocity = Vector3.zero; yield return null; } }
  static IEnumerator Roteiro(PipaVerse.Jogo j, PipaVerse.Jogador jog, PipaVerse.Pipa p, PipaVerse.CameraRig rig, Animator an) {
    foreach (int modo in new[] { 0, 1 }) {
      if (p.state == PipaVerse.EstadoPipa.Perdida) p.Pegar();
      if (p.state != PipaVerse.EstadoPipa.Voando) { p.Lancar(jog.PosicaoMao()); j.GetType().GetField("empinando", F).SetValue(j, true); yield return new WaitForSeconds(2f); }
      rig.primeiraPessoa = modo == 1; var w = p.position - p.Ancora; w.y = 0; w.Normalize(); float e = (modo == 0 ? 20f : 15f) * Mathf.Deg2Rad;
      p.position = p.Ancora + (w * Mathf.Cos(e) + Vector3.up * Mathf.Sin(e)) * 25f; p.velocity = Vector3.zero; p.lineLength = 25f; p.state = PipaVerse.EstadoPipa.Voando;
      yield return new WaitForSeconds(3f);
      PipaVerse.Jogo.RecolherSegurandoTeste = true; p.Recolher(); yield return new WaitForSeconds(0.8f);
      string cam = modo == 0 ? "frente" : "1p";
      j.StartCoroutine(Prender(p, w, e, cam0: modo));
      for (int k = 0; k < 6; k++) {
        var hl = an.GetBoneTransform(HumanBodyBones.LeftHand).position; var hr = an.GetBoneTransform(HumanBodyBones.RightHand).position; var mid = (hl + hr) * 0.5f;
        if (modo == 0) olhar.Invoke(j, new object[] { Vector3.zero, true, 1.8f });   // retrato do jogo (corpo visível, câmera de frente)
        yield return null; if (modo == 0) olhar.Invoke(j, new object[] { Vector3.zero, true, 1.8f }); yield return new WaitForEndOfFrame();
        var c = rig.camera; var a = c.WorldToViewportPoint(hl); var b = c.WorldToViewportPoint(hr);
        ScreenCapture.CaptureScreenshot(DIR + $"i2_maos_{cam}_{k}.png");
        Debug.Log($"[T06m] {cam} foto {k} estado={p.state} linha={p.lineLength:F1} pose={jog.PoseClipe} maos esq ({a.x:F2},{a.y:F2},{a.z:F2}) dir ({b.x:F2},{b.y:F2},{b.z:F2})");
        yield return new WaitForSeconds(0.4f);
      }
      rig.retrato = null; prendendo = false; fim.Invoke(j, null);
      float t = 0; while (p.state == PipaVerse.EstadoPipa.Recolhendo && t < 20f) { t += Time.deltaTime; yield return null; }
      PipaVerse.Jogo.RecolherSegurandoTeste = null;
    }
    rig.primeiraPessoa = false; Debug.Log("[T06m] fim");
  }
}
