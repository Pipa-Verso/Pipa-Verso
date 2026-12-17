using UnityEngine;
public static class Script { public static string Run() {
  var arq = System.IO.Path.GetFullPath("../production/qa/evidence/quarto-caderno-2026-11-11/quarto_mesa_sem_banquinho.png");
  ScreenCapture.CaptureScreenshot(arq); return arq; } }
