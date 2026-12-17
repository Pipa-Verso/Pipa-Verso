// 03/11/2026 (Eduardo: "a foto das roupas que criamos ficou com print com fundo — tira o fundo, deixa grande dentro do quadro igual
// as que copiamos do Genies"): refaz as miniaturas da Reelo Wear no padrão Genies — só a peça (sem corpo), fundo transparente,
// 256×256, 3/4 leve, enquadrada até 4 px da borda. Grava em AvatarProprio/ReeloWear/IconesSemFundo/<nome antigo>.png (as fotos
// antigas ficam) e aponta o catálogo e a peça para a nova. Pedido em tools/ue/rs/icones_reelowear.txt: "limite;aplicar" (0 = todas).
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine.SceneManagement;
using System.IO; using System.Linq; using System.Text; using System.Collections.Generic;
public static class Script {
  const int LADO = 256, SUPER = 2, MARGEM = 4;
  const float GIRO = 20f, CIMA = 8f;
  public static string Run() {
    if (EditorApplication.isPlaying) return "ERRO: sair do Play antes (cria assets)";
    var ped = File.ReadAllText("D:/Pipa Verse/Pipa-Verse/tools/ue/rs/icones_reelowear.txt").Trim().Split(';');
    int limite = int.Parse(ped[0]); bool aplicar = ped.Length > 1 && ped[1].Trim() == "1";
    const string PASTA = "Assets/PipaVerse/AvatarProprio/ReeloWear/IconesSemFundo";
    if (!AssetDatabase.IsValidFolder(PASTA)) AssetDatabase.CreateFolder("Assets/PipaVerse/AvatarProprio/ReeloWear", "IconesSemFundo");
    var cat = Resources.Load<PipaVerse.AvatarProprio.CatalogoAvatar>("AvatarProprio/Catalogo");
    var campo = typeof(PipaVerse.AvatarProprio.CatalogoAvatar).GetFields().First(f => f.FieldType == typeof(List<PipaVerse.AvatarProprio.EntradaCatalogo>) || f.FieldType == typeof(PipaVerse.AvatarProprio.EntradaCatalogo[]));
    var entradas = ((System.Collections.IEnumerable)campo.GetValue(cat)).Cast<PipaVerse.AvatarProprio.EntradaCatalogo>()
      .Where(e => e.icone != null && AssetDatabase.GetAssetPath(e.icone).Contains("/ReeloWear/Icones")).ToList();
    if (limite > 0) entradas = entradas.Take(limite).ToList();

    var cena = EditorSceneManager.NewPreviewScene();
    var luzes = new[] { (new Vector3(35, -30, 0), 1.25f, new Color(1f, 0.97f, 0.92f)), (new Vector3(15, 140, 0), 0.55f, new Color(0.85f, 0.9f, 1f)), (new Vector3(-20, 200, 0), 0.7f, Color.white) };
    foreach (var (rot, forca, cor) in luzes) {
      var lg = new GameObject("luz"); var l = lg.AddComponent<Light>(); l.type = LightType.Directional; l.intensity = forca; l.color = cor; l.shadows = LightShadows.None;
      lg.transform.rotation = Quaternion.Euler(rot); SceneManager.MoveGameObjectToScene(lg, cena);
    }
    var cg = new GameObject("cam"); var cam = cg.AddComponent<Camera>(); SceneManager.MoveGameObjectToScene(cg, cena);
    cam.scene = cena; cam.orthographic = true; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0, 0, 0, 0);
    cam.nearClipPlane = 0.01f; cam.farClipPlane = 20f; cam.cameraType = CameraType.Preview;
    var uc = UnityEngine.Rendering.Universal.CameraExtensions.GetUniversalAdditionalCameraData(cam); uc.renderPostProcessing = false; uc.renderShadows = false;
    int N = LADO * SUPER; var rt = new RenderTexture(N, N, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 8 }; cam.targetTexture = rt;

