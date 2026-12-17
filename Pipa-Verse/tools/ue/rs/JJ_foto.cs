// JJ (06/11/2026): foto do jogo em production/qa/evidence/entrada-2026-11-06/<nome>.png (nome em medicoes/foto.txt)
public static class Script { public static string Run() {
  var n = System.IO.File.ReadAllText("D:/Pipa Verse/Pipa-Verse/tools/agentes_2026-11-06/JJ_entrada/medicoes/foto.txt").Trim();
  var f = "D:/Pipa Verse/Pipa-Verse/production/qa/evidence/entrada-2026-11-06/" + n + ".png";
  UnityEngine.ScreenCapture.CaptureScreenshot(f); return "foto " + f; } }
