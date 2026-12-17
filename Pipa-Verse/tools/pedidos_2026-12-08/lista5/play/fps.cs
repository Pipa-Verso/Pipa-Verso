using UnityEngine; using UnityEditor;
public static class Script {
  static int n; static float soma, maxDt, t0; static EditorApplication.CallbackFunction cb;
  const string ARQ = "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-12-08/lista5/play/fps.txt";
  public static string Run() {
    n = 0; soma = 0; maxDt = 0; t0 = Time.realtimeSinceStartup; System.IO.File.Delete(ARQ); int fr0 = Time.frameCount; float tt0 = Time.time;
    if (cb != null) EditorApplication.update -= cb;
    cb = () => { if (Time.realtimeSinceStartup - t0 >= 3f) { System.IO.File.WriteAllText(ARQ, $"quadros={Time.frameCount - fr0} em 3 s reais; Time.time andou {Time.time - tt0:0.00} s; fps={(Time.frameCount - fr0) / 3f:0.0} FIM"); EditorApplication.update -= cb; cb = null; } };
    EditorApplication.update += cb; return "medindo";
  }
}
