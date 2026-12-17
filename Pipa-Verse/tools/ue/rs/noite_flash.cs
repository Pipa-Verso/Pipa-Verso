// Noite por 0,6 s só para a foto e volta para a hora em que estava.
using UnityEngine; using UnityEditor;
public static class Script { static double t0; static float h0; static int e;
  public static string Run() { if (!Application.isPlaying) return "fora"; h0 = PipaVerse.CicloDiaNoite.Hora; PipaVerse.CicloDiaNoite.DefinirHora(21f); Time.timeScale = 1f; e = 0;
    t0 = EditorApplication.timeSinceStartup; EditorApplication.update -= T; EditorApplication.update += T; return "ok"; }
  static void T() { double t = EditorApplication.timeSinceStartup - t0;
    if (e == 0 && t > 0.3) { ScreenCapture.CaptureScreenshot("D:/Pipa Verse/Pipa-Verse/tools/ue/fotos_luta/agora_noite.png", 1); e = 1; }
    else if (e == 1 && t > 0.7) { PipaVerse.CicloDiaNoite.DefinirHora(h0); EditorApplication.update -= T; } } }
