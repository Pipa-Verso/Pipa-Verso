// T33 29/10/2026: grava em Play uma sequência do pulo (ARG = andar | correr): anda/corre em linha reta 1,6 s, pula,
// e tira ~12 prints de 0,07 s em 0,07 s com log do clipe tocado e da velocidade. Usa os ganchos Jogo.DirTeste/CorrerTeste/PularTeste.
using UnityEngine; using UnityEditor; using System.IO; using System.Text;
public static class Script {
  const string Pasta = "D:/Pipa Verse/Pipa-Verse/tools/agentes_21-10/APROVACAO_29-10/T33_pulo_correndo/";
  public static string Run() {
    if (!EditorApplication.isPlaying) return "fora do Play";
    string modo = "@ARG@";
    var j = PipaVerse.Jogador.Atual; if (j == null) return "sem jogador";
    // direção mais livre (16 rumos, SphereCast na altura do peito): na 1ª tentativa ele batia numa parede a ~1 m
    // rumo com chão plano (sem meio-fio/degrau: na 3ª tentativa a descida do meio-fio congelou a corrida) e sem obstáculo
    Vector3 fwd = Vector3.forward; float melhor = -1f; var p0 = j.transform.position;
    for (int k = 0; k < 16; k++) { var d = Quaternion.Euler(0, k * 22.5f, 0) * Vector3.forward; float ok = 0f;
      for (float s = 0.5f; s <= 14f; s += 0.5f) {
        var q = p0 + d * s;
        if (!Physics.Raycast(q + Vector3.up * 1.5f, Vector3.down, out var hc, 3f, ~0, QueryTriggerInteraction.Ignore) || Mathf.Abs(hc.point.y - p0.y) > 0.06f) break;
        if (Physics.SphereCast(p0 + Vector3.up * 0.45f, 0.35f, d, out var h1, s, ~0, QueryTriggerInteraction.Ignore)) break;
        if (Physics.SphereCast(p0 + Vector3.up * 1.2f, 0.35f, d, out var h2, s, ~0, QueryTriggerInteraction.Ignore)) break;
        ok = s; }
      if (ok > melhor) { melhor = ok; fwd = d; } }
    PipaVerse.Jogo.DirTeste = fwd; PipaVerse.Jogo.CorrerTeste = modo == "correr";
    var log = new StringBuilder(); log.AppendLine($"livre={melhor:F1}m rumo={fwd} pos={j.transform.position}"); log.AppendLine($"modo={modo} andar={j.andar} correr={j.correr}");
    double t0 = EditorApplication.timeSinceStartup; float tJogo0 = Time.time; bool pulou = false; int n = 0; float proxFoto = 0f; float tPulo = 0f; float proxDiag = 0f;
    Vector3 pAnt = j.transform.position; float tAnt = Time.time; int quadro = -1;
    EditorApplication.CallbackFunction cb = null;
    cb = () => {
      if (!EditorApplication.isPlaying) { EditorApplication.update -= cb; return; }
      if (Time.frameCount == quadro) return; quadro = Time.frameCount;
      float t = Time.time - tJogo0; var p = j.transform.position; float dtv = Mathf.Max(1e-4f, Time.time - tAnt);
      float vh = new Vector2(p.x - pAnt.x, p.z - pAnt.z).magnitude / dtv; pAnt = p; tAnt = Time.time;
      string anim = j.personagem != null ? j.personagem.Animacao : "?";
      if (!pulou && t >= proxDiag) { log.AppendLine($"pre t={t:F2} anim={anim} speed={j.speed:F2} vh={vh:F2} cong={j.congelado} pose={j.poseFixa} ts={Time.timeScale:F2} dir={PipaVerse.Jogo.DirTeste} intent={j.UltimaIntencao?.dir}"); proxDiag = t + 0.3f; }
      if (!pulou && t >= 1.6f) { log.AppendLine($"t={t:F2} PULO speed={j.speed:F2} vh={vh:F2} anim={anim} grounded={j.grounded}"); PipaVerse.Jogo.PularTeste = true; pulou = true; tPulo = t; proxFoto = t; }
      if (pulou && n < 13 && t >= proxFoto) {
        string nome = $"{modo}_{n:00}";
        ScreenCapture.CaptureScreenshot(Pasta + nome + ".png");
        log.AppendLine($"{nome} t+{t - tPulo:F2}s anim={anim} speed={j.speed:F2} vh={vh:F2} y={p.y:F2} grounded={j.grounded}");
        n++; proxFoto = t + 0.07f;
      }
      if ((pulou && n >= 13 && t > tPulo + 1.1f) || EditorApplication.timeSinceStartup - t0 > 30) {
        PipaVerse.Jogo.DirTeste = null; PipaVerse.Jogo.CorrerTeste = false;
        File.WriteAllText(Pasta + "log_" + modo + ".txt", log.ToString());
        EditorApplication.update -= cb;
      }
    };
    EditorApplication.update += cb;
    return "gravando " + modo;
  }
}
