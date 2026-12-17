// 20/10/2026 (LEI do Eduardo: otimizar antes de compilar; o build de 17 GB estourou os 8 GB de vídeo e travou até no menu).
// O glTFast importa as texturas embutidas nos .glb SEM compressão (RGBA32 + mips = 5,3 MB por 1024², 21 MB por 2048²): os prédios
// do Centro sozinhos davam 10,8 GB. Generaliza o glb_comprimir.cs de 07/10 para TODO .glb usado na cena:
//  - cada textura vira um PNG em Assets/PipaVerse/TexturasGlb/<hash do conteúdo>.png (a MESMA textura embutida em vários .glb
//    — os 45 prédios "Reais" repetem reboco/pedra/concreto/metal — vira UM arquivo só), com lado máximo MAX (1024; 2048 nos especiais),
//    importado com compressão de placa de vídeo (DXT1 sem transparência / DXT5 com), mips e streaming de mip;
//  - cada material do .glb ganha uma cópia "_compr" apontando para as texturas novas;
//  - os renderers da cena aberta e dos prefabs de Assets/PipaVerse trocam o material velho pelo novo.
// O .glb fica intocado (desfazer = religar os materiais do .glb). Rodar de novo só faz o que faltar (o material já trocado não é
// mais do .glb). ARG: "lista" = só conta; "A-B" = processa os .glb de índice A até B-1 (em lotes, para não estourar o tempo).
using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic; using System.IO;
public static class Script {
  const string ARG = "@ARG@";
  static readonly Dictionary<string, int> Especiais = new Dictionary<string, int> { { "EstatuaDigo.glb", 2048 }, { "digo_novo.glb", 2048 } };
  const int MAX = 1024;

  static List<string> GlbsDaCena(out Dictionary<string, int> usos) {
    usos = new Dictionary<string, int>();
    foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
      foreach (var m in r.sharedMaterials) {
        if (m == null) continue; var p = AssetDatabase.GetAssetPath(m);
        if (!p.EndsWith(".glb", System.StringComparison.OrdinalIgnoreCase)) continue;
        usos.TryGetValue(p, out var n); usos[p] = n + 1; }
    return usos.Keys.OrderBy(k => k).ToList();
  }

