// 05/11/2026 agente Q2 (casas flutuando): fotos em Play rente à base das casas SEM câmera nova e SEM RenderTexture.
// Um callback de RenderPipelineManager.beginCameraRendering põe a Camera.main no ponto da foto só na hora de renderizar
// (o CameraRig segue o jogador; tirando o callback a câmera volta sozinha). Foto = ScreenCapture da Game view.
// Pedido em tools/agentes_2026-11-05/Q_casas_flutuando/foto_arg.txt (uma linha):
//   "set <trecho do nome> <distância m> <altura do olho acima da base m> <ângulo em volta, graus>" | "foto <arquivo.png>" | "fim"
using UnityEngine; using UnityEngine.Rendering; using System.Linq; using System.Globalization;
public static class Script {
  const string CHAVE = "q2_foto_base_cb";
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    var ci = CultureInfo.InvariantCulture;
    var arg = System.IO.File.ReadAllText("D:/Pipa Verse/Pipa-Verse/tools/agentes_2026-11-05/Q_casas_flutuando/foto_arg.txt").Trim();
    var velho = System.AppDomain.CurrentDomain.GetData(CHAVE) as System.Action<ScriptableRenderContext, Camera>;
    if (arg.StartsWith("set") || arg == "fim") { if (velho != null) RenderPipelineManager.beginCameraRendering -= velho; System.AppDomain.CurrentDomain.SetData(CHAVE, null); }
    if (arg == "fim") return "callback tirado";
    if (arg.StartsWith("foto")) {
      var p = "D:/Pipa Verse/Pipa-Verse/production/qa/evidence/casas-no-chao-2026-11-05/" + arg.Substring(5).Trim();
      System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(p)); ScreenCapture.CaptureScreenshot(p); return "foto " + p;
    }
    var a = arg.Split(' ');
    var alvo = GameObject.Find("ReeloCityBairros").GetComponentsInChildren<Transform>(false).Where(t => t.name.Contains(a[1])).OrderBy(t => t.name.Length).FirstOrDefault();
    if (!alvo) return "não achou " + a[1];
    float dist = float.Parse(a[2], ci), alt = float.Parse(a[3], ci), ang = float.Parse(a[4], ci);
    var rs = alvo.GetComponentsInChildren<MeshRenderer>(false).Where(r => r.enabled && !r.transform.name.Contains("Longe") && !(r.transform.parent && r.transform.parent.name == "Longe")).ToArray();
    var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
    var d = Quaternion.Euler(0, ang, 0) * Vector3.forward;
    float raio = Mathf.Abs(d.x) * b.extents.x + Mathf.Abs(d.z) * b.extents.z;
    // altura pelo CHÃO onde a câmera está (raio nos colisores fora da casa), não pelo fundo da caixa (peça solta abaixo do piso)
    var xz = new Vector3(b.center.x, 0, b.center.z) + d * (raio + dist); float chao = b.min.y;
    foreach (var h in Physics.RaycastAll(xz + Vector3.up * 60f, Vector3.down, 120f, ~0, QueryTriggerInteraction.Ignore).OrderBy(h => h.distance)) if (!h.transform.IsChildOf(alvo) && h.point.y < 1.5f) { chao = h.point.y; break; }   // copa de árvore, telhado vizinho e fio ficam de fora (bairros planos)
    var pos = new Vector3(xz.x, chao + alt, xz.z);
    var olhar = new Vector3(b.center.x, chao + 0.3f, b.center.z) + d * raio;   // aponta para a base na face voltada à câmera
    var rot = Quaternion.LookRotation(olhar - pos);
    System.Action<ScriptableRenderContext, Camera> cb = (ctx, cam) => { if (cam == Camera.main) cam.transform.SetPositionAndRotation(pos, rot); };
    RenderPipelineManager.beginCameraRendering += cb; System.AppDomain.CurrentDomain.SetData(CHAVE, cb);
    return $"vista {alvo.name} chao={chao:F3} base={b.min.y:F3} pos={pos} olhar={olhar}";
  }
}
