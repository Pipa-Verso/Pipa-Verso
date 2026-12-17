// 16/10/2026: importa as peças do HUD novo (Resources/Hud) sem compressão, sem mipmap e sem streaming (lei: UI nítida no build)
using UnityEditor; using UnityEngine;
public static class Script { public static string Run() {
  string r = "";
  foreach (var g in AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/PipaVerse/Resources/Hud", "Assets/PipaVerse/Resources/Prologo" }))
  {
    var p = AssetDatabase.GUIDToAssetPath(g);
    var ti = (TextureImporter)AssetImporter.GetAtPath(p);
    ti.textureType = TextureImporterType.Default; ti.alphaIsTransparency = true; ti.mipmapEnabled = false; ti.streamingMipmaps = false;
    ti.textureCompression = TextureImporterCompression.Uncompressed; ti.npotScale = TextureImporterNPOTScale.None; ti.wrapMode = TextureWrapMode.Clamp;
    ti.filterMode = FilterMode.Bilinear; ti.maxTextureSize = 2048; ti.isReadable = false;
    ti.SaveAndReimport(); r += System.IO.Path.GetFileName(p) + " ";
  }
  return r;
} }
