// T24 (22/11/2026, grafite bugado na pista de skate): comandos no Play (adaptado do t18_play.cs). @ARG@:
//   ir X Z                  -> leva o jogador ao ponto (Jogo.ConferirPor), os setores em volta carregam
//   set px py pz tx ty tz   -> câmera fixa em p olhando t (só nesta prova; o jogo não muda)
//   foto NOME               -> 1 quadro em production/qa/evidence/pedidos_2026-11-22/t24_grafite/NOME.png
//   achar                   -> renderizadores carregados com malha/material de pixação (Pix) ou da pista, com caixa no mundo
//   fim                     -> câmera volta ao jogador
using UnityEngine; using UnityEngine.Rendering; using System.Globalization; using System.Linq; using System.Reflection;
public static class Script {
  const string CHAVE = "t24g_cam_cb";
  const string PASTA = "D:/Pipa Verse/Pipa-Verse/production/qa/evidence/pedidos_2026-11-22/t24_grafite/";
  static string Cam(Transform t) { var s = t.name; for (var p = t.parent; p != null; p = p.parent) s = p.name + "/" + s; return s; }
  static void Callback(System.Action<ScriptableRenderContext, Camera> cb) {
    var velho = System.AppDomain.CurrentDomain.GetData(CHAVE) as System.Action<ScriptableRenderContext, Camera>;
    if (velho != null) RenderPipelineManager.beginCameraRendering -= velho;
    System.AppDomain.CurrentDomain.SetData(CHAVE, cb);
    var jg = Object.FindFirstObjectByType<PipaVerse.Jogo>(); if (jg != null) typeof(PipaVerse.Jogo).GetField("revisaoFotos", BindingFlags.Instance | BindingFlags.NonPublic)?.SetValue(jg, cb != null);
    foreach (var cv in Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None)) if (cv.name == "Menus") cv.enabled = cb == null;
    if (cb != null) RenderPipelineManager.beginCameraRendering += cb;
  }
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    var a = "@ARG@".Split(' '); float F(int i) => float.Parse(a[i], CultureInfo.InvariantCulture);
    if (a[0] == "fim") { Callback(null); return "câmera devolvida"; }
    if (a[0] == "foto") { System.IO.Directory.CreateDirectory(PASTA); bool[] f = { false };
      UnityEngine.Events.UnityAction cb = null; cb = () => { if (f[0]) { Application.onBeforeRender -= cb; return; } ScreenCapture.CaptureScreenshot(PASTA + a[1] + ".png"); f[0] = true; };
      Application.onBeforeRender += cb; return "foto " + a[1]; }
    if (a[0] == "set") { var pos = new Vector3(F(1), F(2), F(3)); var rot = Quaternion.LookRotation(new Vector3(F(4), F(5), F(6)) - pos);
      Callback((ctx, cam) => { if (cam == Camera.main) cam.transform.SetPositionAndRotation(pos, rot); }); return "vista fixa " + pos; }
    if (a[0] == "achar") { var sb = new System.Text.StringBuilder();
      foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None)) {
        var mf = r.GetComponent<MeshFilter>(); var m = mf ? mf.sharedMesh : null;
        string mats = string.Join(",", r.sharedMaterials.Select(x => x ? x.name : "null")); string c = Cam(r.transform);
        string low = (c + " " + mats + " " + (m ? m.name : "")).ToLower();
        if (!(low.Contains("pix") || low.Contains("pista_skate") || low.Contains("skatereelo"))) continue;
        sb.Append($"[{r.gameObject.scene.name}] {c} on={r.enabled && r.gameObject.activeInHierarchy} malha={(m ? m.name : "-")} mats={mats} c={r.bounds.center.x:F2},{r.bounds.center.y:F2},{r.bounds.center.z:F2} t={r.bounds.size.x:F2},{r.bounds.size.y:F2},{r.bounds.size.z:F2}; ");
      }
      return sb.Length > 0 ? sb.ToString() : "nada"; }
    var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); if (j == null) return "sem Jogo";
    if (a[0] == "ir") { var r = typeof(PipaVerse.Jogo).GetMethod("ConferirPor", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public).Invoke(j, new object[] { new Vector3(F(1), float.NaN, F(2)) }); return "jogador em " + r; }
    return "comando? " + a[0];
  }
}
