// 06/12 prova CQ item 2 (sem gravar): rajada do recolher em 3ª e em 1ª pessoa. Pipa posta a 30 m / 45°, recolhe (3 m/s, pose de
// girar) e tira 8 fotos (a cada 0,5 s, tamanho 2×) por câmera; [T06r] traz a posição das duas mãos na tela (para o recorte em zoom).
using UnityEngine; using System.Reflection; using System.Collections;
public static class Script { const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
  const string DIR = "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-12-06/correcoes_2005/provas/";
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); var jog = (PipaVerse.Jogador)j.GetType().GetField("jogador", F).GetValue(j);
    var mis = Object.FindFirstObjectByType<PipaVerse.Demo.Missao>(); var p = mis.pipaJogador;
    var rig = (PipaVerse.CameraRig)j.GetType().GetField("rig", F).GetValue(j);
    var avj = jog.GetComponentInChildren<PipaVerse.Avatares.AvatarJogador>(true); if (avj == null) avj = Object.FindFirstObjectByType<PipaVerse.Avatares.AvatarJogador>();
    j.StartCoroutine(Roteiro(j, jog, p, rig, avj != null ? avj.AnimatorVisivel : null)); return $"pipa {p.state} animator {(avj != null && avj.AnimatorVisivel != null)}";
  }
  static IEnumerator Roteiro(PipaVerse.Jogo j, PipaVerse.Jogador jog, PipaVerse.Pipa p, PipaVerse.CameraRig rig, Animator an) {
    foreach (bool fp in new[] { false, true }) {
      if (p.state == PipaVerse.EstadoPipa.Perdida) p.Pegar();
      if (p.state != PipaVerse.EstadoPipa.Voando) { p.Lancar(jog.PosicaoMao()); j.GetType().GetField("empinando", F).SetValue(j, true); yield return new WaitForSeconds(2f); }
      rig.primeiraPessoa = fp; var w = p.position - p.Ancora; w.y = 0; w.Normalize(); float e = 45f * Mathf.Deg2Rad;
      p.position = p.Ancora + (w * Mathf.Cos(e) + Vector3.up * Mathf.Sin(e)) * 30f; p.velocity = Vector3.zero; p.lineLength = 30f;
      yield return new WaitForSeconds(4f);
      PipaVerse.Jogo.RecolherSegurandoTeste = true; p.Recolher(); yield return new WaitForSeconds(1f);
      string cam = fp ? "1p" : "3p";
      for (int k = 0; k < 8; k++) {
        yield return new WaitForEndOfFrame();
        var c = Camera.main; string maos = "-";
        if (an != null && c != null) { var me = c.WorldToViewportPoint(an.GetBoneTransform(HumanBodyBones.LeftHand).position); var md = c.WorldToViewportPoint(an.GetBoneTransform(HumanBodyBones.RightHand).position);
          maos = $"esq {me.x:F3} {me.y:F3} {me.z:F2} dir {md.x:F3} {md.y:F3} {md.z:F2}"; }
        ScreenCapture.CaptureScreenshot(DIR + $"i2_{cam}_{k}.png", 2);
        Debug.Log($"[T06r] {cam} foto {k} estado={p.state} linha={p.lineLength:F1} pose={jog.PoseClipe} tela {Screen.width}x{Screen.height} maos {maos}");
        yield return new WaitForSeconds(0.5f);
      }
      float t = 0; while (p.state == PipaVerse.EstadoPipa.Recolhendo && t < 20f) { t += Time.deltaTime; yield return null; }
      PipaVerse.Jogo.RecolherSegurandoTeste = null;
    }
    rig.primeiraPessoa = false; Debug.Log("[T06r] fim");
  }
}
