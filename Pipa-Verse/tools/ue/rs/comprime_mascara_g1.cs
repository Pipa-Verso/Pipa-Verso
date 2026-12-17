using UnityEditor; using UnityEngine;
public static class Script { public static string Run() {
  if (EditorApplication.isPlaying) return "ERRO: em Play";
  var p = "Assets/PipaVerse/Cenario/ReeloCity/Vegetacao_G1/Texturas/G1_Mascara_LN.png";
  var ti = (TextureImporter)AssetImporter.GetAtPath(p);
  string antes = ti.textureCompression + " leitura=" + ti.isReadable;
  ti.npotScale = TextureImporterNPOTScale.ToLarger; ti.textureCompression = TextureImporterCompression.CompressedHQ; ti.SaveAndReimport();
  var t = AssetDatabase.LoadAssetAtPath<Texture2D>(p);
  return "antes " + antes + " depois " + t.format + " leitura=" + ti.isReadable;
}}
