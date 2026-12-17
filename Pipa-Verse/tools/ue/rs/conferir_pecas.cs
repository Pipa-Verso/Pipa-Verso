// 14/10/2026 — Conferência de TODAS as peças do catálogo próprio, montadas pelo MontadorAvatar (igual ao jogo), feminino e
// masculino, numa pose do jogo (clipe "idle" e "correr"). Mede:
//   - vértice da peça longe do corpo (malha esticada, osso órfão): distância à caixa do corpo base > 25 cm
//   - osso nulo no SkinnedMeshRenderer da peça
// e gera folhas de imagens (cabeça de perto para cabelos/barbas/chapéus; corpo inteiro para roupas) para conferir a olho.
// Rodar FORA do Play. Saída: tools/ue/conferir_pecas.txt e tools/ue/conferir_pecas_<categoria>.png
using UnityEngine; using UnityEditor; using System.Linq; using System.Text; using System.Collections.Generic; using PipaVerse.AvatarProprio;
public static class Script {
  const int L = 220, A = 260, COL = 8;
  const string Saida = "D:/Pipa Verse/Pipa-Verse/tools/ue/";
  public static string Run() {
    if (EditorApplication.isPlaying) return "RECUSADO: fora do Play";
    var cena = UnityEngine.SceneManagement.SceneManager.GetActiveScene(); bool suja = cena.isDirty;
    var cat = CatalogoAvatar.Instancia;
    var clipes = Resources.LoadAll<AnimationClip>("AnimacoesJogadorGenies").ToDictionary(c => c.name, c => c);
    clipes.TryGetValue("idle", out var idle); clipes.TryGetValue("correr", out var correr);
    var sb = new StringBuilder(); int ruins = 0;
    var arqModo = Saida + "conferir_pecas_modo.txt";
    var filtro = System.IO.File.Exists(arqModo) ? System.IO.File.ReadAllText(arqModo).Trim() : "";
    var grupos = cat.entradas.Where(e => e.tipo != TipoPeca.Base && e.noCatalogo && (filtro == "" || filtro.Split(',').Contains(e.categoria))).GroupBy(e => e.categoria).ToList();
    var pr = new PreviewRenderUtility();
    try {
      pr.camera.fieldOfView = 24f; pr.camera.nearClipPlane = 0.02f; pr.camera.farClipPlane = 20f;
      pr.lights[0].intensity = 1.2f; pr.lights[0].transform.rotation = Quaternion.Euler(30f, 160f, 0f); pr.lights[1].intensity = 0.6f; pr.ambientColor = new Color(0.55f, 0.55f, 0.55f);
      foreach (var g in grupos) {
        bool cabeca = g.Key == "Hair" || g.Key == "FacialHair" || g.Key == "Hat" || g.Key == "Glasses" || g.Key == "Earrings" || g.Key == "Mask";
        var imgs = new List<(Texture2D img, string nome)>();
        foreach (var e in g) {
          foreach (var masc in new[] { false, true }) {
            var pecas = new List<string> { MontadorAvatar.IdBaseFeminina, MontadorAvatar.IdOlhos }; if (masc) pecas.Add(MontadorAvatar.IdMasculino); pecas.Add(e.id);
            var json = MontadorAvatar.Escrever(pecas, new Dictionary<string, Color>(), new Dictionary<string, float>(), masc ? "Male" : "Female", "");
            var faltando = new List<string>();
            var go = MontadorAvatar.Montar(json, "Conferir");
            try {
              go.transform.position = Vector3.zero; go.transform.rotation = Quaternion.identity;
              var an = go.GetComponentInChildren<Animator>();
              foreach (var (clipe, t) in new[] { (idle, 0.3f), (correr, 0.4f) }) {
                if (clipe == null) continue;
                clipe.SampleAnimation(an.gameObject, clipe.length * t);
                // caixa do corpo base x vértices da peça
                var rs = go.GetComponentsInChildren<SkinnedMeshRenderer>().Where(r => r.sharedMesh).ToList();
                var corpo = rs.Where(r => r.name.StartsWith("AvatarBase_")).ToList();
                var peca = rs.Where(r => !r.name.StartsWith("AvatarBase_")).ToList();
                var caixa = new Bounds(); bool ini = false;
                foreach (var r in corpo) { var m = new Mesh(); r.BakeMesh(m, true); foreach (var v in m.vertices) { var w = r.transform.TransformPoint(v); if (!ini) { caixa = new Bounds(w, Vector3.zero); ini = true; } else caixa.Encapsulate(w); } Object.DestroyImmediate(m); }
                float pior = 0; int nulos = 0; int semTex = peca.Count(r => r.sharedMaterial && r.sharedMaterial.GetTexturePropertyNames().All(n => r.sharedMaterial.GetTexture(n) == null || r.sharedMaterial.GetTexture(n).name.Contains("transparente")));
                foreach (var r in peca) {
                  nulos += r.bones.Count(b => b == null);
                  var m = new Mesh(); r.BakeMesh(m, true);
                  foreach (var v in m.vertices) { var w = r.transform.TransformPoint(v); pior = Mathf.Max(pior, Mathf.Sqrt(caixa.SqrDistance(w))); }
                  Object.DestroyImmediate(m);
                }
                if (pior > 0.25f || nulos > 0 || semTex > 0) { ruins++; sb.Append($"RUIM {e.categoria} {e.id} '{e.nome}' {(masc ? "masc" : "fem")} {clipe.name}: vértice a {pior * 100:F0} cm fora do corpo, {nulos} ossos nulos, {semTex} partes sem textura\n"); }
              }
              // imagem (pose idle)
              if (idle) idle.SampleAnimation(an.gameObject, idle.length * 0.3f);
              var assado = Assar(go); pr.AddSingleGO(assado);
              var b = Limites(assado);
              var cabecaT = an.GetBoneTransform(HumanBodyBones.Head);
              Vector3 centro = cabeca && cabecaT ? cabecaT.position + Vector3.up * 0.05f : b.center; float alt = cabeca ? 0.42f : b.extents.y * 2.1f;
              var rot = Quaternion.Euler(5f, 180f + (masc ? 35f : 0f), 0f);
              float dist = alt * 0.5f / Mathf.Tan(12f * Mathf.Deg2Rad);
              pr.camera.transform.position = centro - rot * Vector3.forward * dist; pr.camera.transform.rotation = rot;
              imgs.Add((Render(pr), (masc ? "M " : "F ") + e.nome));
              Object.DestroyImmediate(assado);
            } finally { Object.DestroyImmediate(go); }
          }
        }
        // folha
        int lin = (imgs.Count + COL - 1) / COL; var f = new Texture2D(COL * L, lin * A, TextureFormat.RGB24, false);
        var fundo = Enumerable.Repeat(new Color(0.3f, 0.3f, 0.3f), f.width * f.height).ToArray(); f.SetPixels(fundo);
        for (int i = 0; i < imgs.Count; i++) { int x0 = (i % COL) * L, y0 = (lin - 1 - i / COL) * A; f.SetPixels(x0, y0, L, A, imgs[i].img.GetPixels()); Object.DestroyImmediate(imgs[i].img); }
        f.Apply(); System.IO.File.WriteAllBytes(Saida + "conferir_pecas_" + g.Key + ".png", f.EncodeToPNG()); Object.DestroyImmediate(f);
        System.IO.File.WriteAllText(Saida + "conferir_pecas_" + g.Key + ".txt", string.Join("\n", imgs.Select((x, i) => i + ": " + x.nome)));
        sb.Append($"{g.Key}: {g.Count()} peças conferidas\n");
      }
    } finally { pr.Cleanup(); }
    sb.Insert(0, $"peças com problema: {ruins}\n");
    System.IO.File.WriteAllText(Saida + "conferir_pecas.txt", sb.ToString());
    if (!suja && cena.isDirty) UnityEditor.SceneManagement.EditorSceneManager.OpenScene(cena.path, UnityEditor.SceneManagement.OpenSceneMode.Single);
    return $"peças com problema: {ruins}";
  }
  static GameObject Assar(GameObject g) {
    var r = new GameObject("assado");
    foreach (var s in g.GetComponentsInChildren<SkinnedMeshRenderer>()) {
      if (!s.enabled || !s.sharedMesh) continue;
      var m = new Mesh(); s.BakeMesh(m, true);
      var o = new GameObject(s.name); o.transform.SetParent(r.transform, false); o.transform.SetPositionAndRotation(s.transform.position, s.transform.rotation);
      o.AddComponent<MeshFilter>().sharedMesh = m; o.AddComponent<MeshRenderer>().sharedMaterials = s.sharedMaterials;
    }
    return r;
  }
  static Bounds Limites(GameObject g) { var rs = g.GetComponentsInChildren<Renderer>(); var b = rs[0].bounds; foreach (var x in rs) b.Encapsulate(x.bounds); return b; }
  static Texture2D Render(PreviewRenderUtility pr) {
    pr.BeginStaticPreview(new Rect(0, 0, L, A)); pr.camera.clearFlags = CameraClearFlags.SolidColor; pr.camera.backgroundColor = new Color(0.85f, 0.85f, 0.85f);
    pr.Render(true, true); var t = pr.EndStaticPreview();
    var r = new Texture2D(L, A, TextureFormat.RGB24, false); var c = new Color[L * A];
    for (int y = 0; y < A; y++) for (int x = 0; x < L; x++) c[y * L + x] = t.GetPixelBilinear((x + .5f) / L, (y + .5f) / A);
    r.SetPixels(c); r.Apply(); Object.DestroyImmediate(t); return r;
  }
}
