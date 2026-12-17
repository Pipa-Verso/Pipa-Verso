// [07/10/2026] Item 2: liga o campo de distância (lago_distancia.png, R16 linear) no material TerrenoMistura do chão do lago/cidade.
using UnityEngine; using UnityEditor; using Newtonsoft.Json.Linq;
public static class Script { public static string Run() {
  if (EditorApplication.isPlaying) return "ERRO: em Play";
  const string P = "Assets/PipaVerse/Agua/Texturas/lago_distancia.png"; AssetDatabase.ImportAsset(P, ImportAssetOptions.ForceUpdate);
  var ti = (TextureImporter)AssetImporter.GetAtPath(P); ti.textureType = TextureImporterType.SingleChannel; ti.sRGBTexture = false; ti.mipmapEnabled = true;
  ti.wrapMode = TextureWrapMode.Clamp; ti.filterMode = FilterMode.Bilinear; ti.maxTextureSize = 2048; ti.npotScale = TextureImporterNPOTScale.None; ti.textureCompression = TextureImporterCompression.Uncompressed;
  var ps = ti.GetDefaultPlatformTextureSettings(); ps.format = TextureImporterFormat.R16; ps.textureCompression = TextureImporterCompression.Uncompressed; ti.SetPlatformTextureSettings(ps);
  var st = new TextureImporterSettings(); ti.ReadTextureSettings(st); st.singleChannelComponent = TextureImporterSingleChannelComponent.Red; ti.SetTextureSettings(st);
  ti.SaveAndReimport();
  var J = JObject.Parse(System.IO.File.ReadAllText(System.IO.Path.GetFullPath("Assets/PipaVerse/Agua/Texturas/lago_distancia.json")));
  var mat = GameObject.Find("ReeloCityBairros/Chao_lago").GetComponent<Renderer>().sharedMaterial;
  mat.SetTexture("_Campo", AssetDatabase.LoadAssetAtPath<Texture2D>(P));
  mat.SetVector("_CampoRet", new Vector4((float)J["x0"], (float)J["z0"], (float)J["largura"], (float)J["profundidade"])); mat.SetFloat("_CampoMax", (float)J["dmax"]);
  EditorUtility.SetDirty(mat); AssetDatabase.SaveAssets();
  var tx = AssetDatabase.LoadAssetAtPath<Texture2D>(P);
  return $"material {mat.name} ({AssetDatabase.GetAssetPath(mat)}): campo {tx.width}x{tx.height} {tx.format}";
} }
