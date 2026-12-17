// 05/11/2026 agente S (magenta): fotos em Play das CasaFavela SEM câmera nova e SEM RenderTexture (mesmo método do Q2):
// callback de beginCameraRendering põe a Camera.main no ponto só na hora de renderizar; foto = ScreenCapture da Game view.
// Pedido em tools/agentes_2026-11-05/S_magenta/foto_arg.txt (uma linha):
//   "lista" | "set <nome exato> <distância m> <altura m> <ângulo graus>" | "foto <arquivo.png>" | "fim"
using UnityEngine; using UnityEngine.Rendering; using System.Linq; using System.Globalization; using System.Text;
public static class Script {
  const string CHAVE = "s_magenta_foto_cb";
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    var ci = CultureInfo.InvariantCulture;
    var arg = System.IO.File.ReadAllText("D:/Pipa Verse/Pipa-Verse/tools/agentes_2026-11-05/S_magenta/foto_arg.txt").Trim();
    var velho = System.AppDomain.CurrentDomain.GetData(CHAVE) as System.Action<ScriptableRenderContext, Camera>;
    if (arg.StartsWith("set") || arg == "fim") { if (velho != null) RenderPipelineManager.beginCameraRendering -= velho; System.AppDomain.CurrentDomain.SetData(CHAVE, null); }
    if (arg == "fim") return "callback tirado";
    var raizB = GameObject.Find("ReeloCityBairros");
    if (arg == "lista") {
      var sb = new StringBuilder();
      foreach (var t in raizB.GetComponentsInChildren<Transform>(true).Where(t => t.name.StartsWith("CasaFavela_") && t.name.Contains("_C_")))
      {
        int mag = 0, tot = 0;
        foreach (var r in t.GetComponentsInChildren<Renderer>(true)) { tot++; foreach (var m in r.sharedMaterials) if (m == null || m.shader == null || m.shader.name == "Hidden/InternalErrorShader" || !m.shader.isSupported) { mag++; break; } }
        sb.AppendLine(t.name + " ativo=" + t.gameObject.activeInHierarchy + " pos=" + t.position + " renderers=" + tot + " quebrados=" + mag);
      }
      return sb.ToString();
    }
    if (arg.StartsWith("foto")) {
      var p = "D:/Pipa Verse/Pipa-Verse/production/qa/evidence/magenta-2026-11-05/" + arg.Substring(5).Trim();
      System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(p)); ScreenCapture.CaptureScreenshot(p); return "foto " + p;
    }
    var a = arg.Split(' ');
    var alvo = raizB.GetComponentsInChildren<Transform>(false).FirstOrDefault(t => t.name == a[1]);
    if (!alvo) return "não achou " + a[1];
    float dist = float.Parse(a[2], ci), alt = float.Parse(a[3], ci), ang = float.Parse(a[4], ci);
    var rs = alvo.GetComponentsInChildren<MeshRenderer>(false).Where(r => r.enabled).ToArray();
    var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
    var d = Quaternion.Euler(0, ang, 0) * Vector3.forward;
    float raio = Mathf.Abs(d.x) * b.extents.x + Mathf.Abs(d.z) * b.extents.z;
    var pos = new Vector3(b.center.x, b.min.y + alt, b.center.z) + d * (raio + dist);
    var rot = Quaternion.LookRotation(b.center - pos);
    System.Action<ScriptableRenderContext, Camera> cb = (ctx, cam) => { if (cam == Camera.main) cam.transform.SetPositionAndRotation(pos, rot); };
    RenderPipelineManager.beginCameraRendering += cb; System.AppDomain.CurrentDomain.SetData(CHAVE, cb);
    return $"vista {alvo.name} pos={pos} centro={b.center} renderers={rs.Length}";
  }
}
