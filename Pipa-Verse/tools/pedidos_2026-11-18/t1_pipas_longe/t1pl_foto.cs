// T1 18/11 (cópia do o12l_foto.cs): fotos no Play sem câmera nova — a Camera.main vai ao ponto só na hora de renderizar. @ARG@:
//   set px py pz ax ay az          -> ponto fixo olhando o alvo
//   npc NOME dist alt              -> segue o morador NOME (atrás dele, a dist m, alt m acima), olhando para ele
//   foto NOME                      -> grava a Game view em production/qa/evidence/o12l_NOME.png
//   fim                            -> a câmera volta ao jogador
using UnityEngine; using UnityEngine.Rendering; using System.Globalization;
public static class Script {
  const string CHAVE = "t1pl_foto_cb";
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    string arg = "@ARG@";
    var velho = System.AppDomain.CurrentDomain.GetData(CHAVE) as System.Action<ScriptableRenderContext, Camera>;
    if (arg.StartsWith("set") || arg.StartsWith("npc") || arg == "fim") { if (velho != null) RenderPipelineManager.beginCameraRendering -= velho; System.AppDomain.CurrentDomain.SetData(CHAVE, null); }
    if (arg == "fim") { { var jg = Object.FindFirstObjectByType<PipaVerse.Jogo>(); if (jg != null) typeof(PipaVerse.Jogo).GetField("revisaoFotos", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).SetValue(jg, false); } foreach (var cv in Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None)) if (cv.name == "Menus") cv.enabled = true; return "callback tirado"; }
    if (arg.StartsWith("foto")) {
      var hud = Object.FindFirstObjectByType<PipaVerse.UI.HudUI>(); const System.Reflection.BindingFlags T = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public;
      var st = hud != null ? typeof(PipaVerse.UI.HudUI).GetField("start", T)?.GetValue(hud) as Component : null; if (st != null) st.gameObject.SetActive(false); if (hud != null) hud.EsconderInicio = true;
      foreach (var cv in Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None)) if (cv.name == "Menus") cv.enabled = false;   // o12l: o menu cobria a foto
      var p = "D:/Pipa Verse/Pipa-Verse/production/qa/evidence/pedidos_2026-11-18/t1_" + arg.Substring(5).Trim() + ".png"; ScreenCapture.CaptureScreenshot(p); return "foto " + p; }
    var v = arg.Substring(4).Split(' '); float F(int i) => float.Parse(v[i], CultureInfo.InvariantCulture);
    System.Action<ScriptableRenderContext, Camera> cb;
    if (arg.StartsWith("npc")) {
      int nv = v.Length; string nome = string.Join(" ", v, 0, nv - 2); var go = GameObject.Find(nome); if (go == null) return "sem " + nome; var t = go.transform; float dist = F(nv - 2), alt = F(nv - 1);
      cb = (ctx, cam) => { if (cam != Camera.main || t == null) return; var f = t.forward; f.y = 0; f.Normalize();
        var pos = t.position - f * dist + Vector3.up * alt; cam.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(t.position + Vector3.up * 1.0f + f * 2f - pos)); };
    } else {
      var pos = new Vector3(F(0), F(1), F(2)); var alvo = new Vector3(F(3), F(4), F(5)); var rot = Quaternion.LookRotation(alvo - pos);
      cb = (ctx, cam) => { if (cam == Camera.main) cam.transform.SetPositionAndRotation(pos, rot); };
    }
    { var jg = Object.FindFirstObjectByType<PipaVerse.Jogo>(); if (jg != null) typeof(PipaVerse.Jogo).GetField("revisaoFotos", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).SetValue(jg, true); }   // T1: o cartão "Clique para jogar" cobria a foto
    RenderPipelineManager.beginCameraRendering += cb; System.AppDomain.CurrentDomain.SetData(CHAVE, cb);
    return "vista: " + arg;
  }
}
