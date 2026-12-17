// 03/12/2026 (ep. 6, Cena 4): tomada controlada do corte. Câmera DO JOGO (CameraRig) FIXA, calculada uma vez no meio entre a pipa do
// jogador e a pipa alvo do piloto (Jogo.AlvoPilotoTeste), distância 11 m, para as duas pipas e o cruzamento das linhas ficarem no quadro.
// Quando o alvo passa a Cortada, espera 1 s e sobe o olhar +0,40 rad em 3 s (o "a câmera sobe" do plano 3), depois devolve a assistência.
// Só no Play, só campos do rig (nada de câmera nova).
using System.Collections; using System.Reflection; using UnityEngine;
public static class Script { const BindingFlags F = BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public;
  public static string Run() { if (!Application.isPlaying) return "fora do Play";
    var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); var alvo = PipaVerse.Jogo.AlvoPilotoTeste;
    if (alvo == null) return "sem alvo do piloto";
    j.StartCoroutine(Cam(j, alvo)); return $"câmera fixa no meio das duas pipas; alvo {alvo.state}"; }
  static IEnumerator Cam(PipaVerse.Jogo j, PipaVerse.Pipa alvo) {
    var jog = (PipaVerse.Jogador)typeof(PipaVerse.Jogo).GetField("jogador",F).GetValue(j);
    var rig = (PipaVerse.CameraRig)typeof(PipaVerse.Jogo).GetField("rig",F).GetValue(j);
    var p = Object.FindFirstObjectByType<PipaVerse.Demo.Missao>().pipaJogador;
    float tx = rig.taxaAssistencia; rig.taxaAssistencia = 0f;
    var pe = jog.Posicao; var meio = (p.position + alvo.position) * 0.5f;
    float dx = meio.x - pe.x, dz = meio.z - pe.z, d = Mathf.Max(1f, Mathf.Sqrt(dx*dx+dz*dz));
    float yaw = Mathf.Atan2(dx, -dz), pitch = Mathf.Clamp(Mathf.Atan2(meio.y - pe.y - 1.6f, d), 0.25f, 0.95f);
    float t = 0f, cortadaEm = -1f, p0 = pitch;
    while (Application.isPlaying && t < 60f) {
      t += Time.deltaTime;
      if (cortadaEm < 0f && alvo.state == PipaVerse.EstadoPipa.Cortada) cortadaEm = t;
      float pt = p0;
      if (cortadaEm >= 0f) { float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((t - cortadaEm - 1f) / 3f)); pt = Mathf.Min(1.2f, p0 + 0.40f * k); if (t - cortadaEm > 6f) break; }
      rig.primeiraPessoa = false; rig.distancia = 11f; rig.yaw = yaw; rig.pitch = pt; yield return null; }
    rig.taxaAssistencia = tx;
  }
}
