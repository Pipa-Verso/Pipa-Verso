// T13 (21/10/2026): fotos das equipes campeãs nos quadros Foto_0..Foto_6 do Hall da Fama (o quadro "Próximo campeão" =
// Reservado_Fundo fica SEM foto). Copia os renders para Assets/PipaVerse/Cenario/Hall/Fotos, importa comprimido (≤ 2048, mipmaps)
// e liga a textura no material de cada quadro (Foto_i_compr.mat: baseColorTexture, cor branca, papel fotográfico).
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement;
public static class Script { public static string Run() {
  if (EditorApplication.isPlaying) return "RECUSADO: fora do Play";
  const string ORIG = "D:/Pipa Verse/Pipa-Verse/tools/agentes_21-10/T13_hall_fotos/fotos/";
  const string PASTA = "Assets/PipaVerse/Cenario/Hall/Fotos";
  const string MATS = "Assets/PipaVerse/Cenario/Hall/Comprimido/Hall_Exposicao/";
  if (!AssetDatabase.IsValidFolder(PASTA)) AssetDatabase.CreateFolder("Assets/PipaVerse/Cenario/Hall", "Fotos");
  var sb = new System.Text.StringBuilder();
  for (int i = 0; i < 7; i++) {
    var dst = PASTA + $"/foto_equipe_{i}.png";
    System.IO.File.Copy(ORIG + $"foto_equipe_{i}.png", Application.dataPath + "/../" + dst, true);
    AssetDatabase.ImportAsset(dst, ImportAssetOptions.ForceSynchronousImport);
    var imp = (TextureImporter)AssetImporter.GetAtPath(dst);
    imp.textureType = TextureImporterType.Default; imp.sRGBTexture = true; imp.alphaSource = TextureImporterAlphaSource.None;
    imp.mipmapEnabled = true; imp.npotScale = TextureImporterNPOTScale.ToNearest; imp.maxTextureSize = 2048; imp.wrapMode = TextureWrapMode.Clamp;
    imp.textureCompression = TextureImporterCompression.Compressed; imp.anisoLevel = 4; imp.SaveAndReimport();
    var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(dst);
    var mat = AssetDatabase.LoadAssetAtPath<Material>(MATS + $"Foto_{i}_compr.mat");
    if (mat == null || tex == null) { sb.Append($"FALHOU {i}: mat={mat} tex={tex}\n"); continue; }
    mat.SetTexture("baseColorTexture", tex); mat.SetColor("baseColorFactor", Color.white); mat.SetFloat("roughnessFactor", 0.55f);
    // o salão é escuro e o spot só acende um cone no meio do quadro: a foto ganha um brilho próprio fraco (impressão retroiluminada) para ser vista inteira
    mat.SetTexture("emissiveTexture", tex); mat.SetColor("emissiveFactor", new Color(0.42f, 0.42f, 0.42f, 1f)); mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None; mat.EnableKeyword("_EMISSIVE");
    EditorUtility.SetDirty(mat);
    sb.Append($"Foto_{i}: {tex.width}x{tex.height} {tex.format} mips={tex.mipmapCount} ({UnityEngine.Profiling.Profiler.GetRuntimeMemorySizeLong(tex) / 1024} KB)\n");
  }
  AssetDatabase.SaveAssets();
  var res = GameObject.Find("Reservado_Fundo"); var rm = res ? res.GetComponent<Renderer>().sharedMaterial : null;
  sb.Append($"Reservado_Fundo (Próximo campeão): textura = {(rm && rm.HasProperty("baseColorTexture") && rm.GetTexture("baseColorTexture") ? rm.GetTexture("baseColorTexture").name : "nenhuma")}\n");
  // a cena não é alterada (só materiais/texturas, assets): nada a salvar nela
  return sb.ToString();
}}
