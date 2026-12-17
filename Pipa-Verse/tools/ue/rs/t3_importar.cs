using UnityEditor; using UnityEngine;
public static class Script { public static string Run() {
  if (EditorApplication.isPlaying) return "ABORTADO: em Play";
  AssetDatabase.Refresh();
  var guids = AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/PipaVerse/Resources/Lobby" });
  int n = 0; string s = "";
  foreach (var g in guids) {
    var p = AssetDatabase.GUIDToAssetPath(g);
    var ti = AssetImporter.GetAtPath(p) as TextureImporter; if (ti == null) continue;
    ti.textureType = TextureImporterType.Default; ti.npotScale = TextureImporterNPOTScale.None;
    ti.mipmapEnabled = false; ti.streamingMipmaps = false; ti.textureCompression = TextureImporterCompression.Uncompressed;
    ti.alphaIsTransparency = true; ti.wrapMode = TextureWrapMode.Clamp; ti.sRGBTexture = true; ti.isReadable = false;
    ti.maxTextureSize = 2048;
    var pc = ti.GetDefaultPlatformTextureSettings(); pc.format = TextureImporterFormat.RGBA32; pc.textureCompression = TextureImporterCompression.Uncompressed; ti.SetPlatformTextureSettings(pc);
    ti.SaveAndReimport(); n++;
  }
  foreach (var p in new[] { "Assets/PipaVerse/Resources/Lobby/fundo.png", "Assets/PipaVerse/Resources/Lobby/Icones/house.png" }) {
    var t = AssetDatabase.LoadAssetAtPath<Texture2D>(p); s += p.Substring(p.LastIndexOf('/') + 1) + "=" + (t ? t.width + "x" + t.height + " " + t.format + " mips=" + t.mipmapCount : "null") + "; ";
  }
  var f = AssetDatabase.LoadAssetAtPath<Font>("Assets/PipaVerse/Resources/Fontes/Nunito-Black.ttf");
  return $"texturas={n} {s} fonte={(f ? "ok" : "null")} compilando={EditorApplication.isCompiling}";
} }
