using UnityEngine; using UnityEditor;
public static class Script { static double t0; static float h0;
  public static string Run() { h0 = PipaVerse.CicloDiaNoite.Hora; t0 = EditorApplication.timeSinceStartup; EditorApplication.update -= T; EditorApplication.update += T;
    return $"instâncias {Object.FindObjectsByType<PipaVerse.CicloDiaNoite>(FindObjectsSortMode.None).Length}, hora {h0:F3}, timeScale {Time.timeScale}"; }
  static void T() { if (EditorApplication.timeSinceStartup - t0 < 30) return; EditorApplication.update -= T;
    float dh = PipaVerse.CicloDiaNoite.Hora - h0; System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/ue/cabelo_desvio.txt", $"em 30 s reais: {dh * 60:F1} min do jogo → dia inteiro = {24f / dh * 30f / 60f:F1} min reais"); } }
