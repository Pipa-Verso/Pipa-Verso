// 12/11/2026 (a8): prova das 2 correções da b7 na Praça do Vento, simulando no editor o que a build faz fora da tela.
// (1) Animator do "Pai no piquenique 2" desligado 3 s (= culling): o quadril não pode subir. (2) largura das linhas estragada
// (curva de 0,9 m, como calculada do Centro): no quadro seguinte tem de voltar a ~1,2 px.
using UnityEngine; using System.Collections; using System.Linq; using System.Text;
public static class Script {
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    var jogo = Object.FindFirstObjectByType<PipaVerse.Jogo>();
    jogo.StartCoroutine(R()); return "teste iniciado";
  }
  static IEnumerator R() {
    var sb = new StringBuilder(); string arq = "D:/Pipa Verse/Pipa-Verse/production/qa/evidence/build-final-2026-11-12/teste_correcoes_praca.txt";
    var cam = Camera.main;
    // (1) pessoas sentadas no piquenique
    foreach (var nome in new string[0]) {
      var m = Object.FindObjectsByType<PipaVerse.Morador>(FindObjectsSortMode.None).FirstOrDefault(x => x.name.Contains(nome));
      if (m == null) { sb.AppendLine($"{nome}: não achado"); continue; }
      var pes = m.GetComponent<PipaVerse.Avatares.PesNoChaoNpc>();
      var an = pes != null ? (Animator)typeof(PipaVerse.Avatares.PesNoChaoNpc).GetField("anim", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).GetValue(pes) : null;
      if (an == null) { sb.AppendLine($"{nome}: sem avatar visível"); continue; }
      var hips = an.GetBoneTransform(HumanBodyBones.Hips);
      for (int k = 0; k < 10; k++) yield return null;
      float y0 = hips.position.y;
      an.enabled = false;
      float t0 = Time.time; while (Time.time - t0 < 3f) yield return null;
      float y1 = hips.position.y;
      an.enabled = true;
      for (int k = 0; k < 30; k++) yield return null;
      float y2 = hips.position.y;
      sb.AppendLine($"{nome}: quadril {y0:F3} → 3 s sem animar {y1:F3} (subiu {(y1 - y0) * 100f:F1} cm) → animando de novo {y2:F3} | raiz {m.transform.position.y:F2}");
    }
    // (2) linhas: estraga a curva e confere no quadro seguinte
    float px1 = 2f * Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad) / Mathf.Max(1, cam.pixelHeight);
    var ls = Object.FindObjectsByType<LineRenderer>(FindObjectsSortMode.None).Where(l => l.enabled && l.name == "Linha" && l.positionCount == 33 && l.isVisible).Take(12).ToList();
    foreach (var l in ls) { l.widthMultiplier = 0.0008f; l.widthCurve = AnimationCurve.Constant(0f, 1f, 0.9f / 0.0008f); }
    yield return null; yield return new WaitForEndOfFrame();
    float pior = 0f; int n = 0;
    foreach (var l in ls) {
      float pl = 0f; float zl = 0f; int il = 0;
      for (int i = 0; i < 33; i++) {
        var p = l.GetPosition(i); float z = Vector3.Dot(p - cam.transform.position, cam.transform.forward); if (z < 0.5f) continue;
        float px = l.widthMultiplier * l.widthCurve.Evaluate(i / 32f) / (px1 * z); pior = Mathf.Max(pior, px); n++;
        if (px > pl) { pl = px; zl = z; il = i; }
      }
      sb.AppendLine($"  linha: máx {pl:F2} px no ponto {il} (z {zl:F1} m), 1º ponto z {Vector3.Dot(l.GetPosition(0) - cam.transform.position, cam.transform.forward):F1} m, chaves {l.widthCurve.length}");
    }
    sb.AppendLine($"linhas estragadas (0,9 m): {ls.Count}; no quadro seguinte a mais larga tem {pior:F2} px ({n} pontos medidos; certo ≈ 1,2)");
    System.IO.File.WriteAllText(arq, sb.ToString());
  }
}
