// 18/10/2026: fotos dos 6 s sem interface da 2.4 (em Play): espera olharesDoRoteiro, foto da vista do jogador e foto de frente
// para os três (câmera do jogo posta só na hora de renderizar). historia/cap2/missao/fotos/corre/21_ceu_*.png
using System.Reflection; using UnityEngine; using UnityEngine.Rendering; using UnityEditor;
public static class Script {
  const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public; const string CHAVE = "fotos_ceu_cb";
  const string PASTA = "D:/Pipa Verse/Pipa-Verse/tools/historia/cap2/missao/fotos/corre/";
  static PipaVerse.Jogo j; static FieldInfo flag; static double t0 = -1, tIni; static int k; static Vector3 pos, alvo;
  public static string Run() { j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); flag = typeof(PipaVerse.Jogo).GetField("olharesDoRoteiro", F);
    t0 = -1; k = 0; tIni = EditorApplication.timeSinceStartup; EditorApplication.update -= T; EditorApplication.update += T; return "esperando o céu"; }
  static void Cb(ScriptableRenderContext c, Camera cam) { if (cam == Camera.main) cam.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(alvo - pos)); }
  static void T() {
    if (EditorApplication.timeSinceStartup - tIni > 120) { Fim(); return; }
    if (t0 < 0) { if (!(bool)flag.GetValue(j)) return; t0 = EditorApplication.timeSinceStartup; return; }
    var dt = EditorApplication.timeSinceStartup - t0;
    if (k == 0 && dt > 1.0) { ScreenCapture.CaptureScreenshot(PASTA + "21_ceu_vista_jogador.png"); k = 1; }
    else if (k == 1 && dt > 2.0) {
      var mi = (PipaVerse.Demo.Missao)typeof(PipaVerse.Jogo).GetField("missao", F).GetValue(j); var jog = (PipaVerse.Jogador)typeof(PipaVerse.Jogo).GetField("jogador", F).GetValue(j);
      var pipa = (PipaVerse.Pipa)typeof(PipaVerse.Jogo).GetField("pipa", F).GetValue(j); var bia = GameObject.Find("Bia");
      var meio = (jog.Posicao + mi.digo.transform.position + (bia ? bia.transform.position : jog.Posicao)) / 3f;
      var dir = pipa.position - meio; dir.y = 0; dir.Normalize();
      pos = meio + dir * 6.5f + Vector3.up * 1.1f; alvo = meio + Vector3.up * 1.0f;
      System.Action<ScriptableRenderContext, Camera> cb = Cb; RenderPipelineManager.beginCameraRendering += cb; System.AppDomain.CurrentDomain.SetData(CHAVE, cb); k = 2; }
    else if (k == 2 && dt > 3.0) { ScreenCapture.CaptureScreenshot(PASTA + "22_ceu_os_tres.png"); k = 3; }
    else if (k == 3 && dt > 3.6) Fim(); }
  static void Fim() { EditorApplication.update -= T; var v = System.AppDomain.CurrentDomain.GetData(CHAVE) as System.Action<ScriptableRenderContext, Camera>;
    if (v != null) RenderPipelineManager.beginCameraRendering -= v; System.AppDomain.CurrentDomain.SetData(CHAVE, null); }
}
