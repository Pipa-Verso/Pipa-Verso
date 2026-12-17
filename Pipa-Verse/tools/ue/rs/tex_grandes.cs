// Texturas enormes embutidas em .glb (estátua do Digo: 8192² sem compressão = 597 MB): grava cópia 2048 comprimida e troca nos materiais.
using UnityEngine; using UnityEditor; using UnityEngine.Profiling; using System.Linq;
public static class Script { public static string Run() {
  if (EditorApplication.isPlaying) return "ERRO: em Play";
  var grandes = Resources.FindObjectsOfTypeAll<Texture2D>().Where(t => Profiler.GetRuntimeMemorySizeLong(t) > 100L * 1048576 && AssetDatabase.GetAssetPath(t).EndsWith(".glb")).ToList();
  var log = ""; const string F = "Assets/PipaVerse/Cenario/ReeloCity/Estatuas/";
  var mats = Resources.FindObjectsOfTypeAll<Material>();
  foreach (var t in grandes) {
    var rt = RenderTexture.GetTemporary(2048, 2048, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB); Graphics.Blit(t, rt);
    var ant = RenderTexture.active; RenderTexture.active = rt; var n = new Texture2D(2048, 2048, TextureFormat.RGBA32, true); n.ReadPixels(new Rect(0, 0, 2048, 2048), 0, 0); n.Apply(); RenderTexture.active = ant; RenderTexture.ReleaseTemporary(rt);
    var arq = F + "est_" + t.name + "_2k.png"; System.IO.File.WriteAllBytes(System.IO.Path.GetFullPath(arq), n.EncodeToPNG()); Object.DestroyImmediate(n);
    AssetDatabase.ImportAsset(arq); var imp = (TextureImporter)AssetImporter.GetAtPath(arq); bool normal = t.name.ToLower().Contains("normal"); if (normal) imp.textureType = TextureImporterType.NormalMap; imp.streamingMipmaps = true; imp.SaveAndReimport();
    var nova = AssetDatabase.LoadAssetAtPath<Texture2D>(arq); int k = 0;
    foreach (var m in mats) foreach (var pn in m.GetTexturePropertyNames()) if (m.GetTexture(pn) == t) { m.SetTexture(pn, nova); EditorUtility.SetDirty(m); k++; }
    log += $"{t.name} {t.width}² ({Profiler.GetRuntimeMemorySizeLong(t) / 1048576} MB) -> 2048 em {k} usos; ";
  }
  AssetDatabase.SaveAssets(); return log;
} }