    var sb = new StringBuilder(); int feitas = 0, falhas = 0;
    var olhar = Quaternion.Euler(CIMA, 180f + GIRO, 0f);   // câmera olhando a frente da peça (peças olham para +Z)
    foreach (var e in entradas) {
      var peca = Resources.Load<PipaVerse.AvatarProprio.PecaAvatar>(e.caminho);
      if (peca == null || peca.partes == null || peca.partes.Count == 0) { sb.AppendLine("SEM PEÇA " + e.id); falhas++; continue; }
      var raiz = new GameObject("peca"); SceneManager.MoveGameObjectToScene(raiz, cena);
      var b = new Bounds(); bool tem = false;
      foreach (var p in peca.partes) {
        if (p.malha == null) continue;
        var g = new GameObject(p.malha.name, typeof(MeshFilter), typeof(MeshRenderer)); g.transform.SetParent(raiz.transform, false);
        g.GetComponent<MeshFilter>().sharedMesh = p.malha; var mr = g.GetComponent<MeshRenderer>();
        mr.sharedMaterials = Enumerable.Repeat(p.material, Mathf.Max(1, p.malha.subMeshCount)).ToArray(); mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        if (!tem) { b = p.malha.bounds; tem = true; } else b.Encapsulate(p.malha.bounds);
      }
      if (!tem) { Object.DestroyImmediate(raiz); sb.AppendLine("SEM MALHA " + e.id); falhas++; continue; }
      // enquadra pelos 8 cantos da caixa vistos da câmera, depois aperta pelos pixels (corte exato com MARGEM)
      cg.transform.rotation = olhar; var dir = olhar * Vector3.forward;
      cg.transform.position = b.center - dir * 5f;
      float meio = 0f; foreach (var c in Cantos(b)) { var l = cg.transform.InverseTransformPoint(c); meio = Mathf.Max(meio, Mathf.Abs(l.x), Mathf.Abs(l.y)); }
      cam.orthographicSize = meio * 1.05f; cam.aspect = 1f;
      var img = Render(cam, rt, N);
      var caixa = Caixa(img, N);
      if (caixa.width <= 0) { Object.DestroyImmediate(raiz); sb.AppendLine("VAZIA " + e.id); falhas++; continue; }
      // par de peças pequenas e afastadas (brincos, pulseiras, presilhas): a caixa pega as duas orelhas e cada peça vira um ponto —
      // enquadra só o lado esquerdo do personagem (x > centro), que preenche o quadro como nas miniaturas do Genies
      if (Cheio(img, caixa, N) < 0.04f) {
        var lado = new Bounds(); bool achou = false;
        foreach (var p in peca.partes) { if (p.malha == null) continue; foreach (var v in p.malha.vertices) if (v.x > b.center.x) { if (!achou) { lado = new Bounds(v, Vector3.zero); achou = true; } else lado.Encapsulate(v); } }
        if (achou) {
          cg.transform.position = lado.center - dir * 5f;
          meio = 0f; foreach (var c in Cantos(lado)) { var l = cg.transform.InverseTransformPoint(c); meio = Mathf.Max(meio, Mathf.Abs(l.x), Mathf.Abs(l.y)); }
          cam.orthographicSize = Mathf.Max(meio, 0.01f) * 1.05f;
          Object.DestroyImmediate(img); img = Render(cam, rt, N); caixa = Caixa(img, N);
          sb.AppendLine("um lado só: " + e.id);
        }
      }
      // segundo quadro: centra e amplia a caixa visível para ocupar o quadro até a margem
      float px = cam.orthographicSize * 2f / N;
      var centroPx = caixa.center - new Vector2(N / 2f, N / 2f);
      cg.transform.position += cg.transform.right * centroPx.x * px + cg.transform.up * centroPx.y * px;
      float maior = Mathf.Max(caixa.width, caixa.height) * px;
      cam.orthographicSize = maior / 2f * N / (N - 2f * MARGEM * SUPER);
      Object.DestroyImmediate(img);
      img = Render(cam, rt, N);
      var final = Reduzir(img, N, LADO); Object.DestroyImmediate(img);
      var nome = Path.GetFileNameWithoutExtension(AssetDatabase.GetAssetPath(e.icone));
      var arq = PASTA + "/" + nome + ".png";
      File.WriteAllBytes(arq, final.EncodeToPNG()); Object.DestroyImmediate(final);
      Object.DestroyImmediate(raiz);
      AssetDatabase.ImportAsset(arq);
      var ti = (TextureImporter)AssetImporter.GetAtPath(arq);
      ti.textureType = TextureImporterType.Default; ti.alphaIsTransparency = true; ti.alphaSource = TextureImporterAlphaSource.FromInput;
      ti.mipmapEnabled = false; ti.wrapMode = TextureWrapMode.Clamp; ti.maxTextureSize = LADO; ti.textureCompression = TextureImporterCompression.CompressedHQ; ti.sRGBTexture = true;
      ti.SaveAndReimport();
      if (aplicar) { var nova = AssetDatabase.LoadAssetAtPath<Texture2D>(arq); e.icone = nova; peca.icone = nova; EditorUtility.SetDirty(peca); }
      feitas++;
    }
    if (aplicar) { EditorUtility.SetDirty(cat); AssetDatabase.SaveAssets(); }
    cam.targetTexture = null; Object.DestroyImmediate(rt); EditorSceneManager.ClosePreviewScene(cena);
    return $"{feitas} miniaturas novas ({falhas} sem peça/malha), aplicado no catálogo: {aplicar}\n" + sb;
  }
  static IEnumerable<Vector3> Cantos(Bounds b) { for (int i = 0; i < 8; i++) yield return b.center + Vector3.Scale(b.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1)); }
  static Texture2D Render(Camera cam, RenderTexture rt, int n) {
    cam.Render(); var ant = RenderTexture.active; RenderTexture.active = rt;
    var t = new Texture2D(n, n, TextureFormat.RGBA32, false); t.ReadPixels(new Rect(0, 0, n, n), 0, 0); t.Apply(); RenderTexture.active = ant; return t;
  }
  static Rect Caixa(Texture2D t, int n) {
    var px = t.GetPixels32(); int x0 = n, y0 = n, x1 = -1, y1 = -1;
    for (int y = 0; y < n; y++) for (int x = 0; x < n; x++) if (px[y * n + x].a > 8) { if (x < x0) x0 = x; if (x > x1) x1 = x; if (y < y0) y0 = y; if (y > y1) y1 = y; }
    return x1 < 0 ? new Rect(0, 0, 0, 0) : new Rect(x0, y0, x1 - x0 + 1, y1 - y0 + 1);
  }
  static float Cheio(Texture2D t, Rect r, int n) {
    var px = t.GetPixels32(); int c = 0;
    for (int y = (int)r.yMin; y < (int)r.yMax; y++) for (int x = (int)r.xMin; x < (int)r.xMax; x++) if (px[y * n + x].a > 8) c++;
    float m = Mathf.Max(r.width, r.height); return c / Mathf.Max(1f, m * m);   // ocupação no quadro QUADRADO final
  }
  static Texture2D Reduzir(Texture2D t, int n, int lado) {
    var rt = RenderTexture.GetTemporary(lado, lado, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB); rt.filterMode = FilterMode.Bilinear;
    t.filterMode = FilterMode.Bilinear; Graphics.Blit(t, rt); var ant = RenderTexture.active; RenderTexture.active = rt;
    var o = new Texture2D(lado, lado, TextureFormat.RGBA32, false); o.ReadPixels(new Rect(0, 0, lado, lado), 0, 0); o.Apply(); RenderTexture.active = ant; RenderTexture.ReleaseTemporary(rt); return o;
  }
}
