// Comparação ANIMADA no editor (fora do Play): referência = cópia fiel do Genies ao vivo (AvataresOffline/Jogador, Avatar do
// Genies) x avatar montado pelo catálogo próprio, com os MESMOS quadros dos clipes do jogo. Renderiza de frente e de lado e
// mede a espessura do antebraço/braço (largura da malha perpendicular ao osso). Saída: tools/ue/comparar_animado_perto.png + .txt
using UnityEngine; using UnityEditor; using System.Linq; using System.Text; using System.Collections.Generic; using PipaVerse.AvatarProprio;
public static class Script {
  const int L = 420, A = 620;
  static readonly (string clipe, float t)[] Quadros = { ("correr", 0.4f), ("segurar_alto", 0.5f), ("puxar_linha", 0.5f) };
  public static string Run() {
    if (EditorApplication.isPlaying) return "RECUSADO: fora do Play";
    var cena = UnityEngine.SceneManagement.SceneManager.GetActiveScene(); bool suja = cena.isDirty;
    var sb = new StringBuilder();
    var refPf = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/PipaVerse/AvataresOffline/Jogador/Genies_Jogador.prefab");
    var est = PlayerPrefs.GetString("pipaverse.demo", ""); string ficha = "";
    try { var o = Newtonsoft.Json.Linq.JObject.Parse(est); ficha = (string)o["avatarGenies"] ?? ""; } catch { }
    var clipes = Resources.LoadAll<AnimationClip>("AnimacoesJogadorGenies").ToDictionary(c => c.name, c => c);
    var pr = new PreviewRenderUtility(); var imgs = new List<Texture2D>();
    try {
      pr.camera.fieldOfView = 30f; pr.camera.nearClipPlane = 0.05f; pr.camera.farClipPlane = 30f;
      pr.lights[0].intensity = 1.2f; pr.lights[0].transform.rotation = Quaternion.Euler(30f, 160f, 0f); pr.lights[1].intensity = 0.6f; pr.ambientColor = new Color(0.5f, 0.5f, 0.5f);
      var gRef = Object.Instantiate(refPf); var gNos = MontadorAvatar.Montar(ficha, "Nosso");
      foreach (var g in new[] { gRef, gNos }) { g.transform.position = Vector3.zero; g.transform.rotation = Quaternion.identity; }
      sb.Append($"ficha do jogador: {(ficha.Length > 0 ? "save" : "padrão")}\n");
      foreach (var (nome, t) in Quadros) {
        if (!clipes.TryGetValue(nome, out var c)) continue;
        foreach (var (g, rot) in new[] { (gNos, "nosso") }) {
          var an = g.GetComponentInChildren<Animator>();
          c.SampleAnimation(an.gameObject, c.length * t);
          var baked = Assar(g); pr.AddSingleGO(baked);
          var b = Limites(baked);
          foreach (var lado in new[] { 0f, 60f, 300f, 180f }) {
            var an2 = g.GetComponentInChildren<Animator>(); var peito = an2.GetBoneTransform(HumanBodyBones.UpperChest) ?? an2.GetBoneTransform(HumanBodyBones.Chest);
            var rotC = Quaternion.Euler(5f, 180f + lado, 0f); float dist = 1.15f;
            pr.camera.transform.position = peito.position + Vector3.up * 0.08f - rotC * Vector3.forward * dist; pr.camera.transform.rotation = rotC;
            imgs.Add(Render(pr));
          }
          sb.Append($"{nome} {rot}: {Espessuras(g)}\n");
          Object.DestroyImmediate(baked);
        }
      }
      Object.DestroyImmediate(gRef); Object.DestroyImmediate(gNos);
    } finally { pr.Cleanup(); }
    // folha: cada linha = um quadro: Genies frente, Genies lado, nosso frente, nosso lado
    int col = 4, lin = imgs.Count / col; var f = new Texture2D(col * L, lin * A, TextureFormat.RGB24, false);
    for (int i = 0; i < imgs.Count; i++) { int x0 = (i % col) * L, y0 = (lin - 1 - i / col) * A; f.SetPixels(x0, y0, L, A, imgs[i].GetPixels()); Object.DestroyImmediate(imgs[i]); }
    f.Apply(); System.IO.File.WriteAllBytes("D:/Pipa Verse/Pipa-Verse/tools/ue/comparar_animado_perto.png", f.EncodeToPNG());
    System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/ue/comparar_animado_perto.txt", sb.ToString());
    if (!suja && cena.isDirty) UnityEditor.SceneManagement.EditorSceneManager.OpenScene(cena.path, UnityEditor.SceneManagement.OpenSceneMode.Single);
    return sb.ToString();
  }
  // malha deformada congelada (MeshRenderers), para o palco de pré-visualização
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
  // espessura média do antebraço e braço esquerdos: vértices perto do segmento do osso, distância perpendicular ao eixo
  static string Espessuras(GameObject g) {
    var an = g.GetComponentInChildren<Animator>(); var s = "";
    foreach (var (a, b, n) in new[] { (HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm, "braçoE"), (HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftHand, "antebraçoE"), (HumanBodyBones.RightLowerArm, HumanBodyBones.RightHand, "antebraçoD"), (HumanBodyBones.LeftUpperLeg, HumanBodyBones.LeftLowerLeg, "coxaE") }) {
      var pa = an.GetBoneTransform(a).position; var pb = an.GetBoneTransform(b).position; var eixo = (pb - pa); float len = eixo.magnitude; eixo /= len;
      var ds = new List<float>();
      foreach (var sm in g.GetComponentsInChildren<SkinnedMeshRenderer>()) {
        if (!sm.enabled || !sm.sharedMesh) continue; var m = new Mesh(); sm.BakeMesh(m, true); var mt = sm.transform.localToWorldMatrix;
        foreach (var v0 in m.vertices) { var v = mt.MultiplyPoint3x4(v0); float k = Vector3.Dot(v - pa, eixo); if (k < len * 0.3f || k > len * 0.7f) continue; float d = (v - pa - eixo * k).magnitude; if (d < 0.12f) ds.Add(d); }
        Object.DestroyImmediate(m);
      }
      ds.Sort(); float mediana = ds.Count > 0 ? ds[ds.Count / 2] : -1; float p10 = ds.Count > 0 ? ds[ds.Count / 10] : -1;
      s += $"{n} raio mediano {mediana * 100:F1} cm (p10 {p10 * 100:F1}) ";
    }
    return s;
  }
}
