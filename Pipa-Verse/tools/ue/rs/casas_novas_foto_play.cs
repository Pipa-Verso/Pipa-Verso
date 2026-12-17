// [17/10/2026] Casas novas — fotos em Play SEM câmera nova e sem mover o jogador: um callback de
// RenderPipelineManager.beginCameraRendering põe a Camera.main no ponto da foto só na hora de renderizar
// (o CameraRig continua seguindo o jogador; ao tirar o callback a câmera volta sozinha).
// Modo (@ARG@): "set N" = liga a vista N; "foto NOME" = ScreenCapture da Game view; "fim" = tira o callback.
using UnityEngine; using UnityEngine.Rendering; using System.Linq; using System.Collections.Generic;
public static class Script {
  const string CHAVE = "casas_novas_foto_cb";
  static Transform Raiz() { var c = GameObject.Find("ReeloCityBairros"); return c ? c.transform.Find("CasasNovas") : null; }
  static Bounds Caixa(Transform t) { var rs = t.GetComponentsInChildren<Renderer>(); var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds); return b; }
  // direção mais livre a partir da casa (a 3 m de altura) = lado da rua
  static Vector3 LadoLivre(Vector3 c, float raio) {
    Vector3 melhor = Vector3.forward; float dm = -1;
    for (int k = 0; k < 16; k++) {
      var d = Quaternion.Euler(0, k * 22.5f, 0) * Vector3.forward; var o = c + d * raio + Vector3.up * 3f;
      float dist = Physics.Raycast(o, d, out var h, 80f, ~0, QueryTriggerInteraction.Ignore) ? h.distance : 80f;
      if (dist > dm) { dm = dist; melhor = d; }
    }
    return melhor;
  }
  // frente da casa no mundo: frente do modelo (eixo local do Blender) girada pelo yaw do plano; giro Unity = -(yaw + 180)
  static Vector3 Frente(Transform t) {
    var fr = new Dictionary<string, Vector2> { {"Vila_Casa1", Vector2.up}, {"Vila_Casa2", Vector2.up}, {"Vila_Casa3", Vector2.right}, {"Galpao", Vector2.right},
      {"Loterica", Vector2.right}, {"Mecanica", Vector2.down}, {"Predio1", Vector2.down}, {"Praca_Casa1", Vector2.down}, {"Praca_Casa2", Vector2.left} };
    var f = fr.First(k => t.name.Contains(k.Key)).Value; float yaw = (-t.eulerAngles.y - 180f) * Mathf.Deg2Rad;
    return new Vector3(f.x * Mathf.Cos(yaw) - f.y * Mathf.Sin(yaw), 0, f.x * Mathf.Sin(yaw) + f.y * Mathf.Cos(yaw));
  }
  static (Vector3 pos, Vector3 alvo, string nome) Vista(int n) {
    var raiz = Raiz();
    List<Transform> G(string g) => raiz.Find(g).Cast<Transform>().ToList();
    Vector3 Media(List<Transform> l) => l.Aggregate(Vector3.zero, (a, t) => a + t.position) / l.Count;
    (Vector3, Vector3, string) Perto(Transform t, float dist, float alt, string nome) {
      var b = Caixa(t); var c = b.center; float r = Mathf.Max(b.extents.x, b.extents.z);
      var d = Frente(t); var p = c + d * (r + dist); p.y = b.min.y + alt;
      return (p, new Vector3(c.x, b.min.y + b.size.y * 0.4f, c.z), nome + " " + t.name);
    }
    Transform Primeiro(string g, string modelo, int pula = 0) => G(g).Where(t => t.name.Contains(modelo)).Skip(pula).First();
    switch (n) {
      case 0: { var m = Media(G("Praca")); return (m + new Vector3(-70, 75, -70), m, "Praca_aerea"); }
      case 1: return Perto(Primeiro("Praca", "Praca_Casa1", 20), 10, 1.7f, "Praca_casa_rua");
      case 2: return Perto(Primeiro("Praca", "Praca_Casa2"), 14, 6f, "Praca_mansao");
      case 3: { var m = Media(G("LajeNova")); return (m + new Vector3(60, 70, -60), m, "Laje_aerea"); }
      case 4: return Perto(Primeiro("LajeNova", "Predio1"), 18, 3f, "Laje_Predio1");
      case 5: {
        var esc = Object.FindObjectsByType<Transform>(FindObjectsSortMode.None).Where(t => t.name.StartsWith("Escadaria")).OrderBy(t => (t.position - Media(G("LajeNova"))).sqrMagnitude).FirstOrDefault();
        if (!esc) return (Vector3.zero, Vector3.zero, "sem escadaria");
        var b = Caixa(esc); var topo = new Vector3(b.center.x, b.max.y, b.center.z);
        return (topo + new Vector3(0, 1.7f, 0) - (b.center - new Vector3(b.center.x, b.center.y, b.min.z)).normalized * 2, topo + Vector3.forward * 15 + Vector3.down * 2, "Laje_topo_escadaria " + esc.name);
      }
      case 6: return Perto(Primeiro("Quadras", "Loterica"), 9, 1.7f, "Loterica");
      case 7: { var m = Media(G("Quadras")); return (m + new Vector3(-90, 110, 90), m, "Quadras_aerea"); }
      case 8: return Perto(Primeiro("Quadras", "Galpao"), 12, 1.7f, "Galpao");
      case 9: return Perto(Primeiro("Quadras", "Mecanica"), 10, 1.7f, "Mecanica");
      case 10: return Perto(Primeiro("Quadras", "Vila_Casa3_c"), 7, 1.7f, "Vila_Casa3_cor");
      case 11: return Perto(Primeiro("Quadras", "Vila_Casa1_c"), 6, 1.7f, "Vila_Casa1_cor");
      case 12: return Perto(Primeiro("LajeNova", "Vila_Casa2", 30), 8, 4f, "Laje_casas_vila");
      case 13: { var t = Primeiro("Praca", "Praca_Casa2"); var b = Caixa(t); return (b.center + Frente(t) * 30 + Vector3.up * 30, b.center, "Praca_mansao_alto"); }
      case 15: { var t = Primeiro("Praca", "Praca_Casa1", 20); var b = Caixa(t); return (b.center - Frente(t) * 14 + Vector3.up * 12, b.center, "Praca_fundos_perto"); }
      case 16: { var t = Primeiro("Praca", "Praca_Casa1", 20); var b = Caixa(t); return (b.center + Frente(t) * 14 + Vector3.up * 10, b.center, "Praca_frente_perto"); }
      case 14: { var t = Primeiro("Praca", "Praca_Casa1", 20); var b = Caixa(t); return (b.center - Frente(t) * 35 + Vector3.up * 28, b.center, "Praca_fundos_alto"); }
    }
    return (Vector3.zero, Vector3.zero, "?");
  }
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    string arg = "@ARG@";
    var velho = System.AppDomain.CurrentDomain.GetData(CHAVE) as System.Action<ScriptableRenderContext, Camera>;
    if (arg.StartsWith("set") || arg == "fim") { if (velho != null) RenderPipelineManager.beginCameraRendering -= velho; System.AppDomain.CurrentDomain.SetData(CHAVE, null); }
    if (arg == "fim") return "callback tirado; câmera volta ao jogador";
    if (arg.StartsWith("foto")) {
      var p = System.IO.Path.GetFullPath("../tools/casas_novas/fotos_play/" + arg.Substring(5) + ".png");
      System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(p)); ScreenCapture.CaptureScreenshot(p); return "foto " + p;
    }
    int n = int.Parse(arg.Substring(4));
    var (pos, alvo, nome) = Vista(n);
    var rot = Quaternion.LookRotation(alvo - pos);
    System.Action<ScriptableRenderContext, Camera> cb = (ctx, cam) => { if (cam == Camera.main) cam.transform.SetPositionAndRotation(pos, rot); };
    RenderPipelineManager.beginCameraRendering += cb; System.AppDomain.CurrentDomain.SetData(CHAVE, cb);
    var ciclo = Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None).FirstOrDefault(m => m.GetType().Name == "CicloDiaNoite");
    return $"vista {n} {nome} pos={pos} alvo={alvo} ciclo={(ciclo ? ciclo.name : "-")}";
  }
}
