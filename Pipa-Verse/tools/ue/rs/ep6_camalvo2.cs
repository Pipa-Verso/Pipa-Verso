// 03/12/2026 (ep. 6, Cena 4) — camalvo2: igual ao ep6_camalvo, com os ganhos fixos da tomada aprovada (corte17).
// câmera DO JOGO (CameraRig + FOV da câmera principal, nada de câmera nova) que mira o meio entre a pipa do
// jogador e a pipa alvo do piloto (Jogo.AlvoPilotoTeste) por realimentação: a cada quadro mede onde o meio cai na tela
// (WorldToViewportPoint) e corrige yaw/pitch; ajusta o FOV (28–55°) para as duas pipas ocuparem ~45% da altura.
// Quando o alvo passa a Cortada: segura 1 s e depois sobe o olhar +0,35 rad em 3 s abrindo o FOV, devolve tudo ao fim.
using System.Collections; using System.Reflection; using UnityEngine;
public static class Script { const BindingFlags F = BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public;
  public static string Run() { if (!Application.isPlaying) return "fora do Play";
    var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); var alvo = PipaVerse.Jogo.AlvoPilotoTeste;
    if (alvo == null) return "sem alvo do piloto";
    j.StartCoroutine(Cam(j, alvo)); return $"câmera mirando as duas pipas; alvo {alvo.state}"; }
  static IEnumerator Cam(PipaVerse.Jogo j, PipaVerse.Pipa alvo) {
    var rig = (PipaVerse.CameraRig)typeof(PipaVerse.Jogo).GetField("rig",F).GetValue(j);
    var p = Object.FindFirstObjectByType<PipaVerse.Demo.Missao>().pipaJogador;
    var cam = Camera.main; float fov0 = cam.fieldOfView, fov = fov0, tx = rig.taxaAssistencia; rig.taxaAssistencia = 0f;
    float yaw = rig.yaw, pitch = Mathf.Max(rig.pitch, 0.4f), t = 0f, cortadaEm = -1f, pCorte = 0f, fCorte = 0f;
    // calibração: mede quanto o meio anda na tela para +0,04 rad de yaw e de pitch (o sentido do rig não é suposto)
    System.Func<Vector3> M = () => cam.WorldToViewportPoint((p.position + alvo.position) * 0.5f);
    rig.primeiraPessoa = false; rig.distancia = 9f; cam.fieldOfView = 34f; fov = 34f;
    for (int i = 0; i < 4; i++) { rig.yaw = yaw; rig.pitch = pitch; yield return null; }
    var v0 = M(); for (int i = 0; i < 3; i++) { rig.yaw = yaw + 0.04f; rig.pitch = pitch; yield return null; }
    float gx = (M().x - v0.x) / 0.04f; for (int i = 0; i < 3; i++) { rig.yaw = yaw; rig.pitch = pitch + 0.04f; yield return null; }
    float gy = (M().y - v0.y) / 0.04f; for (int i = 0; i < 3; i++) { rig.yaw = yaw; rig.pitch = pitch; yield return null; }
    Debug.Log($"[ep6_camalvo2] medido gx={gx:0.00} gy={gy:0.00} (usa os da tomada aprovada)"); gx = 1.47f; gy = -1.21f;   // 03/12: a medida varia com a pipa em movimento
    Debug.Log($"[ep6_camalvo] gx={gx:0.00} gy={gy:0.00}");
    while (Application.isPlaying && t < 60f) {
      t += Time.deltaTime;
      if (cortadaEm < 0f && alvo.state == PipaVerse.EstadoPipa.Cortada) { cortadaEm = t; }
      if (cortadaEm < 0f || t - cortadaEm < 1f) {
        var meio = (p.position + alvo.position) * 0.5f; var v = cam.WorldToViewportPoint(meio);
        if (v.z > 0f) { yaw -= Mathf.Clamp((v.x - 0.5f) / gx, -0.3f, 0.3f) * Mathf.Min(1f, Time.deltaTime * 5f); pitch -= Mathf.Clamp((v.y - 0.55f) / gy, -0.3f, 0.3f) * Mathf.Min(1f, Time.deltaTime * 5f); }
        var a = cam.WorldToViewportPoint(p.position); var b = cam.WorldToViewportPoint(alvo.position);
        float sep = Mathf.Max(Mathf.Abs(a.y - b.y), Mathf.Abs(a.x - b.x) * 0.5625f);
        if (a.z > 0f && b.z > 0f) fov = Mathf.Clamp(fov * Mathf.Lerp(1f, Mathf.Clamp(sep / 0.40f, 0.7f, 1.4f), Time.deltaTime * 1.0f), 22f, 50f);
        pitch = Mathf.Clamp(pitch, 0.1f, 1.3f); pCorte = pitch; fCorte = fov;
      } else {
        float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((t - cortadaEm - 1f) / 3f));
        pitch = Mathf.Min(1.4f, pCorte + 0.35f * k); fov = Mathf.Lerp(fCorte, fov0, k);
        if (t - cortadaEm > 6f) break;
      }
      rig.primeiraPessoa = false; rig.distancia = 9f; rig.yaw = yaw; rig.pitch = pitch; cam.fieldOfView = fov; yield return null; }
    rig.taxaAssistencia = tx; cam.fieldOfView = fov0;
  }
}
