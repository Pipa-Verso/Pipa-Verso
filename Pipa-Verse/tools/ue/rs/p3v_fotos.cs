// 11/11/2026 (agente 1B-pipas-remover): prova em MODO DE EDIÇÃO de que a pipa padrão do jogo virou a raia de 3 varetas.
// 1) grade das skins da Reelo Pipas pelo caminho da loja (Pipa.ConstruirMalha vitrine, como JogoCenasLoja/VitrinePrevia), numa
//    cena de prévia; 2) pipas de cenário (PipaDecorativa) montadas como no Awake, NA CENA (objetos HideAndDontSave, apagados no
//    fim), fotografadas por uma câmera temporária de edição (fora do Play). A cena não é salva nem alterada.
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.IO; using System.Linq; using System.Text; using System.Collections.Generic;
public static class Script {
  const string SAI = "D:/Pipa Verse/Pipa-Verse/tools/pipas_3varetas/1B/fotos";
  static RenderTexture rt;
  static void Foto(Camera cam, string nome, StringBuilder sb) {
    cam.targetTexture = rt; cam.Render(); cam.targetTexture = null;
    var prev = RenderTexture.active; RenderTexture.active = rt;
    var t = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0); t.Apply();
    RenderTexture.active = prev; File.WriteAllBytes($"{SAI}/{nome}.png", t.EncodeToPNG()); Object.DestroyImmediate(t); sb.AppendLine($"{SAI}/{nome}.png");
  }
  public static string Run() {
    if (EditorApplication.isPlaying) return "ERRO: em Play";
    Directory.CreateDirectory(SAI); var sb = new StringBuilder();
    rt = new RenderTexture(1600, 1000, 24, RenderTextureFormat.ARGB32) { antiAliasing = 8 }; rt.Create();
    // ---------------- 1) skins da loja numa cena de prévia
    var ps = EditorSceneManager.NewPreviewScene();
    try {
      foreach (var (rx, it) in new[] { (35f, 1.5f), (10f, 0.7f) }) {
        var luz = new GameObject("sol"); EditorSceneManager.MoveGameObjectToScene(luz, ps);
        var l = luz.AddComponent<Light>(); l.type = LightType.Directional; l.intensity = it; luz.transform.rotation = Quaternion.Euler(rx, rx > 20 ? -25f : 20f, 0f);
      }
      var camGo = new GameObject("cam"); EditorSceneManager.MoveGameObjectToScene(camGo, ps);
      var cam = camGo.AddComponent<Camera>(); cam.scene = ps; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.62f, 0.74f, 0.88f);
      cam.fieldOfView = 30f; cam.nearClipPlane = 0.05f; cam.farClipPlane = 200f;
      var skins = PipaVerse.Demo.Catalogo.Itens.Where(i => i.tipo == "skin" && string.IsNullOrEmpty(i.modeloRef)).ToList();
      sb.AppendLine($"skins tingidas da loja: {skins.Count}");
      int col = 6;
      for (int k = 0; k < skins.Count; k++) {
        var it = skins[k];
        var g = PipaVerse.Pipa.ConstruirMalha(it.cor, baixo: it.CorBaixo, material: it.material, vitrine: true);
        EditorSceneManager.MoveGameObjectToScene(g, ps);
        g.transform.position = new Vector3((k % col - (col - 1) * 0.5f) * 1.6f, -(k / col) * 1.7f, 0f);
        g.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
      }
      int lin = (skins.Count + col - 1) / col;
      cam.transform.position = new Vector3(0f, -(lin - 1) * 0.85f + 0.1f, 15f + lin * 1.5f); cam.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
      Foto(cam, "loja_skins_raia", sb);
      // de perto: a pipa padrão (branca) e a grossa, frente e costas (varetas)
      foreach (var r in ps.GetRootGameObjects()) if (r.name == "Corpo") Object.DestroyImmediate(r);
      var a = PipaVerse.Pipa.ConstruirMalha(Color.white); EditorSceneManager.MoveGameObjectToScene(a, ps); a.transform.position = new Vector3(-0.8f, 0, 0); a.transform.rotation = Quaternion.Euler(0, 180, 0);
      var b = PipaVerse.Pipa.ConstruirMalha(new Color(0.95f, 0.3f, 0.25f)); EditorSceneManager.MoveGameObjectToScene(b, ps); b.transform.position = new Vector3(0.8f, 0, 0); b.transform.rotation = Quaternion.Euler(0, 0, 0);
      cam.transform.position = new Vector3(0f, 0.1f, 5.6f); cam.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
      Foto(cam, "pipa_padrao_frente_e_costas", sb);
      foreach (var mf in a.GetComponentsInChildren<MeshFilter>()) { }
      sb.AppendLine("pipa padrão: " + string.Join(",", a.GetComponentsInChildren<MeshFilter>(true).Where(m => m.sharedMesh != null).Select(m => m.sharedMesh.name).Distinct().Take(6)));
    } finally { EditorSceneManager.ClosePreviewScene(ps); }
    // ---------------- 2) pipas de cenário (montadas como no Awake), na cena aberta, sem salvar
    var feitos = new List<GameObject>();
    var cg = new GameObject("p3v_cam") { hideFlags = HideFlags.HideAndDontSave }; feitos.Add(cg);
    var c = cg.AddComponent<Camera>(); c.fieldOfView = 50f; c.nearClipPlane = 0.02f; c.farClipPlane = 60f;
    try {
      var decs = Object.FindObjectsByType<PipaVerse.PipaDecorativa>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
      foreach (var d in decs) {
        if (d.tipo != PipaVerse.PipaDecorativa.Tipo.Pipa) continue;
        var g = PipaVerse.PipaRealista.Construir(d.cima, d.baixo, d.comRabiola, d.coresRabiola, d.escalaRabiola, material: d.material);
        g.hideFlags = HideFlags.HideAndDontSave;
        g.transform.SetParent(d.transform, false);
        g.transform.localScale = Vector3.one * d.altura; g.transform.localPosition = new Vector3(0f, -0.05f * d.altura, 0f);
        foreach (var x in g.GetComponentsInChildren<Transform>(true)) { x.gameObject.layer = d.gameObject.layer; x.gameObject.hideFlags = HideFlags.HideAndDontSave; }
        feitos.Add(g);
      }
      sb.AppendLine($"pipas de cenário montadas: {feitos.Count - 1}");
      foreach (var (nome, dist, alto) in new[] { ("PipaRealista_Pipa_Oeste_3", 3.2f, 0.3f), ("PipaRealista_Painel_1_2", 1.7f, 0.1f), ("PipaRealista_Logo_fundo", 3.0f, 0.2f),
                                                  ("PipaRealista_Placa_icone", 3.5f, 0.0f), ("PipaRealista_OF_pipa_parede_1", 1.6f, 0.1f), ("PipaRealista_Teto_0", 2.2f, -0.6f),
                                                  ("PipaRealista_Expositor_1", 1.8f, 0.2f) }) {
        var d = decs.FirstOrDefault(x => x.name == nome); if (d == null) { sb.AppendLine("não achei " + nome); continue; }
        var t = d.transform; var alvo = t.position;
        c.transform.position = alvo + t.forward * dist + Vector3.up * alto + t.right * 0.25f * dist;
        c.transform.LookAt(alvo);
        Foto(c, "cenario_" + nome.Replace("PipaRealista_", ""), sb);
        // perfil: folga atrás (parede)
        c.transform.position = alvo + t.right * dist * 0.6f + t.forward * 0.15f; c.transform.LookAt(alvo);
        Foto(c, "cenario_" + nome.Replace("PipaRealista_", "") + "_perfil", sb);
      }
    } finally { foreach (var o in feitos) if (o != null) Object.DestroyImmediate(o); rt.Release(); }
    return sb.ToString();
  }
}
