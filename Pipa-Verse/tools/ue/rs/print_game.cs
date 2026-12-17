// 16/10/2026: print da Game view (sem câmera nova) em tools/sinalizacao/print_play.png
public static class Script { public static string Run() { UnityEngine.ScreenCapture.CaptureScreenshot(System.IO.Path.GetFullPath("../tools/sinalizacao/print_play.png")); return "ok " + UnityEngine.Camera.main.transform.position; } }
