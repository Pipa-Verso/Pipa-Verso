// o12i: fotos em Play sem câmera nova e sem mover o jogador (mesmo método do casas_novas_foto_play.cs, 17/10):
// "set px py pz ax ay az" põe a Camera.main no ponto (olhando o alvo) só na hora de renderizar; "foto NOME" grava a Game view
// em production/qa/evidence/o12prova_NOME.png; "fim" tira o callback (a câmera volta ao jogador).
using UnityEngine; using UnityEngine.Rendering; using System.Globalization;
public static class Script {
  const string CHAVE = "o12prova_foto_cb";
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    string arg = "@ARG@";
    var velho = System.AppDomain.CurrentDomain.GetData(CHAVE) as System.Action<ScriptableRenderContext, Camera>;
    if (arg.StartsWith("set") || arg == "fim") { if (velho != null) RenderPipelineManager.beginCameraRendering -= velho; System.AppDomain.CurrentDomain.SetData(CHAVE, null); }
    if (arg == "fim") return "callback tirado";
    if (arg.StartsWith("foto")) {
      var hud = Object.FindFirstObjectByType<PipaVerse.UI.HudUI>(); const System.Reflection.BindingFlags T = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public;
      var st = hud != null ? typeof(PipaVerse.UI.HudUI).GetField("start", T)?.GetValue(hud) as Component : null; if (st != null) st.gameObject.SetActive(false); var p = "D:/Pipa Verse/Pipa-Verse/production/qa/evidence/o12prova_" + arg.Substring(5).Trim() + ".png"; ScreenCapture.CaptureScreenshot(p); return "foto " + p; }
    var v = arg.Substring(4).Split(' '); float F(int i) => float.Parse(v[i], CultureInfo.InvariantCulture);
    var pos = new Vector3(F(0), F(1), F(2)); var alvo = new Vector3(F(3), F(4), F(5)); var rot = Quaternion.LookRotation(alvo - pos);
    System.Action<ScriptableRenderContext, Camera> cb = (ctx, cam) => { if (cam == Camera.main) cam.transform.SetPositionAndRotation(pos, rot); };
    RenderPipelineManager.beginCameraRendering += cb; System.AppDomain.CurrentDomain.SetData(CHAVE, cb);
    return $"vista pos={pos} alvo={alvo}"; } }
