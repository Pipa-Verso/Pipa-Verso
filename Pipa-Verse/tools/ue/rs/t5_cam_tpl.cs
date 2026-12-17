// T5 20/10 (cópia do t9_cam_tpl): em Play, SEM câmera nova: callback de beginCameraRendering põe a Camera.main em P olhando A só na hora de renderizar
// (como casas_novas_foto_play.cs). ARG = px;py;pz;ax;ay;az  ou  fim (tira o callback; a câmera volta ao jogador).
using UnityEngine; using UnityEngine.Rendering;
public static class Script {
  const string CHAVE = "t5_foto_cb";
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    var velho = System.AppDomain.CurrentDomain.GetData(CHAVE) as System.Action<ScriptableRenderContext, Camera>;
    if (velho != null) RenderPipelineManager.beginCameraRendering -= velho; System.AppDomain.CurrentDomain.SetData(CHAVE, null);
    var c = Camera.main.GetComponent("CameraCinema") as Behaviour; if (c) c.enabled = true;
    string arg = "@ARG@"; if (arg == "fim") return "callback tirado";
    var a = arg.Split(';'); var ci = System.Globalization.CultureInfo.InvariantCulture; float F(int i) => float.Parse(a[i], ci);
    var p = new Vector3(F(0), F(1), F(2)); var rot = Quaternion.LookRotation(new Vector3(F(3), F(4), F(5)) - p);
    System.Action<ScriptableRenderContext, Camera> cb = (ctx, cam) => { if (cam == Camera.main) cam.transform.SetPositionAndRotation(p, rot); };
    RenderPipelineManager.beginCameraRendering += cb; System.AppDomain.CurrentDomain.SetData(CHAVE, cb);
    return "câmera em " + p;
  }
}
