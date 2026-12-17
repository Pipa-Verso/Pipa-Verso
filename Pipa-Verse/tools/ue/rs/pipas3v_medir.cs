// 11/11/2026 (agente 1A-pipas-npc): prova em MODO DE EDIÇÃO da distribuição das pipas dos NPCs (3 varetas predominantes,
// personalizadas raras, nenhuma de 2 varetas). Não grava cena nem asset: conta 120 NPCs pelo PipasModelos.ParaNpc() do jogo,
// compara com o baralho antigo (49 por igual, semente 2810) e fotografa uma turma de 30 montada pelo caminho do jogo
// (Pipa.ConstruirMalha) numa cena de prévia, mais as 5 crianças da história na pipa realista de 3 varetas (cores do roteiro).
// ARG = "medir" | "foto"
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.IO; using System.Linq; using System.Text; using System.Collections.Generic;
public static class Script {
  const string ARG = "@ARG@";
  const string SAI = "D:/Pipa Verse/Pipa-Verse/tools/pipas_3varetas/1A/fotos";
  static readonly Vector3 PALCO = new Vector3(0f, 3000f, 0f);
  public static string Run() {
    if (EditorApplication.isPlaying) return "ERRO: em Play";
    var sb = new StringBuilder();
    var todas = PipaVerse.PipasModelos.Todas;
    var d = PipaVerse.PipasModelos.Distribuicao;
    sb.AppendLine($"catálogo {todas.Length} pipas; fracao3Varetas={d.fracao3Varetas}; tresVaretas={d.tresVaretas.Length}; excluirNpc={d.excluirNpc.Length}; pipaRealistaNpc={d.pipaRealistaNpc}");
    string Grupo(string m) => m == null ? "NULO" : PipaVerse.PipasModelos.EhTresVaretas(m) ? "3v" : PipaVerse.PipasModelos.ForaDosNpc(m) ? "2v" : "pers";
    // ---------------- antes: o baralho antigo (49 embaralhadas, semente 2810, em sequência)
    var b = Enumerable.Range(0, todas.Length).ToArray(); var r = new System.Random(2810);
    for (int i = b.Length - 1; i > 0; i--) { int j = r.Next(i + 1); (b[i], b[j]) = (b[j], b[i]); }
    var antes = Enumerable.Range(0, 120).Select(k => todas[b[k % b.Length]].modelo).ToList();
    // ---------------- depois: o ParaNpc novo, do começo
    PipaVerse.PipasModelos.ReiniciarNpc();
    var depois = Enumerable.Range(0, 120).Select(_ => PipaVerse.PipasModelos.ParaNpc()).ToList();
    PipaVerse.PipasModelos.ReiniciarNpc();
    void Contar(string nome, List<string> l) {
      int n3 = l.Count(m => Grupo(m) == "3v"), np = l.Count(m => Grupo(m) == "pers"), n2 = l.Count(m => Grupo(m) == "2v"), nn = l.Count(m => m == null);
      sb.AppendLine($"{nome}: 120 NPCs -> 3 varetas {n3} ({n3 / 1.2f:0.0}%), personalizadas {np} ({np / 1.2f:0.0}%), 2 varetas {n2}, nulo {nn}; {l.Distinct().Count()} modelos");
      for (int t = 0; t < 4; t++) { var tu = l.Skip(t * 30).Take(30).ToList();
        sb.AppendLine($"   turma {t + 1} (30 seguidos): 3v {tu.Count(m => Grupo(m) == "3v")}, pers {tu.Count(m => Grupo(m) == "pers")}, 2v {tu.Count(m => Grupo(m) == "2v")}; maior repetição de um modelo {tu.GroupBy(m => m).Max(g => g.Count())}; vizinhos iguais {Enumerable.Range(1, tu.Count - 1).Count(i => tu[i] == tu[i - 1])}"); }
      sb.AppendLine("   por modelo: " + string.Join(", ", l.GroupBy(m => m ?? "NULO").OrderByDescending(g => g.Count()).Select(g => $"{g.Key}[{Grupo(g.Key)}]={g.Count()}")));
    }
    Contar("ANTES (baralho de 49)", antes);
    Contar("DEPOIS (ParaNpc 11/11)", depois);
    var faltam = d.tresVaretas.Where(m => PipaVerse.PipasModelos.De(m) == null).ToList();
    sb.AppendLine("tresVaretas fora do catálogo: " + (faltam.Count == 0 ? "nenhum" : string.Join(",", faltam)));
    sb.AppendLine("excluirNpc ainda no catálogo (o 1B apaga): " + string.Join(",", d.excluirNpc.Where(m => PipaVerse.PipasModelos.De(m) != null)));
    sb.AppendLine("sequência dos 30 primeiros (3 = 3 varetas, P = personalizada, X = 2 varetas): " + string.Join(" ", depois.Take(30).Select(m => Grupo(m) == "3v" ? "3" : Grupo(m) == "pers" ? "P" : "X")));
    if (ARG != "foto") return sb.ToString();
    // ---------------- foto: turma de 30 (os 30 primeiros) + as 5 da história
    Directory.CreateDirectory(SAI);
    var ps = EditorSceneManager.NewPreviewScene();
    try {
      var luz = new GameObject("sol"); EditorSceneManager.MoveGameObjectToScene(luz, ps);
      var l = luz.AddComponent<Light>(); l.type = LightType.Directional; l.intensity = 1.5f; luz.transform.rotation = Quaternion.Euler(35f, -25f, 0f);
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
        var g = PipaVerse.Pipa.ConstruirMalha(Color.white, modeloRef: depois[k]);
        EditorSceneManager.MoveGameObjectToScene(g, ps);
        g.transform.position = PALCO + new Vector3(((k % 10) - 4.5f) * 2.1f, (1 - k / 10) * 3.6f, 0f);
        g.transform.rotation = Quaternion.Euler(0f, 180f, 0f); objs.Add(g);
      }
      cam.transform.position = PALCO + new Vector3(0f, -0.6f, -46f); cam.transform.rotation = Quaternion.identity;
      Foto("turma30_npc_depois");
      foreach (var o in objs) Object.DestroyImmediate(o); objs.Clear();
      var cores = new[] { new Color(0.95f, 0.75f, 0.1f), new Color(0.2f, 0.6f, 0.95f), new Color(0.15f, 0.7f, 0.35f), new Color(0.85f, 0.25f, 0.6f), new Color(0.95f, 0.45f, 0.15f) };
      for (int k = 0; k < 5; k++) {
        var g = PipaVerse.Pipa.ConstruirMalha(cores[k], modelo: PipaVerse.PipasModelos.PipaRealistaNpc);
        EditorSceneManager.MoveGameObjectToScene(g, ps);
        g.transform.position = PALCO + new Vector3((k - 2f) * 1.5f, 0.2f, 0f); g.transform.rotation = Quaternion.Euler(0f, 180f, 0f); objs.Add(g);
      }
      cam.transform.position = PALCO + new Vector3(0f, 0.2f, -14f); cam.transform.rotation = Quaternion.identity;
      Foto("historia5_raia_3varetas");
      cam.transform.position = PALCO + new Vector3(0f, 0.2f, 3.4f); cam.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
      Foto("historia_raia_costas_varetas");
      foreach (var o in objs) Object.DestroyImmediate(o);
      rt.Release(); Object.DestroyImmediate(rt);
    } finally { EditorSceneManager.ClosePreviewScene(ps); }
    return sb.ToString();
  }
}
