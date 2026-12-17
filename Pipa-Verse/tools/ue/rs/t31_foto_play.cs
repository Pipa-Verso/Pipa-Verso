// 29/10 T31 (cópia do t30_foto_play): fotos em Play SEM câmera nova (mesmo método de casas_novas_foto_play.cs): callback de beginCameraRendering põe a Camera.main
// no ponto pedido só na hora de renderizar. @ARG@: "set px;py;pz;tx;ty;tz" | "foto NOME" | "fim"
using UnityEngine; using UnityEngine.Rendering;
public static class Script {
  const string CHAVE = "t31_foto_cb";
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    string arg = "@ARG@"; var I = System.Globalization.CultureInfo.InvariantCulture;
    var velho = System.AppDomain.CurrentDomain.GetData(CHAVE) as System.Action<ScriptableRenderContext, Camera>;
    if (arg.StartsWith("set") || arg == "fim") { if (velho != null) RenderPipelineManager.beginCameraRendering -= velho; System.AppDomain.CurrentDomain.SetData(CHAVE, null); }
    if (arg == "fim") return "callback tirado";
    if (arg.StartsWith("foto")) { var p = "D:/Pipa Verse/Pipa-Verse/tools/agentes_21-10/APROVACAO_29-10/T31_predios_feios/play/" + arg.Substring(5) + ".png"; UnityEditorInternal.InternalEditorUtility.RepaintAllViews(); UnityEditor.EditorApplication.QueuePlayerLoopUpdate(); ScreenCapture.CaptureScreenshot(p); return "foto " + p; }
    var a = arg.Substring(4).Split(';'); float F(int i) => float.Parse(a[i], I);
    var pos = new Vector3(F(0), F(1), F(2)); var rot = Quaternion.LookRotation(new Vector3(F(3), F(4), F(5)) - pos);
    System.Action<ScriptableRenderContext, Camera> cb = (ctx, cam) => { if (cam.cameraType == CameraType.Game && cam.targetTexture == null) cam.transform.SetPositionAndRotation(pos, rot); };
    RenderPipelineManager.beginCameraRendering += cb; System.AppDomain.CurrentDomain.SetData(CHAVE, cb);
    return "vista " + pos;
  }
}
