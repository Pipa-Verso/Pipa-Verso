// 14/10: variante — só os ícones das roupas próprias antigas (Jogo.roupasGenies). Base: catalogo_icones.cs (13/10/2026): o Genies baixava as miniaturas da internet. Aqui cada peça é montada sozinha (corpo
// escondido) num palco de pré-visualização do EDITOR (fora do Play), enquadrada pelo tipo, e renderizada sobre preto e sobre
// branco para tirar a transparência exata. Saída: Assets/PipaVerse/AvatarProprio/Icones/proprio_<peça>.asset (128 px).
using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic; using PipaVerse.AvatarProprio;
public static class Script {
  const int Lado = 256, Final = 128;
  public static string Run() {
    if (EditorApplication.isPlaying) return "RECUSADO: rodar fora do Play";
    var cat = AssetDatabase.LoadAssetAtPath<CatalogoAvatar>("Assets/PipaVerse/Resources/AvatarProprio/Catalogo.asset");
    const string pasta = "Assets/PipaVerse/AvatarProprio/Icones";
    var cena = UnityEngine.SceneManagement.SceneManager.GetActiveScene(); bool sujaAntes = cena.isDirty;
    var pr = new PreviewRenderUtility();
    int feitos = 0, falhas = 0;
    try {
      pr.camera.fieldOfView = 24f; pr.camera.nearClipPlane = 0.01f; pr.camera.farClipPlane = 20f;
      pr.lights[0].intensity = 1.25f; pr.lights[0].transform.rotation = Quaternion.Euler(35f, 150f, 0f);
      pr.lights[1].intensity = 0.7f; pr.lights[1].transform.rotation = Quaternion.Euler(340f, 210f, 0f);
      pr.ambientColor = new Color(0.45f, 0.45f, 0.45f);
      var so = System.IO.File.Exists("D:/Pipa Verse/Pipa-Verse/tools/ue/icones_so.txt") ? System.IO.File.ReadAllText("D:/Pipa Verse/Pipa-Verse/tools/ue/icones_so.txt").Trim() : null;
      // 14/10: ícones das roupas PRÓPRIAS antigas (Jogo.roupasGenies), vestidas no avatar montado do mesmo jeito que o jogo
      var jogo = Object.FindFirstObjectByType<PipaVerse.Jogo>(FindObjectsInactive.Include);
      var pastaLocal = "Assets/PipaVerse/Resources/AvatarProprio/IconesLocais";
      if (!AssetDatabase.IsValidFolder(pastaLocal)) AssetDatabase.CreateFolder("Assets/PipaVerse/Resources/AvatarProprio", "IconesLocais");
      foreach (var roupa in jogo != null ? jogo.roupasGenies : new PipaVerse.Demo.RoupaGeniesDef[0]) {
        if (roupa == null || roupa.modelo == null) continue;
        GameObject av = null;
        try {
          av = MontadorAvatar.Montar(MontadorAvatar.Escrever(new List<string> { MontadorAvatar.IdBaseFeminina, MontadorAvatar.IdOlhos }, new Dictionary<string, Color>(), new Dictionary<string, float>(), "Female", ""), "IconeLocal");
          var vestida = PipaVerse.Demo.RoupasGenies.Vestir(av.transform, roupa.modelo, 0);
          if (vestida == null) { falhas++; Debug.LogWarning("ícone local " + roupa.id + ": não vestiu"); continue; }
          var dela = vestida.GetComponentsInChildren<Renderer>(true).ToList();
          foreach (var r in av.GetComponentsInChildren<Renderer>(true)) if (!dela.Contains(r)) r.enabled = false;
          foreach (var r in dela.OfType<SkinnedMeshRenderer>()) r.updateWhenOffscreen = true;
          pr.AddSingleGO(av);
          var b = dela[0].bounds; foreach (var r in dela) b.Encapsulate(r.bounds);
          float raio = Mathf.Max(b.extents.x, b.extents.y, b.extents.z * 0.6f) * 1.18f;
          float dist = raio / Mathf.Tan(pr.camera.fieldOfView * 0.5f * Mathf.Deg2Rad);
          var olhar = Quaternion.Euler(8f, 200f, 0f);
          pr.camera.transform.position = b.center - olhar * Vector3.forward * dist;
          pr.camera.transform.rotation = olhar;
          var preto = Render(pr, Color.black); var branco = Render(pr, Color.white);
          var px = new Color[Lado * Lado]; var pp = preto.GetPixels(); var pb = branco.GetPixels();
          for (int i = 0; i < px.Length; i++) {
            float a = Mathf.Clamp01(1f - ((pb[i].r - pp[i].r) + (pb[i].g - pp[i].g) + (pb[i].b - pp[i].b)) / 3f);
            px[i] = a > 0.004f ? new Color(pp[i].r / a, pp[i].g / a, pp[i].b / a, a) : new Color(0, 0, 0, 0);
          }
          Object.DestroyImmediate(preto); Object.DestroyImmediate(branco);
          var grande = new Texture2D(Lado, Lado, TextureFormat.RGBA32, false); grande.SetPixels(px); grande.Apply();
          var ico = new Texture2D(Final, Final, TextureFormat.RGBA32, false) { name = roupa.id, wrapMode = TextureWrapMode.Clamp };
          var fp = new Color[Final * Final];
          for (int y = 0; y < Final; y++) for (int x = 0; x < Final; x++) fp[y * Final + x] = grande.GetPixelBilinear((x + 0.5f) / Final, (y + 0.5f) / Final);
          ico.SetPixels(fp); ico.Apply(); Object.DestroyImmediate(grande);
          var caminho = pastaLocal + "/" + roupa.id + ".asset";
          var velho = AssetDatabase.LoadAssetAtPath<Texture2D>(caminho);
          if (velho) EditorUtility.CopySerialized(ico, velho); else AssetDatabase.CreateAsset(ico, caminho);
          feitos++;
        } catch (System.Exception ex) { falhas++; Debug.LogWarning("ícone local " + roupa.id + ": " + ex.Message); }
        finally { if (av) Object.DestroyImmediate(av); }
      }
    } finally { pr.Cleanup(); }
    AssetDatabase.SaveAssets();
    // os avatares temporários marcaram a cena como modificada: recarrega do disco (nada foi alterado nela de verdade)
    if (!sujaAntes && cena.isDirty) UnityEditor.SceneManagement.EditorSceneManager.OpenScene(cena.path, UnityEditor.SceneManagement.OpenSceneMode.Single);
    return $"{feitos} ícones, {falhas} falhas; cena suja antes={sujaAntes}";
  }
  static Texture2D Render(PreviewRenderUtility pr, Color fundo) {
    pr.BeginStaticPreview(new Rect(0, 0, Lado, Lado));
    pr.camera.clearFlags = CameraClearFlags.SolidColor; pr.camera.backgroundColor = fundo;
    pr.Render(true, true);
    var t = pr.EndStaticPreview();
    var r = new Texture2D(t.width, t.height, TextureFormat.RGBA32, false); r.SetPixels(t.GetPixels()); r.Apply();
    Object.DestroyImmediate(t);
    if (r.width != Lado) { var s = new Texture2D(Lado, Lado, TextureFormat.RGBA32, false); var c = new Color[Lado * Lado]; for (int y = 0; y < Lado; y++) for (int x = 0; x < Lado; x++) c[y * Lado + x] = r.GetPixelBilinear((x + 0.5f) / Lado, (y + 0.5f) / Lado); s.SetPixels(c); s.Apply(); Object.DestroyImmediate(r); r = s; }
    return r;
  }
}
