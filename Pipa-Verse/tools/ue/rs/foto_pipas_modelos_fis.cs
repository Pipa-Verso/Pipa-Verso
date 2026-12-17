// 28/10/2026: prova em MODO DE EDIÇÃO das 49 pipas-modelo pelo caminho do jogo (Pipa.ConstruirMalha(modeloRef) → PipasModelos):
// monta numa cena de prévia (a cena aberta não muda), com sol e céu, e fotografa em grade (1600x1000, ≤ 2560 pela regra).
// Também confere o catálogo (49 skins na Reelo Pipas com preço) e o baralho dos NPCs (turma de 30 sem repetir).
// ARG = "grade" (todas, 5 fotos de 10) | "<modelo>" (uma de perto, frente e costas).
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.IO; using System.Linq; using System.Text; using System.Collections.Generic;
public static class Script {
  const string ARG = "fisica";
  static readonly Vector3 PALCO = new Vector3(0f, 3000f, 0f);
  const string SAI = "D:/Pipa Verse/Pipa-Verse/tools/historia/cap2/pipa/modelos_ref/fotos_unity";
  public static string Run() {
    if (EditorApplication.isPlaying) return "ERRO: em Play";
    Directory.CreateDirectory(SAI); var sb = new StringBuilder();
    var skins = PipaVerse.Demo.Catalogo.Itens.Where(i => !string.IsNullOrEmpty(i.modeloRef)).ToList();
    sb.AppendLine($"catálogo: {skins.Count} skins de pipa-modelo, preço {skins.Min(i => i.preco)}–{skins.Max(i => i.preco)} RC");
    var turma = Enumerable.Range(0, 30).Select(_ => PipaVerse.PipasModelos.ParaNpc()).ToList();
    sb.AppendLine($"NPCs: 30 seguidos → {turma.Distinct().Count()} modelos diferentes");
    var ps = EditorSceneManager.NewPreviewScene();
    try {
      var luz = new GameObject("sol"); EditorSceneManager.MoveGameObjectToScene(luz, ps);
      var l = luz.AddComponent<Light>(); l.type = LightType.Directional; l.intensity = 1.5f; luz.transform.rotation = Quaternion.Euler(35f, -25f, 0f);
      var luz2 = new GameObject("preenche"); EditorSceneManager.MoveGameObjectToScene(luz2, ps);
      var l2 = luz2.AddComponent<Light>(); l2.type = LightType.Directional; l2.intensity = 0.7f; luz2.transform.rotation = Quaternion.Euler(10f, 20f, 0f);
      var camGo = new GameObject("cam"); EditorSceneManager.MoveGameObjectToScene(camGo, ps);
      var cam = camGo.AddComponent<Camera>(); cam.scene = ps; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.62f, 0.74f, 0.88f);
      cam.fieldOfView = 30f; cam.nearClipPlane = 0.05f; cam.farClipPlane = 200f;
      var rt = new RenderTexture(1600, 1000, 24, RenderTextureFormat.ARGB32) { antiAliasing = 8 }; rt.Create();
      // em modo de edição a câmera da prévia não recalcula a pele: a foto usa a pose atual "assada" numa malha (só para a prova)
      var assadas = new List<GameObject>();
      void Assar() {
        foreach (var o in assadas) Object.DestroyImmediate(o); assadas.Clear();
        foreach (var root in ps.GetRootGameObjects())
          foreach (var smr in root.GetComponentsInChildren<SkinnedMeshRenderer>(true)) {
            smr.enabled = true; var m = new Mesh(); smr.BakeMesh(m, true);
            var a = new GameObject("assada"); EditorSceneManager.MoveGameObjectToScene(a, ps);
            a.transform.SetPositionAndRotation(smr.transform.position, smr.transform.rotation);
            a.AddComponent<MeshFilter>().sharedMesh = m; a.AddComponent<MeshRenderer>().sharedMaterials = smr.sharedMaterials;
            assadas.Add(a); smr.enabled = false; }
      }
      void Foto(string nome) {
        Assar();
        cam.targetTexture = rt; cam.Render(); cam.targetTexture = null;
        var prev = RenderTexture.active; RenderTexture.active = rt;
        var t = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0); t.Apply();
        RenderTexture.active = prev; File.WriteAllBytes($"{SAI}/{nome}.png", t.EncodeToPNG()); Object.DestroyImmediate(t); sb.AppendLine("foto " + nome);
        foreach (var o in assadas) Object.DestroyImmediate(o); assadas.Clear();
        foreach (var root in ps.GetRootGameObjects()) foreach (var smr in root.GetComponentsInChildren<SkinnedMeshRenderer>(true)) smr.enabled = true;
      }
      GameObject Pipa(string modelo, Vector3 pos) {
        var g = PipaVerse.Pipa.ConstruirMalha(Color.white, modeloRef: modelo);
        EditorSceneManager.MoveGameObjectToScene(g, ps); g.transform.position = pos;
        g.transform.rotation = Quaternion.Euler(0f, 180f, 0f);   // frente (+Z) para a câmera em −Z... a câmera olha +Z: girar a frente para ela
        return g;
      }
      if (ARG == "fisica") {
        // 4 pipas com cauda: rabo largo, fitas com laços, biruta com franjas, rabiola de sacola; vento de 7 m/s de lado (para −X)
        string[] ms = { "Leao", "Losango_cauda", "Delta_arco_iris", "Plastico_rosa_preto" };
        var vento = new PipaVerse.Vento { velocidade = 7f, direcao = 90f, rajadas = 0.25f };
        var objs = new List<GameObject>();
        for (int k = 0; k < ms.Length; k++) objs.Add(Pipa(ms[k], PALCO + new Vector3((k - 1.5f) * 3.6f, 2.5f, 0f)));
        cam.transform.position = PALCO + new Vector3(0f, 0.6f, -19f); cam.transform.rotation = Quaternion.identity;
        Foto("fisica_0_parada");
        var fis = objs.Select(o => PipaVerse.PipasModelos.Fisica(o)).ToList();
        for (int k = 0; k < ms.Length; k++) sb.AppendLine($"{ms[k]}: física {(fis[k] != null && fis[k].TemCauda ? "ok" : "SEM CAUDA COM OSSOS")}");
        var ossos = objs.Select(o => o.GetComponentsInChildren<Transform>(true).Where(t => t.name.Length == 6 && t.name[0] == 'c' && t.name[3] == '_' && t.parent != null).GroupBy(t => t.name).Select(g => g.First()).ToList()).ToList();
        var antes = ossos.Select(l => l.Select(t => t.position).ToList()).ToList();
        for (int i = 0; i < 240; i++) { vento.Update(1f / 60f); foreach (var f in fis) if (f != null) { f.vento = vento; f.Avancar(1f / 60f, true); } }
        Foto("fisica_1_vento_4s");
        for (int k = 0; k < ms.Length; k++) {
          float mov = 0f; for (int i = 0; i < ossos[k].Count; i++) mov = Mathf.Max(mov, (ossos[k][i].position - antes[k][i]).magnitude);
          // comprimento: cada osso k até o k+1 da mesma cadeia, antes × depois
          float erro = 0f; var por = ossos[k].ToDictionary(t => t.name, t => t); var idx = ossos[k].Select((t, i) => (t, i)).ToDictionary(x => x.t.name, x => x.i);
          foreach (var t in ossos[k]) { var prox = t.name.Substring(0, 4) + (int.Parse(t.name.Substring(4, 2)) + 1).ToString("00");
            if (!por.TryGetValue(prox, out var u)) continue;
            float l0 = (antes[k][idx[prox]] - antes[k][idx[t.name]]).magnitude, l1 = (u.position - t.position).magnitude; erro = Mathf.Max(erro, Mathf.Abs(l1 - l0) / Mathf.Max(1e-4f, l0)); }
          sb.AppendLine($"{ms[k]}: {ossos[k].Count} ossos; maior deslocamento com o vento {mov:0.00} m; erro de comprimento máx. {erro * 100f:0.0}%");
        }
        for (int i = 0; i < 240; i++) foreach (var f in fis) if (f != null) { f.vento = null; f.Avancar(1f / 60f, true); }
        Foto("fisica_2_sem_vento_caiu");
        foreach (var o in objs) Object.DestroyImmediate(o);
      } else if (ARG == "grade") {
        var todas = PipaVerse.PipasModelos.Todas;
        for (int f = 0; f * 10 < todas.Length; f++) {
          var objs = new List<GameObject>();
          for (int k = 0; k < 10 && f * 10 + k < todas.Length; k++)
            objs.Add(Pipa(todas[f * 10 + k].modelo, PALCO + new Vector3((k % 5 - 2) * 3.2f, k < 5 ? 3.4f : -1.2f, 0f)));
          cam.transform.position = PALCO + new Vector3(0f, 0.6f, -24f); cam.transform.rotation = Quaternion.identity;
          Foto($"grade_{f}");
          foreach (var o in objs) Object.DestroyImmediate(o);
        }
      } else {
        var g = Pipa(ARG, PALCO);
        var b = new Bounds(g.transform.position, Vector3.zero); foreach (var r in g.GetComponentsInChildren<Renderer>()) b.Encapsulate(r.bounds);
        cam.transform.position = b.center + new Vector3(0f, 0f, -b.size.magnitude * 1.9f); cam.transform.LookAt(b.center); Foto(ARG + "_frente");
        cam.transform.position = b.center + new Vector3(0.6f, 0.3f, b.size.magnitude * 1.9f); cam.transform.LookAt(b.center); Foto(ARG + "_costas");
        sb.AppendLine($"{ARG}: caixa {b.size.x:0.00} × {b.size.y:0.00} × {b.size.z:0.00} m (com ESCALA do jogo), {g.GetComponentsInChildren<Renderer>(true).Length} renderers");
        Object.DestroyImmediate(g);
      }
      rt.Release();
    } finally { EditorSceneManager.ClosePreviewScene(ps); }
    return sb.ToString();
  }
}
