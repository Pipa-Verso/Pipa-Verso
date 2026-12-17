// p31 (21/10/2026): prova no Play do T01 (pegar a foto do chão). ARG: ini | foto
using UnityEngine; using UnityEditor; using System.Reflection;
public static class Script {
  const string ARG = "@ARG@"; const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
  static double t0; static int k;
  static void Tick() {
    double t = EditorApplication.timeSinceStartup - t0;
    if (k < 16 && t > 0.15 + k * 0.3) { ScreenCapture.CaptureScreenshot($"D:/Pipa Verse/Pipa-Verse/tools/agentes_21-10/play_geral/t01_{k:00}.png"); k++; }
    if (k >= 16) EditorApplication.update -= Tick;
  }
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    var j = Object.FindFirstObjectByType<PipaVerse.Jogo>();
    if (ARG == "ini") { typeof(PipaVerse.Jogo).GetMethod("IniciarPrologo", F).Invoke(j, null); typeof(PipaVerse.Jogo).GetField("everLocked", F)?.SetValue(j, true); return "prólogo iniciado"; }
    if (ARG == "foto") { typeof(PipaVerse.Jogo).GetMethod("OlharFoto", F).Invoke(j, null); t0 = EditorApplication.timeSinceStartup; k = 0; EditorApplication.update -= Tick; EditorApplication.update += Tick; return "OlharFoto"; }
    return "ARG?";
  }
}
