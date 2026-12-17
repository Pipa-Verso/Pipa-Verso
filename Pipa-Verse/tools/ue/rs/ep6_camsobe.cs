// 03/12/2026 (ep. 6, plano 3): câmera DO JOGO sobe o olhar (pitch 0,02 → 0,75 rad) em 5 s, de lado para o vento, mostrando a praça e as pipas.
using System.Collections; using System.Reflection; using UnityEngine;
public static class Script { const BindingFlags F = BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public;
  public static string Run() { if (!Application.isPlaying) return "fora do Play"; var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); j.StartCoroutine(Cam(j)); return "câmera subindo"; }
  static IEnumerator Cam(PipaVerse.Jogo j) {
    var rig = (PipaVerse.CameraRig)typeof(PipaVerse.Jogo).GetField("rig",F).GetValue(j); float tx = rig.taxaAssistencia, yaw0 = rig.yaw + 0.6f; rig.taxaAssistencia = 0f;
    for (float t = 0; t < 6f && Application.isPlaying; t += Time.deltaTime) { float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((t - 0.5f) / 5f));
      rig.primeiraPessoa = false; rig.distancia = Mathf.Lerp(9f, 6f, k); rig.yaw = yaw0 + 0.15f * k; rig.pitch = Mathf.Lerp(0.02f, 0.75f, k); yield return null; }
    rig.taxaAssistencia = tx; }
}
