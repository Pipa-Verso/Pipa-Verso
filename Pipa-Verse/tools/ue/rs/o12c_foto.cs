// o12c (cópia do o12i_foto): fotos em Play sem câmera nova e sem mover o jogador (mesmo método do casas_novas_foto_play.cs, 17/10):
// "set px py pz ax ay az" põe a Camera.main no ponto (olhando o alvo) só na hora de renderizar; "foto NOME" grava a Game view
// em production/qa/evidence/o12c_NOME.png; "fim" tira o callback (a câmera volta ao jogador).
using UnityEngine; using UnityEngine.Rendering; using System.Globalization;
public static class Script {
  const string CHAVE = "o12c_foto_cb";
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    string arg = "@ARG@";
    var velho = System.AppDomain.CurrentDomain.GetData(CHAVE) as System.Action<ScriptableRenderContext, Camera>;
    if (arg.StartsWith("set") || arg.StartsWith("carro ") || arg == "fim") { if (velho != null) RenderPipelineManager.beginCameraRendering -= velho; System.AppDomain.CurrentDomain.SetData(CHAVE, null); }
    if (arg == "fim") return "callback tirado";
    if (arg.StartsWith("foto")) { var p = "D:/Pipa Verse/Pipa-Verse/production/qa/evidence/o12c_" + arg.Substring(5).Trim() + ".png"; ScreenCapture.CaptureScreenshot(p); return "foto " + p; }
    if (arg.StartsWith("carro ")) {   // enquadra um estacionado do PovoamentoCidade: 8 m do lado da rua, 3 m de altura
      var c = GameObject.Find("PovoamentoCidade/" + arg.Substring(6).Trim()); if (c == null) return "sem " + arg;
      if (!PipaVerse.CarroEstacionado.Limites(c.transform, out var bb)) return "sem caixa";
      var tr = PipaVerse.TrafegoCidade.Instancia; Vector3 lado = c.transform.right; float m = float.MaxValue;
      foreach (var f in tr.faixas) foreach (var q in f.p) { var d = q - bb.center; d.y = 0; if (d.sqrMagnitude < m) { m = d.sqrMagnitude; lado = d.normalized; } }
      var cpos = bb.center + lado * 8f + Vector3.up * 3f; var crot = Quaternion.LookRotation(bb.center - cpos);
      System.Action<ScriptableRenderContext, Camera> cc = (ctx, cam) => { if (cam == Camera.main) cam.transform.SetPositionAndRotation(cpos, crot); };
      RenderPipelineManager.beginCameraRendering += cc; System.AppDomain.CurrentDomain.SetData(CHAVE, cc);
      return $"vista do {c.name} em {bb.center:F1} (câmera {cpos:F1})"; }
    var v = arg.Substring(4).Split(' '); float F(int i) => float.Parse(v[i], CultureInfo.InvariantCulture);
    var pos = new Vector3(F(0), F(1), F(2)); var alvo = new Vector3(F(3), F(4), F(5)); var rot = Quaternion.LookRotation(alvo - pos);
    System.Action<ScriptableRenderContext, Camera> cb = (ctx, cam) => { if (cam == Camera.main) cam.transform.SetPositionAndRotation(pos, rot); };
    RenderPipelineManager.beginCameraRendering += cb; System.AppDomain.CurrentDomain.SetData(CHAVE, cb);
    return $"vista pos={pos} alvo={alvo}"; } }
