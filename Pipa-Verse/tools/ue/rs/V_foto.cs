// agente V: ScreenCapture do jogo (sem câmera temporária) — nome em V_foto.txt
public static class Script { public static string Run() {
  var nome = System.IO.File.ReadAllText("D:/Pipa Verse/Pipa-Verse/tools/ue/rs/V_foto.txt").Trim();
  var dir = "D:/Pipa Verse/Pipa-Verse/production/qa/evidence/pausa-menu-inicial-2026-11-05/"; System.IO.Directory.CreateDirectory(dir);
  UnityEngine.ScreenCapture.CaptureScreenshot(dir + nome); return "foto " + dir + nome;
} }
