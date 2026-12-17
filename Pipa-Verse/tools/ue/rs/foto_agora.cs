using UnityEngine; using UnityEditor;
public static class Script { static double t0; public static string Run() { if (!Application.isPlaying) return "fora"; Time.timeScale = 1f; t0 = EditorApplication.timeSinceStartup; EditorApplication.update -= T; EditorApplication.update += T;
  var c = Camera.main.transform; System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/ue/cam.txt", $"{c.position.x} {c.position.y} {c.position.z} {c.eulerAngles.x} {c.eulerAngles.y}"); return "hora " + PipaVerse.CicloDiaNoite.Hora.ToString("F1"); }
  static void T() { if (EditorApplication.timeSinceStartup - t0 < 0.5) return; EditorApplication.update -= T; ScreenCapture.CaptureScreenshot("D:/Pipa Verse/Pipa-Verse/tools/ue/fotos_luta/agora.png", 1); } }