  public static string Run() {
    if (EditorApplication.isPlaying) return "ERRO: em Play";
    var glbs = GlbsDaCena(out var usos);
    if (ARG == "lista") return $"{glbs.Count} .glb com material na cena: " + string.Join(" | ", glbs.Select(g => Path.GetFileName(g) + "×" + usos[g]));
    var ab = ARG.Split('-'); int a = int.Parse(ab[0]), b = Mathf.Min(glbs.Count, int.Parse(ab[1]));
    var troca = new Dictionary<Material, Material>(); var log = new List<string>(); long antes = 0, depois = 0;
    var pngs = new List<(string arq, bool srgb, int max, TextureWrapMode wrap, bool alfa)>();
    const string COMUM = "Assets/PipaVerse/TexturasGlb"; if (!AssetDatabase.IsValidFolder(COMUM)) AssetDatabase.CreateFolder("Assets/PipaVerse", "TexturasGlb");
    var feitos = new HashSet<string>(); int repetidas = 0;
    var porGlb = new List<(string glb, string pasta, Dictionary<Texture, string> nova)>();
    // 1) PNGs reduzidos (sem importar ainda)
    for (int gi = a; gi < b; gi++) {
      var glb = glbs[gi]; int max = Especiais.TryGetValue(Path.GetFileName(glb), out var e) ? e : MAX;
      var dir = Path.GetDirectoryName(glb).Replace('\\', '/'); var nomeG = Path.GetFileNameWithoutExtension(glb);
      if (!AssetDatabase.IsValidFolder(dir + "/Comprimido")) AssetDatabase.CreateFolder(dir, "Comprimido");
      var pasta = dir + "/Comprimido/" + nomeG; if (!AssetDatabase.IsValidFolder(pasta)) AssetDatabase.CreateFolder(dir + "/Comprimido", nomeG);
      var subs = AssetDatabase.LoadAllAssetsAtPath(glb); var nova = new Dictionary<Texture, string>(); int i = 0;
      foreach (var t in subs.OfType<Texture2D>()) {
        antes += (long)(t.width * (long)t.height * 4 * 4 / 3);
        bool srgb = t.isDataSRGB; int w = Mathf.Min(max, t.width), h = Mathf.Max(4, Mathf.RoundToInt(t.height * (w / (float)t.width)));
        var rt = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32, srgb ? RenderTextureReadWrite.sRGB : RenderTextureReadWrite.Linear);
        Graphics.Blit(t, rt); var ant = RenderTexture.active; RenderTexture.active = rt;
        var cp = new Texture2D(w, h, TextureFormat.RGBA32, false, !srgb); cp.ReadPixels(new Rect(0, 0, w, h), 0, 0); cp.Apply(); RenderTexture.active = ant; RenderTexture.ReleaseTemporary(rt);
        bool alfa = false; var px = cp.GetPixels32(); for (int k = 0; k < px.Length; k += 7) if (px[k].a < 250) { alfa = true; break; }
        var bytes = cp.GetRawTextureData(); var hash = Hash128.Compute(bytes); hash.Append(srgb ? 1 : 0); hash.Append((int)t.wrapMode);
        var arq = $"{COMUM}/{hash}.png"; i++;
        if (File.Exists(Path.GetFullPath(arq)) || !feitos.Add(arq)) { repetidas++; Object.DestroyImmediate(cp); nova[t] = arq; continue; }
        File.WriteAllBytes(Path.GetFullPath(arq), cp.EncodeToPNG()); Object.DestroyImmediate(cp);
        pngs.Add((arq, srgb, max, t.wrapMode, alfa)); nova[t] = arq;
        depois += (long)(w * (long)h * (alfa ? 1f : 0.5f) * 4 / 3);
      }
      porGlb.Add((glb, pasta, nova));
    }
    // 2) importa tudo de uma vez, já com a compressão
    AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
    AssetDatabase.StartAssetEditing();
    try {
      foreach (var (arq, srgb, max, wrap, alfa) in pngs) {
        var ti = (TextureImporter)AssetImporter.GetAtPath(arq); if (ti == null) continue;
        ti.textureType = TextureImporterType.Default; ti.sRGBTexture = srgb; ti.mipmapEnabled = true; ti.streamingMipmaps = true;
        ti.maxTextureSize = max; ti.textureCompression = TextureImporterCompression.Compressed; ti.compressionQuality = 50; ti.anisoLevel = 4;
        ti.alphaSource = alfa ? TextureImporterAlphaSource.FromInput : TextureImporterAlphaSource.None; ti.alphaIsTransparency = alfa;
        ti.wrapMode = wrap; ti.filterMode = FilterMode.Trilinear; ti.isReadable = false;
        ti.SaveAndReimport(); }
    } finally { AssetDatabase.StopAssetEditing(); }
    // 3) materiais _compr
    foreach (var (glb, pasta, nova) in porGlb) {
      int nm = 0;
      foreach (var m in AssetDatabase.LoadAllAssetsAtPath(glb).OfType<Material>()) {
        var c = new Material(m) { name = m.name + "_compr" };
        foreach (var p in c.GetTexturePropertyNames()) { var tx = c.GetTexture(p); if (tx != null && nova.TryGetValue(tx, out var arq)) c.SetTexture(p, AssetDatabase.LoadAssetAtPath<Texture2D>(arq)); }
        c.enableInstancing = true;
        var nomeM = new string(c.name.Select(ch => char.IsLetterOrDigit(ch) || ch == '_' ? ch : '_').ToArray());
        var arqM = $"{pasta}/{nomeM}.mat"; if (AssetDatabase.LoadAssetAtPath<Material>(arqM)) AssetDatabase.DeleteAsset(arqM);
        AssetDatabase.CreateAsset(c, arqM); troca[m] = c; nm++; }
      log.Add($"{Path.GetFileName(glb)}:{nova.Count}t/{nm}m");
    }
    // 4) cena aberta e prefabs
    int ns = 0;
    foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include, FindObjectsSortMode.None)) {
      var ms = r.sharedMaterials; bool mudou = false;
      for (int k = 0; k < ms.Length; k++) if (ms[k] && troca.TryGetValue(ms[k], out var n)) { ms[k] = n; mudou = true; }
      if (mudou) { r.sharedMaterials = ms; EditorUtility.SetDirty(r); ns++; } }
    int np = 0;
    foreach (var g in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/PipaVerse" })) {
      var p = AssetDatabase.GUIDToAssetPath(g);
      // só abre o prefab se ele usar algum material trocado (abrir 1000 prefabs à toa leva minutos)
      var deps = AssetDatabase.GetDependencies(p, false); if (!deps.Any(d => porGlb.Any(x => x.glb == d))) continue;
      var raiz = PrefabUtility.LoadPrefabContents(p); bool mudouP = false;
      foreach (var r in raiz.GetComponentsInChildren<Renderer>(true)) { var ms = r.sharedMaterials; bool m2 = false; for (int k = 0; k < ms.Length; k++) if (ms[k] && troca.TryGetValue(ms[k], out var n)) { ms[k] = n; m2 = true; } if (m2) { r.sharedMaterials = ms; mudouP = true; } }
      if (mudouP) { PrefabUtility.SaveAsPrefabAsset(raiz, p); np++; }
      PrefabUtility.UnloadPrefabContents(raiz); }
    AssetDatabase.SaveAssets();
    var cena = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
    UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(cena); UnityEditor.SceneManagement.EditorSceneManager.SaveScene(cena);
    return $"glb {a}-{b} de {glbs.Count}: texturas novas {pngs.Count} (repetidas reaproveitadas {repetidas}), placa {antes / 1048576} MB → {depois / 1048576} MB; cena {ns} renderers, prefabs {np}; salvo | " + string.Join(" ", log);
  }
}
