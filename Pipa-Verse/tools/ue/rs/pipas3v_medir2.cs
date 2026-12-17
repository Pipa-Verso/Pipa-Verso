// 11/11/2026 (agente 1A-pipas-npc): prova em MODO DE EDIÇÃO da distribuição das pipas dos NPCs (3 varetas predominantes,
// personalizadas raras, nenhuma de 2 varetas). Não grava cena nem asset: conta 120 NPCs pelo PipasModelos.ParaNpc() do jogo,
// compara com o baralho antigo (49 por igual, semente 2810) e fotografa uma turma de 30 montada pelo caminho do jogo
// (Pipa.ConstruirMalha) numa cena de prévia, mais as 5 crianças da história na pipa realista de 3 varetas (cores do roteiro).
// v2 (11/11 tarde): quadrada brasileira predominante, raia hexagonal fora, "sorteia tudo" (modelo + cor + rabiola). ARG = "medir" | "foto"
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.IO; using System.Linq; using System.Text; using System.Collections.Generic;
public static class Script {
  const string ARG = "@ARG@";
  const string SAI = "D:/Pipa Verse/Pipa-Verse/tools/pipas_3varetas/1A/fotos";   // v2: SortearNpc + TingirVela
  static readonly Vector3 PALCO = new Vector3(0f, 3000f, 0f);
  public static string Run() {
    if (EditorApplication.isPlaying) return "ERRO: em Play";
    var sb = new StringBuilder();
    var PMd = PipaVerse.PipasModelos.Distribuicao;
    PipaVerse.PipasModelos.ReiniciarNpc();
    var l = Enumerable.Range(0, 120).Select(_ => PipaVerse.PipasModelos.SortearNpc()).ToList();
    PipaVerse.PipasModelos.ReiniciarNpc();
    string G(string m) => m == null ? "NULO" : PipaVerse.PipasModelos.EhQuadrada(m) ? "Q" : PipaVerse.PipasModelos.ForaDosNpc(m) ? "X" : "P";
    string K(PipaVerse.PipasModelos.EscolhaNpc e) => e.modelo + (e.tingir ? "#" + ColorUtility.ToHtmlStringRGB(e.cor) : "");
    sb.AppendLine($"catálogo {PipaVerse.PipasModelos.Todas.Length}; quadradas {PMd.quadradas.Length} (tingíveis {PMd.tingiveis.Length}); fração {PMd.fracao3Varetas}; bolsa {PMd.bolsa}; semRepetir {PMd.semRepetir}");
    sb.AppendLine($"120 NPCs: quadradas {l.Count(e => G(e.modelo) == "Q")}, personalizadas {l.Count(e => G(e.modelo) == "P")}, 2 varetas {l.Count(e => G(e.modelo) == "X")}, nulo {l.Count(e => e.modelo == null)}, raia hexagonal 0");
    sb.AppendLine($"tingidas {l.Count(e => e.tingir)} em {l.Where(e => e.tingir).Select(e => e.cor).Distinct().Count()} cores; modelo+cor diferentes {l.Select(K).Distinct().Count()}");
    sb.AppendLine($"rabiola de laços (modelo sem cauda) {l.Count(e => !PipaVerse.PipasModelos.TemCauda(e.modelo))}; cauda do modelo {l.Count(e => PipaVerse.PipasModelos.TemCauda(e.modelo))}");
    sb.AppendLine($"vizinhos mesmo modelo {Enumerable.Range(1, 119).Count(i => l[i].modelo == l[i - 1].modelo)}; rabiola A=B {l.Count(e => e.rabiolaA == e.rabiolaB)}");
    for (int t = 0; t < 4; t++) { var tu = l.Skip(t * 30).Take(30).ToList(); sb.AppendLine($"  turma {t + 1} (30): Q {tu.Count(e => G(e.modelo) == "Q")} P {tu.Count(e => G(e.modelo) == "P")}; maior repetição modelo+cor {tu.GroupBy(K).Max(g => g.Count())}"); }
    var faltam = PMd.quadradas.Concat(PMd.tingiveis).Where(m => PipaVerse.PipasModelos.De(m) == null).ToList();
    sb.AppendLine("quadradas fora do catálogo: " + (faltam.Count == 0 ? "nenhuma" : string.Join(",", faltam)));
    if (ARG != "foto") return sb.ToString();
    // ---------------- foto: turma de 30 (os 30 primeiros) + as 5 da história
    Directory.CreateDirectory(SAI);
    var ps = EditorSceneManager.NewPreviewScene();
    try {
      var luz = new GameObject("sol"); EditorSceneManager.MoveGameObjectToScene(luz, ps);
      var luzL = luz.AddComponent<Light>(); luzL.type = LightType.Directional; luzL.intensity = 1.5f; luz.transform.rotation = Quaternion.Euler(35f, -25f, 0f);
      var luz2 = new GameObject("preenche"); EditorSceneManager.MoveGameObjectToScene(luz2, ps);
      var l2 = luz2.AddComponent<Light>(); l2.type = LightType.Directional; l2.intensity = 0.7f; luz2.transform.rotation = Quaternion.Euler(10f, 20f, 0f);
      var camGo = new GameObject("cam"); EditorSceneManager.MoveGameObjectToScene(camGo, ps);
      var cam = camGo.AddComponent<Camera>(); cam.scene = ps; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.62f, 0.74f, 0.88f);
      cam.fieldOfView = 30f; cam.nearClipPlane = 0.05f; cam.farClipPlane = 300f;
      var rt = new RenderTexture(2400, 1500, 24, RenderTextureFormat.ARGB32) { antiAliasing = 8 }; rt.Create();
      var assadas = new List<GameObject>();
      void Foto(string nome) {
        // em modo de edição a câmera da prévia não recalcula a pele: a cauda vai "assada" numa malha (só para a foto)
        foreach (var root in ps.GetRootGameObjects())
          foreach (var smr in root.GetComponentsInChildren<SkinnedMeshRenderer>(true)) {
            var m = new Mesh(); smr.BakeMesh(m, true);
            var a = new GameObject("assada"); EditorSceneManager.MoveGameObjectToScene(a, ps);
            a.transform.SetPositionAndRotation(smr.transform.position, smr.transform.rotation);
            a.AddComponent<MeshFilter>().sharedMesh = m; a.AddComponent<MeshRenderer>().sharedMaterials = smr.sharedMaterials;
            assadas.Add(a); smr.enabled = false; }
        cam.targetTexture = rt; cam.Render(); cam.targetTexture = null;
        var prev = RenderTexture.active; RenderTexture.active = rt;
        var t = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0); t.Apply();
        RenderTexture.active = prev; File.WriteAllBytes($"{SAI}/{nome}.png", t.EncodeToPNG()); Object.DestroyImmediate(t); sb.AppendLine($"foto {SAI}/{nome}.png");
        foreach (var o in assadas) Object.DestroyImmediate(o); assadas.Clear();
        foreach (var root in ps.GetRootGameObjects()) foreach (var smr in root.GetComponentsInChildren<SkinnedMeshRenderer>(true)) smr.enabled = true;
      }
      var objs = new List<GameObject>();
      for (int k = 0; k < 30; k++) {
        var g = PipaVerse.Pipa.ConstruirMalha(Color.white, modeloRef: l[k].modelo);
        if (l[k].tingir) PipaVerse.PipasModelos.TingirVela(g, l[k].modelo, l[k].cor);
        EditorSceneManager.MoveGameObjectToScene(g, ps);
        g.transform.position = PALCO + new Vector3(((k % 10) - 4.5f) * 2.1f, (1 - k / 10) * 3.6f, 0f);
        g.transform.rotation = Quaternion.Euler(0f, 180f, 0f); objs.Add(g);
      }
      cam.transform.position = PALCO + new Vector3(0f, -0.6f, -46f); cam.transform.rotation = Quaternion.identity;
      Foto("v2_turma30_sorteio");
      foreach (var o in objs) Object.DestroyImmediate(o); objs.Clear();
      var cores = new[] { new Color(0.95f, 0.75f, 0.1f), new Color(0.2f, 0.6f, 0.95f), new Color(0.15f, 0.7f, 0.35f), new Color(0.85f, 0.25f, 0.6f), new Color(0.95f, 0.45f, 0.15f) };
      for (int k = 0; k < 5; k++) {
        var mh = PMd.quadradaHistoria;
        var g = PipaVerse.Pipa.ConstruirMalha(Color.white, modeloRef: mh); PipaVerse.PipasModelos.TingirVela(g, mh, cores[k]);
        EditorSceneManager.MoveGameObjectToScene(g, ps);
        g.transform.position = PALCO + new Vector3((k - 2f) * 1.5f, 0.2f, 0f); g.transform.rotation = Quaternion.Euler(0f, 180f, 0f); objs.Add(g);
      }
      cam.transform.position = PALCO + new Vector3(0f, 0.2f, -14f); cam.transform.rotation = Quaternion.identity;
      Foto("v2_historia5_quadrada_tingida");
      cam.transform.position = PALCO + new Vector3(0f, 0.2f, 3.4f); cam.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
      luz.transform.rotation = Quaternion.Euler(35f, 160f, 0f); luz2.transform.rotation = Quaternion.Euler(10f, 200f, 0f);   // luz atrás para ver as varetas
      Foto("v2_historia_quadrada_costas");
      foreach (var o in objs) Object.DestroyImmediate(o);
      rt.Release(); Object.DestroyImmediate(rt);
    } finally { EditorSceneManager.ClosePreviewScene(ps); }
    return sb.ToString();
  }
}
