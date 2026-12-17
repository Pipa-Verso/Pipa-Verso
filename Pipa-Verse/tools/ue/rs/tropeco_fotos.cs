// 18/10/2026: fotos do tropeço do Digo na missão 2.4 (em Play). Espera o Digo travar a animação (travaAnim) e fotografa
// de lado em vários instantes do clipe, pondo a câmera do jogo só na hora de renderizar (sem câmera nova).
using System.Reflection; using UnityEngine; using UnityEngine.Rendering; using UnityEditor;
public static class Script {
  const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public; const string CHAVE = "fotos_tropeco_cb";
  static readonly float[] TEMPOS = { 0.4f, 0.9f, 1.4f, 1.9f, 2.5f, 3.0f, 3.5f, 4.2f };
  static PipaVerse.Demo.PersonagemMovel d; static double t0 = -1, tIni; static int k; static Vector3 lado, base0;
  public static string Run() {
    var j = Object.FindFirstObjectByType<PipaVerse.Jogo>();
    var mi = (PipaVerse.Demo.Missao)j.GetType().GetField("missao", F).GetValue(j); d = mi.digo;
    t0 = -1; k = 0; tIni = EditorApplication.timeSinceStartup;
    EditorApplication.update -= T; EditorApplication.update += T; return "esperando o tropeço"; }
  static void Cb(ScriptableRenderContext c, Camera cam) {
    if (cam != Camera.main || d == null) return;
    var q = d.transform.Find("Hips") ?? d.transform; var h = q.position; foreach (var t in d.GetComponentsInChildren<Transform>()) if (t.name == "Hips") { h = t.position; break; }
    var pos = new Vector3(h.x, base0.y + 1.0f, h.z) + lado * 4.2f; cam.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(new Vector3(h.x, base0.y + 0.55f, h.z) - pos)); }
  static void T() {
    if (d == null || EditorApplication.timeSinceStartup - tIni > 60) { Fim(); return; }
    if (t0 < 0) { if (!d.travaAnim) return; t0 = EditorApplication.timeSinceStartup; lado = d.transform.right; base0 = d.transform.position;
      var velho = System.AppDomain.CurrentDomain.GetData(CHAVE) as System.Action<ScriptableRenderContext, Camera>; if (velho != null) RenderPipelineManager.beginCameraRendering -= velho;
      System.Action<ScriptableRenderContext, Camera> cb = Cb; RenderPipelineManager.beginCameraRendering += cb; System.AppDomain.CurrentDomain.SetData(CHAVE, cb); return; }
    var dt = EditorApplication.timeSinceStartup - t0;
    if (k < TEMPOS.Length && dt >= TEMPOS[k]) { ScreenCapture.CaptureScreenshot($"D:/Pipa Verse/Pipa-Verse/tools/historia/cap2/missao/fotos/corre/tropeco_{k:00}_{TEMPOS[k]:0.0}s.png".Replace(",", ".")); k++; }
    if (k >= TEMPOS.Length && dt > TEMPOS[TEMPOS.Length - 1] + 0.5) Fim(); }
  static void Fim() { EditorApplication.update -= T; var velho = System.AppDomain.CurrentDomain.GetData(CHAVE) as System.Action<ScriptableRenderContext, Camera>;
    if (velho != null) RenderPipelineManager.beginCameraRendering -= velho; System.AppDomain.CurrentDomain.SetData(CHAVE, null); }
}
