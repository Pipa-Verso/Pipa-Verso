using UnityEngine; using UnityEditor; using System.Reflection;
public static class Script {
  static double t0; static int k;
  public static string Run() {
    var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    var m = typeof(PipaVerse.Jogo).GetMethod("GirarCarretel", F); if (m == null) return "sem GirarCarretel";
    m.Invoke(j, null); t0 = EditorApplication.timeSinceStartup; k = 0; EditorApplication.update -= Tick; EditorApplication.update += Tick; return "GirarCarretel"; }
  static void Tick() { if (EditorApplication.timeSinceStartup - t0 < k * 0.35) return;
    ScreenCapture.CaptureScreenshot("D:/Pipa Verse/Pipa-Verse/tools/agentes_21-10/APROVACAO_29-10/T02_carretel/play_depois/play_" + k.ToString("00") + ".png"); k++; if (k >= 24) EditorApplication.update -= Tick; }
}
