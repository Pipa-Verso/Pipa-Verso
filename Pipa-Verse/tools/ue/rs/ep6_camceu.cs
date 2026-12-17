// 03/12/2026 (ep. 6, plano 3): câmera DO JOGO virada para onde há mais pipas das crianças no ar; sobe o olhar de 0,05 a 0,85 rad em 5 s.
using System.Collections; using System.Linq; using System.Reflection; using UnityEngine;
public static class Script { const BindingFlags F = BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public;
  public static string Run() { if (!Application.isPlaying) return "fora do Play"; var j = Object.FindFirstObjectByType<PipaVerse.Jogo>();
    var jog = (PipaVerse.Jogador)typeof(PipaVerse.Jogo).GetField("jogador",F).GetValue(j); var pe = jog.Posicao;
    var ks = Object.FindObjectsByType<PipaVerse.Demo.Missao>(FindObjectsSortMode.None).SelectMany(m => ((System.Collections.IEnumerable)m.GetType().GetField("praca_",F).GetValue(m)).Cast<object>())
      .Select(e => (PipaVerse.Pipa)e.GetType().GetField("kite",F).GetValue(e)).Where(k => k != null && k.Active && k.position.y > pe.y + 8f).ToList();
    if (ks.Count == 0) return "sem pipas no ar";
    // direção com mais pipas num cone de 35°
    float melhor = 0; int n = 0; for (int a = 0; a < 36; a++) { float y = a * 10f * Mathf.Deg2Rad; var d = new Vector3(Mathf.Sin(y), 0, -Mathf.Cos(y));
      int c = ks.Count(k => { var v = k.position - pe; v.y = 0; return v.magnitude < 140f && Vector3.Angle(v, d) < 35f; }); if (c > n) { n = c; melhor = y; } }
    j.StartCoroutine(Cam(j, melhor)); return $"{ks.Count} pipas no ar; virado para {melhor * Mathf.Rad2Deg:0}° com {n} no cone"; }
  static IEnumerator Cam(PipaVerse.Jogo j, float yaw) { var rig = (PipaVerse.CameraRig)typeof(PipaVerse.Jogo).GetField("rig",F).GetValue(j); float tx = rig.taxaAssistencia; rig.taxaAssistencia = 0f;
    for (float t = 0; t < 7f && Application.isPlaying; t += Time.deltaTime) { float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((t - 0.6f) / 5f));
      rig.primeiraPessoa = false; rig.distancia = Mathf.Lerp(8f, 5f, k); rig.yaw = yaw; rig.pitch = Mathf.Lerp(0.05f, 0.85f, k); yield return null; }
    rig.taxaAssistencia = tx; }
}
