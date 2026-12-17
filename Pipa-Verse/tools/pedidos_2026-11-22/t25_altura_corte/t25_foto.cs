using UnityEngine; using UnityEditor;
public static class Script { static double t0; public static string Run() { if (!Application.isPlaying) return "fora"; t0 = EditorApplication.timeSinceStartup; EditorApplication.update -= T; EditorApplication.update += T; return "ok"; }
  static void T() { if (EditorApplication.timeSinceStartup - t0 < 0.5) return; EditorApplication.update -= T; ScreenCapture.CaptureScreenshot("D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-22/t25_altura_corte/agora.png", 1); } }
