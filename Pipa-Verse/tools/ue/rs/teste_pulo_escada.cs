// 03/11/2026: o Espaço na escada pula? Para os 6 lances mais perto do início: põe o jogador no meio do lance virado para cima,
// anda 40 passos fixos subindo e aperta pular num passo; mede a subida da cápsula acima do degrau e se virou travessia.
using UnityEngine; using System.Linq; using System.Text; using System.Reflection;
public static class Script { public static string Run() {
  if (!Application.isPlaying) return "ERRO: fora do Play";
  var j = Object.FindFirstObjectByType<PipaVerse.Jogador>(); var cc = j.GetComponent<CharacterController>();
  var vs = typeof(PipaVerse.Jogador).GetField("verticalSpeed", BindingFlags.NonPublic | BindingFlags.Instance);
  var ini = j.transform.position; var sb = new StringBuilder(); const float dt = 1f / 60f;
  int ok = 0, n = 0;
  foreach (var e in PipaVerse.Escadas.Todas.Where(x => x.degraus >= 6).OrderBy(x => (new Vector3(x.ox, 0, x.oz) - ini).sqrMagnitude).Take(6)) {
    float s = Mathf.Lerp(e.sIni, e.sFim, 0.35f), y = e.baseY + e.espelho * e.degraus * 0.35f + 0.1f;
    cc.enabled = false; j.transform.position = e.Ponto(s, 0f, y + 1.0f); cc.enabled = true;
    var it = new PipaVerse.Intencao { dir = e.Dir.normalized * 0.6f };
    for (int i = 0; i < 40; i++) j.PassoFixo(dt, it);
    float y0 = j.transform.position.y; bool escalou = false; float maxV = 0f, maxSobe = 0f;
    it.jump = true; j.PassoFixo(dt, it); it.jump = false;
    maxV = (float)vs.GetValue(j);
    for (int i = 0; i < 45; i++) { j.PassoFixo(dt, it); escalou |= j.Escalando; maxSobe = Mathf.Max(maxSobe, j.transform.position.y - y0); }
    // subindo a escada a 0,6 da caminhada o corpo sobe ~0,3 m em 0,75 s sozinho: pulo de verdade passa bem disso
    bool pulou = maxV > 4f && !escalou;
    n++; if (pulou) ok++;
    sb.AppendLine($"lance {e.id} ({e.degraus} degraus): vel vertical no pulo {maxV:F2} m/s, subiu {maxSobe:F2} m, travessia {escalou} -> {(pulou ? "PULOU" : "NÃO PULOU")}");
  }
  cc.enabled = false; j.transform.position = ini; cc.enabled = true;
  return $"{ok}/{n} lances com pulo\n" + sb;
} }
