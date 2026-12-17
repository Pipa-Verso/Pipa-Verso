// t08 (12/11/2026, vídeo "Npcs voando": "O cara voando. Normal a pipa, né?") — PROVA dentro de um Play JÁ aberto com a cidade.
// O que se viu no vídeo: o PAI do piquenique 2 da Praça do Vento (morador sentado na cadeira, ~768;47) lá no céu, entre as pipas.
// Causa: PesNoChaoNpc soma ajuste congelado + elevação da cadeira no quadril do sentado sem olhar o chão; quadro em que o Animator
// não reescreve a pose soma de novo (b7: 15–62 m; b8: 2,9→4,2→5,6 m). Correção: PesNoChaoNpc.LimitarSentado.
// Não entra/sai do Play, não grava cena/.cs, não mexe no save. Roda ~3 min numa corrotina no Jogo.
// Resultado: tools/agentes_12-11/t08_npcs_voando/prova_resultado.txt ("FIM" no fim) e fotos em .../t08_npcs_voando/fotos/.
using UnityEngine; using System.Collections; using System.Collections.Generic; using System.Reflection; using System.Text; using System.Linq;
public static class Script {
  const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Static;
  const string PASTA = "D:/Pipa Verse/Pipa-Verse/tools/agentes_12-11/t08_npcs_voando/";
  static readonly Vector3 PIQUENIQUE2 = new Vector3(768.3f, 0.5f, 47.2f);
  static StringBuilder log = new StringBuilder();
  static void L(string s) { log.AppendLine($"{System.DateTime.Now:HH:mm:ss} {s}"); System.IO.File.WriteAllText(PASTA + "prova_resultado.txt", log.ToString()); }
  static PipaVerse.Jogo jogo; static PipaVerse.Jogador jog; static MethodInfo olhar, fim;
  static float maxCorpo; static string maxQuem = "-"; static int amostras, voandoQuadros;

  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    jogo = Object.FindFirstObjectByType<PipaVerse.Jogo>(); if (jogo == null) return "sem Jogo (cidade não carregada)";
    jog = (PipaVerse.Jogador)typeof(PipaVerse.Jogo).GetField("jogador", F).GetValue(jogo);
    olhar = typeof(PipaVerse.Jogo).GetMethod("ConferirOlhar", F); fim = typeof(PipaVerse.Jogo).GetMethod("ConferirFim", F);
    var temLimite = typeof(PipaVerse.Avatares.PesNoChaoNpc).GetMethod("LimitarSentado", F) != null;
    System.IO.Directory.CreateDirectory(PASTA + "fotos"); log.Clear();
    L($"t08 prova — correção LimitarSentado compilada no Play: {temLimite}");
    jogo.StartCoroutine(Prova());
    return "prova t08 iniciada (~3 min); resultado em " + PASTA + "prova_resultado.txt";
  }

  static float Desceu(PipaVerse.Avatares.PesNoChaoNpc p) { var pr = typeof(PipaVerse.Avatares.PesNoChaoNpc).GetProperty("CorrecaoSentado", F); return pr != null ? (float)pr.GetValue(p) : float.NaN; }
  static int Corrigidos() { var f = typeof(PipaVerse.Avatares.PesNoChaoNpc).GetField("SentadosCorrigidos", F); return f != null ? (int)f.GetValue(null) : -1; }

  static IEnumerator Prova() {
    float h0 = PipaVerse.CicloDiaNoite.Hora; PipaVerse.CicloDiaNoite.DefinirHora(15f);
    int c0 = Corrigidos();
    // 1) de frente para o piquenique 2 (como no vídeo: campão, pipas no céu atrás)
    var de = PIQUENIQUE2 + new Vector3(-14f, 0f, -22f);
    yield return Olhar(PIQUENIQUE2 + Vector3.up * 1f, de, 12f, "piquenique2_inicio");
    Censo("inicio");
    // 2) costas para eles 60 s (fora da tela: Animator a cada 4 quadros / culling — onde o b8 subia 1,3 m a cada volta)
    var longe = PIQUENIQUE2 + (PIQUENIQUE2 - de).normalized * -120f;
    for (float t = 0; t < 60f; t += 0.5f) {
      olhar.Invoke(jogo, new object[] { longe, false, 0f }); Amostrar();
      if (Mathf.Repeat(t, 15f) < 0.01f) Censo($"de costas t={t:F0}s");
      float e = 0; while (e < 0.5f) { e += Time.unscaledDeltaTime; olhar.Invoke(jogo, new object[] { longe, false, 0f }); yield return null; }
    }
    // 3) volta a olhar: céu acima do piquenique (onde o pai voava) e o piquenique de perto
    yield return Olhar(PIQUENIQUE2 + Vector3.up * 25f, de, 3f, "ceu_acima_piquenique");
    Censo("depois de costas");
    yield return Olhar(PIQUENIQUE2 + Vector3.up * 0.8f, PIQUENIQUE2 + new Vector3(-4f, 0f, -5f), 30f, "piquenique2_perto", true);
    Censo("fim");
    L($"RESUMO: amostras {amostras} | maior altura de corpo acima da base {maxCorpo:F2} m ({maxQuem}) | quadros com alguém 'voando' (>1,9 m) {voandoQuadros} | LimitarSentado agiu {Corrigidos() - c0}x");
    L(maxCorpo < 1.9f && voandoQuadros == 0 ? "OK: nenhum morador saiu do chão" : "FALHA: morador acima do normal");
    PipaVerse.CicloDiaNoite.DefinirHora(h0); fim.Invoke(jogo, null);
    L("FIM");
  }

  /// <summary>Topo do corpo visível acima da base do morador: quadril e cabeça do Genies.</summary>
  static float Corpo(PipaVerse.Avatares.PesNoChaoNpc p, out Animator an) {
    an = p.GetComponent<PipaVerse.Avatares.AvatarJogador>()?.AnimatorVisivel;
    if (an == null || !an.isHuman || !an.gameObject.activeInHierarchy) return float.NaN;
    var q = an.GetBoneTransform(HumanBodyBones.Hips); if (q == null) return float.NaN;
    return q.position.y - p.transform.position.y;
  }

  static void Amostrar() {
    amostras++; bool voando = false;
    foreach (var p in Object.FindObjectsByType<PipaVerse.Avatares.PesNoChaoNpc>(FindObjectsSortMode.None)) {
      float h = Corpo(p, out _); if (float.IsNaN(h)) continue;
      if (h > maxCorpo) { maxCorpo = h; maxQuem = p.name; }
      if (h > 1.9f) voando = true;
    }
    if (voando) voandoQuadros++;
  }

  /// <summary>Cidade inteira: quadril acima da base e sola mais baixa acima do chão; lista os sentados e quem passar de 1,9 m.</summary>
  static void Censo(string fase) {
    int tot = 0, sent = 0, alto = 0; var sb = new StringBuilder();
    foreach (var p in Object.FindObjectsByType<PipaVerse.Avatares.PesNoChaoNpc>(FindObjectsSortMode.None)) {
      float h = Corpo(p, out var an); if (float.IsNaN(h)) continue; tot++;
      float sola = float.MaxValue;
      foreach (var bb in new[] { HumanBodyBones.LeftFoot, HumanBodyBones.RightFoot, HumanBodyBones.LeftToes, HumanBodyBones.RightToes }) {
        var t = an.GetBoneTransform(bb); if (t == null) continue;
        if (Physics.Raycast(t.position + Vector3.up * 1.2f, Vector3.down, out var hh, 80f, PipaVerse.Tri.MascaraCenario, QueryTriggerInteraction.Ignore)) sola = Mathf.Min(sola, t.position.y - hh.point.y);
      }
      bool s = p.suspenso; if (s) sent++;
      if (h > 1.9f) alto++;
      if (s || h > 1.9f || p.name.Contains("piquenique 2"))
        sb.AppendLine($"   {p.name}: quadril {h:F2} m acima da base | pé mais baixo (osso) {sola:F2} m do chão | sentado={s} elevação={p.elevacao:F3} ajuste={p.Ajuste:F3} desceu={Desceu(p):F3}{(h > 1.9f ? "  << VOANDO" : "")}");
    }
    L($"CENSO {fase}: moradores com avatar {tot}, sentados na cadeira {sent}, acima de 1,9 m {alto} | LimitarSentado total {Corrigidos()}");
    if (sb.Length > 0) L(sb.ToString().TrimEnd());
  }

  static IEnumerator Olhar(Vector3 alvo, Vector3 de, float seg, string foto, bool amostrar = false) {
    if (Physics.Raycast(de + Vector3.up * 5f, Vector3.down, out var h, 20f, PipaVerse.Tri.MascaraCenario, QueryTriggerInteraction.Ignore)) de.y = h.point.y + 0.05f;
    jog.Teleportar(de);
    float prox = 0f;
    for (float t = 0; t < seg; t += Time.unscaledDeltaTime) {
      olhar.Invoke(jogo, new object[] { alvo, false, 0f });
      if (amostrar && t >= prox) { Amostrar(); prox = t + 0.5f; }
      yield return null;
    }
    yield return new WaitForEndOfFrame();
    ScreenCapture.CaptureScreenshot(PASTA + "fotos/t08_" + foto + ".png");
    for (int i = 0; i < 3; i++) { olhar.Invoke(jogo, new object[] { alvo, false, 0f }); yield return null; }
    L($"foto fotos/t08_{foto}.png (jogador em {de.x:F1};{de.y:F2};{de.z:F1})");
  }
}
