// 16/10/2026: foto da caixa do Prólogo é objeto 3D — com mipmap (sem serrilhado de longe), sem compressão
using UnityEditor;
public static class Script { public static string Run() {
  var ti = (TextureImporter)AssetImporter.GetAtPath("Assets/PipaVerse/Resources/Prologo/foto_equipe.png");
  ti.mipmapEnabled = true; ti.streamingMipmaps = false; ti.textureCompression = TextureImporterCompression.Uncompressed; ti.anisoLevel = 4; ti.SaveAndReimport(); return "ok"; } }
