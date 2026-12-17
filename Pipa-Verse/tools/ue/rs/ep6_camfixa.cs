// 03/12/2026 (ep. 6): durante @ARG@ s a câmera DO JOGO (CameraRig) fica atrás do jogador mirando entre ele e a pipa dele (yaw/pitch a cada quadro).
using System.Collections; using System.Reflection; using UnityEngine;
public static class Script { const BindingFlags F = BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public;
  public static string Run() { if (!Application.isPlaying) return "fora do Play";
    var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); j.StartCoroutine(Cam(j, float.Parse("@ARG@", System.Globalization.CultureInfo.InvariantCulture))); return "câmera presa @ARG@ s"; }
  static IEnumerator Cam(PipaVerse.Jogo j, float seg) {
    var jog = (PipaVerse.Jogador)typeof(PipaVerse.Jogo).GetField("jogador",F).GetValue(j);
    var rig = (PipaVerse.CameraRig)typeof(PipaVerse.Jogo).GetField("rig",F).GetValue(j);
    var p = Object.FindFirstObjectByType<PipaVerse.Demo.Missao>().pipaJogador;
    float t0 = Time.time, tx = rig.taxaAssistencia, yaw = rig.yaw, pitch = 0.25f; rig.taxaAssistencia = 0f;
    while (Time.time - t0 < seg && Application.isPlaying) {
      var pe = jog.Posicao; var alvo = p.InWorld ? p.position : pe + Vector3.up * 20f + jog.transform.forward * 15f;
      float dx = alvo.x - pe.x, dz = alvo.z - pe.z, d = Mathf.Max(1f, Mathf.Sqrt(dx*dx+dz*dz));
      float yw = Mathf.Atan2(dx, -dz), pt = Mathf.Clamp(Mathf.Atan2(alvo.y - pe.y - 1.6f, d) * 0.55f, 0.22f, 0.45f);
      yaw = Mathf.LerpAngle(yaw * Mathf.Rad2Deg, yw * Mathf.Rad2Deg, 0.04f) * Mathf.Deg2Rad; pitch = Mathf.Lerp(pitch, pt, 0.04f);
      rig.primeiraPessoa = false; rig.distancia = 6.5f; rig.yaw = yaw; rig.pitch = pitch; yield return null; }
    rig.taxaAssistencia = tx;
  }
}
