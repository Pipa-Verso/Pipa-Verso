// 11/11/2026 (agente a8, testes pendentes): Digo longe não congela. Afasta o jogador ~100 m do Digo e mede o Animator do motor e
// do visual (enabled, cullingMode, tempo normalizado, giro de ossos). Saída em production/qa/evidence/testes-pendentes-2026-11-11/.
using System.Collections; using System.IO; using System.Reflection; using System.Text; using UnityEngine;
public static class Script {
  const string PASTA = "D:/Pipa Verse/Pipa-Verse/production/qa/evidence/testes-pendentes-2026-11-11";
  public static string Run() { if (!Application.isPlaying) return "fora do Play";
    var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); var jog = PipaVerse.Jogador.Atual; if (j == null || jog == null) return "sem jogo";
    var dv = Object.FindFirstObjectByType<PipaVerse.Avatares.DigoNovoVisual>(); if (dv == null) return "sem DigoNovoVisual";
    Directory.CreateDirectory(PASTA); j.StartCoroutine(T(j, jog, dv)); return "iniciado; Digo em " + Caminho(dv.transform) + " " + dv.transform.position.ToString("F1"); }
  static string Caminho(Transform t) { var s = t.name; while (t.parent != null) { t = t.parent; s = t.name + "/" + s; } return s; }
  static string Med(Animator a) { if (a == null) return "null"; var st = a.isActiveAndEnabled && a.runtimeAnimatorController != null ? a.GetCurrentAnimatorStateInfo(0).normalizedTime : float.NaN;
    return $"{a.name} enabled={a.enabled} ativo={a.isActiveAndEnabled} culling={a.cullingMode} nt={st:F3}"; }
  static IEnumerator T(PipaVerse.Jogo j, PipaVerse.Jogador jog, PipaVerse.Avatares.DigoNovoVisual dv) {
    var sb = new StringBuilder(); string arq = PASTA + "/t2_digo_longe.txt";
    void L(string s) { sb.AppendLine(s); Debug.Log("[t2] " + s); File.WriteAllText(arq, sb.ToString(), Encoding.UTF8); }
    var p = dv.GetComponent<PipaVerse.Personagem>(); var motor = p != null ? p.Animator : null;
    var visAn = dv.Visual != null ? dv.Visual.GetComponentInChildren<Animator>(true) : null;
    L($"{System.DateTime.Now:HH:mm:ss} Digo {Caminho(dv.transform)} pos {dv.transform.position:F1} clipe {(p!=null?p.Animacao:"-")} | jogador {jog.Posicao:F1} dist {Vector3.Distance(jog.Posicao, dv.transform.position):F1}");
    L("PERTO motor: " + Med(motor) + " | visual: " + Med(visAn));
    var mi = typeof(PipaVerse.Jogo).GetMethod("ConferirPor", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
    var d0 = dv.transform.position; Vector3 alvo = d0;
    foreach (var dir in new[]{ Vector3.right, Vector3.forward, Vector3.left, Vector3.back, new Vector3(0.7f,0,0.7f) }) {
      alvo = d0 + dir * 100f; mi.Invoke(j, new object[]{ new Vector3(alvo.x, float.NaN, alvo.z) });
      yield return new WaitForSeconds(0.5f);
      if (Mathf.Abs(Vector3.Distance(jog.Posicao, d0) - 100f) < 15f) break; }
    yield return new WaitForSeconds(4f);   // LodPersonagens verifica de 0,2 em 0,2 s / lista de 5 em 5 s
    float dist = Vector3.Distance(jog.Posicao, dv.transform.position);
    var cam = Camera.main; float dcam = cam != null ? Vector3.Distance(cam.transform.position, dv.transform.position) : -1f;
    L($"LONGE jogador {jog.Posicao:F1} dist jogador↔Digo {dist:F1} m, câmera↔Digo {dcam:F1} m");
    var osso = visAn != null && visAn.isHuman ? visAn.GetBoneTransform(HumanBodyBones.Spine) : null;
    var ossoM = motor != null && motor.isHuman ? motor.GetBoneTransform(HumanBodyBones.Spine) : null;
    float giro = 0f, giroM = 0f; Quaternion q0 = osso != null ? osso.localRotation : Quaternion.identity, qm0 = ossoM != null ? ossoM.localRotation : Quaternion.identity;
    float nt0 = motor != null && motor.isActiveAndEnabled ? motor.GetCurrentAnimatorStateInfo(0).normalizedTime : float.NaN;
    int desligado = 0, amostras = 0;
    for (int k = 0; k < 10; k++) { yield return new WaitForSeconds(0.3f); amostras++;
      if (motor == null || !motor.isActiveAndEnabled) desligado++;
      if (osso != null) giro = Mathf.Max(giro, Quaternion.Angle(q0, osso.localRotation));
      if (ossoM != null) giroM = Mathf.Max(giroM, Quaternion.Angle(qm0, ossoM.localRotation));
      if (k == 0 || k == 9) L($"  t{k}: motor {Med(motor)} | visual {Med(visAn)} | clipe {(p!=null?p.Animacao:"-")}"); }
    float nt1 = motor != null && motor.isActiveAndEnabled ? motor.GetCurrentAnimatorStateInfo(0).normalizedTime : float.NaN;
    ScreenCapture.CaptureScreenshot(PASTA + "/t2_jogador_100m_do_digo.png");
    bool ok = motor != null && desligado == 0 && (nt1 - nt0) > 0.01f && (giroM > 0.2f || giro > 0.2f);
    L($"RESUMO: motor desligado em {desligado}/{amostras} amostras | nt {nt0:F3}→{nt1:F3} (Δ {nt1-nt0:F3}) | giro coluna motor {giroM:F2}° visual {giro:F2}° em 3 s");
    L(ok ? "T2: PASSOU (Digo anima a ~100 m)" : "T2: FALHOU");
    L("FIM"); }
}
