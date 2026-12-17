using UnityEngine; using UnityEditor;
public static class Script { static double t0;
  public static string Run() { if (!Application.isPlaying) return "fora";
    var j = Object.FindFirstObjectByType<PipaVerse.Jogador>().transform; PipaVerse.UI.BalaoCartoon.Mostrar(j, "Oi, lindo!", 6f, "Dona da venda");
    t0 = EditorApplication.timeSinceStartup; EditorApplication.update -= T; EditorApplication.update += T; return "ok"; }
  static void T() { if (EditorApplication.timeSinceStartup - t0 < 1.0) return; EditorApplication.update -= T;
    ScreenCapture.CaptureScreenshot("D:/Pipa Verse/Pipa-Verse/tools/ue/fotos_luta/balao_jog.png", 1); } }
