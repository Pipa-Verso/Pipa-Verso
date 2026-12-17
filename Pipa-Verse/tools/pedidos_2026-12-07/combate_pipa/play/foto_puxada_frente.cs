// 07/12/2026: foto em 3ª pessoa da puxada (câmera do jogo, sem câmera nova): toques a 3/s, fotos com 1,6 s e 3,2 s, depois volta a câmera.
using System.Reflection; using UnityEngine; using UnityEditor; using PipaVerse;
public static class Script {
  const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
  static float t0, prox; static int fotos; static bool pp0; static float d0, y0, p0; static CameraRig rig; static Jogo j; static EditorApplication.CallbackFunction cb;
  const string D = "D:/Pipa Verse/Pipa-Verse/production/qa/evidence/combate_pipa_2026-12-07/";
  public static string Run() {
    j = Object.FindFirstObjectByType<Jogo>(); rig = (CameraRig)typeof(Jogo).GetField("rig", F).GetValue(j);
    var dlg = typeof(Jogo).GetField("dialogo", F)?.GetValue(j) as PipaVerse.Demo.Dialogo; if (dlg != null && dlg.Ativo) dlg.Cancelar();
    pp0 = rig.primeiraPessoa; rig.primeiraPessoa = false; d0 = rig.distancia; rig.distancia = 2.6f; var fy = typeof(CameraRig).GetField("yaw", F); var fp = typeof(CameraRig).GetField("pitch", F); y0 = (float)fy.GetValue(rig); p0 = (float)fp.GetValue(rig); fy.SetValue(rig, y0 + 2.4f); fp.SetValue(rig, -0.25f);
    t0 = Time.time; prox = 0.4f; fotos = 0;
    if (cb != null) EditorApplication.update -= cb; cb = Passo; EditorApplication.update += cb;
    return "3a pessoa (antes 1a=" + pp0 + ")";
  }
  static void Passo() {
    if (!Application.isPlaying) { EditorApplication.update -= cb; return; }
    float t = Time.time - t0;
    if (t >= prox && t < 5f) { Jogo.ToqueEspacoTeste = true; prox += t < 1f ? 0.3f : 0.333f; }
    if (fotos == 0 && t >= 2.6f) { ScreenCapture.CaptureScreenshot(D + "puxada_frente_a.png"); fotos = 1; }
    if (fotos == 1 && t >= 3.9f) { ScreenCapture.CaptureScreenshot(D + "puxada_frente_b.png"); fotos = 2; }
    if (t >= 5.5f) { rig.primeiraPessoa = pp0; rig.distancia = d0; typeof(CameraRig).GetField("yaw", F).SetValue(rig, y0); typeof(CameraRig).GetField("pitch", F).SetValue(rig, p0); EditorApplication.update -= cb; cb = null; }
  }
}
