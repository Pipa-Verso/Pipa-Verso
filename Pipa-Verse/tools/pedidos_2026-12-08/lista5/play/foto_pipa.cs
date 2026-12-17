// foto 3ª pessoa da pipa do jogador no ar (arg: nome do arquivo); espera 3 s com o piloto segurando a pipa
using System.Reflection; using UnityEngine; using UnityEditor; using PipaVerse;
public static class Script {
  const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
  static float t0; static EditorApplication.CallbackFunction cb; static CameraRig rig; static Pipa p;
  public static string ARG = "pipa_escolhida_no_ar";
  public static string Run() {
    var j = Object.FindFirstObjectByType<Jogo>(); p = (Pipa)typeof(Jogo).GetField("pipa", F).GetValue(j);
    rig = (CameraRig)(typeof(Jogo).GetField("rig", F)?.GetValue(j));
    Jogo.PilotoTeste = true; Jogo.AlvoPilotoTeste = null; t0 = Time.realtimeSinceStartup;
    if (cb != null) EditorApplication.update -= cb;
    cb = () => { if (rig != null) rig.primeiraPessoa = false;
      if (Time.realtimeSinceStartup - t0 >= 6f) { string n = $"D:/Pipa Verse/Pipa-Verse/production/qa/evidence/lista5_2026-12-08/{ARG}.png"; ScreenCapture.CaptureScreenshot(n); Jogo.PilotoTeste = false; EditorApplication.update -= cb; cb = null; } };
    EditorApplication.update += cb; return $"foto em 6 s; pipa {p.state} linha {p.lineLength:0}";
  }
}
