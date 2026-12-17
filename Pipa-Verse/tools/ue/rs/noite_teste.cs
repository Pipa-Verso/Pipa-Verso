// Dia → contagem; põe 20h e conta a cada 15 s por 75 s: carros na rua, moradores fora de casa, bichos da noite.
using UnityEngine; using UnityEditor; using System.Linq;
public static class Script { static double t0, ult; static float hAntes; static string info; static int n;
  static string Conta() { var ag = Object.FindObjectsByType<PipaVerse.AgendaNpc>(FindObjectsSortMode.None);
    return $"carros {PipaVerse.NoiteCidade.CarrosNaRua} | moradores na rua {ag.Count(a => !a.Escondido)}/{ag.Length} | bichos noite {PipaVerse.NoiteCidade.BichosDaNoite} | noite {PipaVerse.CicloDiaNoite.Noite:F2} | timeScale {Time.timeScale}"; }
  public static string Run() { if (!Application.isPlaying) return "fora"; info = "DIA: " + Conta() + "\n"; hAntes = PipaVerse.CicloDiaNoite.Hora; PipaVerse.CicloDiaNoite.DefinirHora(Mathf.Max(hAntes, 20f)); Time.timeScale = 1f;
    n = 0; ult = 0; t0 = EditorApplication.timeSinceStartup; EditorApplication.update -= T; EditorApplication.update += T; return "ok"; }
  static void T() { double t = EditorApplication.timeSinceStartup - t0; if (t - ult < 15) return; ult = t; n++;
    info += $"{t:F0}s: " + Conta() + "\n"; System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/ue/cabelo_desvio.txt", info);
    if (Time.timeScale == 0f) { var d = Object.FindFirstObjectByType<PipaVerse.Jogo>(); Time.timeScale = 1f; }
    if (n >= 5) { EditorApplication.update -= T; ScreenCapture.CaptureScreenshot("D:/Pipa Verse/Pipa-Verse/tools/ue/fotos_luta/noite_rua.png", 1); } } }
