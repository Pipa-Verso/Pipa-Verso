using UnityEngine;
public static class Script { public static string Run() {
  if (!Application.isPlaying) return "não está em Play";
  ScreenCapture.CaptureScreenshot("D:/Pipa Verse/Pipa-Verse/tools/malha/qa_unity/dt_print.png"); return "pedido";
} }
