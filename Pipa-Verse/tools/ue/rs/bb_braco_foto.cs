// BB (05/11/2026): prova no Play do braço segurando a foto (Prólogo). ARG: ini | antes | depois
// Só ScreenCapture da tela do jogo (nenhuma câmera temporária / RenderTexture em Play).
using UnityEngine; using UnityEditor; using System.Reflection;
public static class Script {
  const string ARG = "@ARG@"; const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
  static double t0; static int k; static readonly float[] T = { 0.6f, 1.2f, 1.8f, 2.4f, 3.0f, 3.6f, 4.5f, 5.5f, 6.5f };
  static void Tick() {
    double t = EditorApplication.timeSinceStartup - t0;
    if (k < T.Length && t > T[k]) { ScreenCapture.CaptureScreenshot($"D:/Pipa Verse/Pipa-Verse/production/qa/evidence/braco-foto-2026-11-05/{ARG}_{k:00}_{T[k]:0.0}s.png"); k++; }
    if (k >= T.Length) EditorApplication.update -= Tick;
  }
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    var j = Object.FindFirstObjectByType<PipaVerse.Jogo>();
    if (ARG == "ini") { typeof(PipaVerse.Jogo).GetMethod("IniciarPrologo", F).Invoke(j, null); typeof(PipaVerse.Jogo).GetField("everLocked", F)?.SetValue(j, true); return "prólogo iniciado"; }
    typeof(PipaVerse.Jogo).GetMethod("OlharFoto", F).Invoke(j, null); t0 = EditorApplication.timeSinceStartup; k = 0; EditorApplication.update -= Tick; EditorApplication.update += Tick; return "OlharFoto " + ARG;
  }
}
