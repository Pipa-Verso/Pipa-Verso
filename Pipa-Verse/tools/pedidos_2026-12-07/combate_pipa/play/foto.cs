using UnityEngine; using PipaVerse;
public static class Script { public static string Run() { var j = Object.FindFirstObjectByType<Jogo>(); var e = typeof(Jogo).GetField("espacoPipa", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).GetValue(j) as ControleEspacoPipa;
  string n = "D:/Pipa Verse/Pipa-Verse/production/qa/evidence/combate_pipa_2026-12-07/puxada_" + (e != null ? e.Estado.ToString() : "x") + "_" + Time.time.ToString("0") + ".png";
  ScreenCapture.CaptureScreenshot(n); return n; } }
