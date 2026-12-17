// Teste de print com o editor sem foco: repinta a aba Game a cada update e captura depois de 1,5 s.
using UnityEngine; using UnityEditor;
public static class Script { static double t0; static int n; static EditorWindow gv;
  public static string Run() { gv = EditorWindow.GetWindow(typeof(Editor).Assembly.GetType("UnityEditor.GameView"), false, null, false); t0 = EditorApplication.timeSinceStartup; n = 0;
    EditorApplication.update -= T; EditorApplication.update += T; return "ok " + (gv != null); }
  static void T() { gv.Repaint(); double t = EditorApplication.timeSinceStartup - t0;
    if (n == 0 && t > 1.5) { ScreenCapture.CaptureScreenshot("D:/Pipa Verse/Pipa-Verse/tools/ue/fotos_luta/repaint.png", 1); n = 1; }
    if (t > 3) EditorApplication.update -= T; } }
