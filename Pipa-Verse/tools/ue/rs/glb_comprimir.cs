// [07/10/2026] VRAM (o Unity caiu por falta de memória de vídeo no Play): as texturas embutidas nos .glb (glTFast) entram SEM
// compressão (ARGB32 4096² = 171 MB cada; Chevette ~1,2 GB, Ônibus ~340 MB, Estátua do Digo 8K ~512 MB). O importador do
// glTFast não comprime. Aqui: cada textura vira um PNG ao lado (tamanho máximo por modelo), importado com compressão BC7 e o
// mesmo espaço de cor; cada material do .glb ganha uma cópia (.mat) apontando para as texturas novas; os renderers dos prefabs
// do projeto e da cena trocam o material velho pelo novo. O .glb fica intocado (desfazer = religar os materiais antigos).
using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic;
public static class Script { public static string Run() {
  if (EditorApplication.isPlaying) return "ERRO: em Play";
  var alvos = new (string glb, int max)[] {
    ("Assets/PipaVerse/Veiculos/Chevette/Chevette.glb", 1024), ("Assets/PipaVerse/Veiculos/Onibus/Onibus.glb", 1024),
    ("Assets/PipaVerse/Cenario/ReeloCity/Estatuas/EstatuaDigo.glb", 2048) };
  var troca = new Dictionary<Material, Material>(); var log = "";
  foreach (var (glb, max) in alvos) {
    var pasta = System.IO.Path.GetDirectoryName(glb).Replace('\\', '/') + "/Comprimido";
    if (!AssetDatabase.IsValidFolder(pasta)) AssetDatabase.CreateFolder(System.IO.Path.GetDirectoryName(glb).Replace('\\', '/'), "Comprimido");
    var subs = AssetDatabase.LoadAllAssetsAtPath(glb);
    var texs = subs.OfType<Texture2D>().ToList(); var nova = new Dictionary<Texture, Texture2D>(); int i = 0;
    foreach (var t in texs) {
      bool srgb = t.isDataSRGB; int w = Mathf.Min(max, t.width), h = Mathf.Max(1, Mathf.RoundToInt(t.height * (w / (float)t.width)));
      var rt = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32, srgb ? RenderTextureReadWrite.sRGB : RenderTextureReadWrite.Linear);
      Graphics.Blit(t, rt); var ant = RenderTexture.active; RenderTexture.active = rt;
      var cp = new Texture2D(w, h, TextureFormat.RGBA32, false, !srgb); cp.ReadPixels(new Rect(0, 0, w, h), 0, 0); cp.Apply(); RenderTexture.active = ant; RenderTexture.ReleaseTemporary(rt);
      var arq = $"{pasta}/{System.IO.Path.GetFileNameWithoutExtension(glb)}_{i++:00}_{t.name}.png";
      System.IO.File.WriteAllBytes(System.IO.Path.GetFullPath(arq), cp.EncodeToPNG()); Object.DestroyImmediate(cp);
      AssetDatabase.ImportAsset(arq);
      var ti = (TextureImporter)AssetImporter.GetAtPath(arq);
      ti.textureType = TextureImporterType.Default; ti.sRGBTexture = srgb; ti.mipmapEnabled = true; ti.streamingMipmaps = true;
      ti.maxTextureSize = max; ti.textureCompression = TextureImporterCompression.CompressedHQ; ti.anisoLevel = 4;
      ti.alphaSource = TextureImporterAlphaSource.FromInput; ti.wrapMode = t.wrapMode; ti.filterMode = FilterMode.Trilinear;
      ti.SaveAndReimport();
      nova[t] = AssetDatabase.LoadAssetAtPath<Texture2D>(arq);
    }
    foreach (var m in subs.OfType<Material>()) {
      var c = new Material(m) { name = m.name + "_compr" };
      foreach (var p in c.GetTexturePropertyNames()) { var tx = c.GetTexture(p); if (tx != null && nova.TryGetValue(tx, out var n)) c.SetTexture(p, n); }
      c.enableInstancing = true;
      var arq = $"{pasta}/{c.name}.mat"; if (AssetDatabase.LoadAssetAtPath<Material>(arq)) AssetDatabase.DeleteAsset(arq);
      AssetDatabase.CreateAsset(c, arq); troca[m] = c;
    }
    log += $"{System.IO.Path.GetFileName(glb)}: {texs.Count} texturas ({texs.Max(t => t.width)}→{max}, BC7), {subs.OfType<Material>().Count()} materiais; ";
  }
  // prefabs do projeto
  int np = 0, nr = 0;
  foreach (var g in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/PipaVerse" })) {
    var p = AssetDatabase.GUIDToAssetPath(g); var raiz = PrefabUtility.LoadPrefabContents(p); bool mudou = false;
    foreach (var r in raiz.GetComponentsInChildren<Renderer>(true)) { var ms = r.sharedMaterials; bool m2 = false; for (int k = 0; k < ms.Length; k++) if (ms[k] && troca.TryGetValue(ms[k], out var n)) { ms[k] = n; m2 = true; } if (m2) { r.sharedMaterials = ms; nr++; mudou = true; } }
    if (mudou) { PrefabUtility.SaveAsPrefabAsset(raiz, p); np++; }
    PrefabUtility.UnloadPrefabContents(raiz);
  }
  // cena aberta
  int ns = 0;
  foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include, FindObjectsSortMode.None)) {
    if (PrefabUtility.IsPartOfPrefabInstance(r) && !PrefabUtility.IsAddedComponentOverride(r)) { /* instância: o prefab já foi trocado */ }
    var ms = r.sharedMaterials; bool m2 = false; for (int k = 0; k < ms.Length; k++) if (ms[k] && troca.TryGetValue(ms[k], out var n)) { ms[k] = n; m2 = true; }
    if (m2) { Undo.RecordObject(r, "compr"); r.sharedMaterials = ms; ns++; }
  }
  AssetDatabase.SaveAssets(); UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
  return log + $"| prefabs trocados {np} ({nr} renderers); na cena {ns} renderers";
} }
