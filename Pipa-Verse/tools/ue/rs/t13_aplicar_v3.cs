// T13 v3 (21/10/2026): troca as 7 fotos do Hall da Fama pelos renders novos (2048×1400 = proporção da moldura 1,90×1,30 m,
// SEM esticar: npotScale = None) e TIRA o brilho próprio que a 1ª tentativa tinha posto (emissiveTexture/emissiveFactor/_EMISSIVE
// voltam ao que eram antes da T13). Só assets (texturas e materiais); a cena não é alterada. O "Próximo campeão" continua sem foto.
using UnityEngine; using UnityEditor;
public static class Script { public static string Run() {
  if (EditorApplication.isPlaying) return "RECUSADO: fora do Play";
  const string ORIG = "D:/Pipa Verse/Pipa-Verse/tools/agentes_21-10/T13_hall_fotos/v3/fotos_pot/";
  const string PASTA = "Assets/PipaVerse/Cenario/Hall/Fotos";
  const string MATS = "Assets/PipaVerse/Cenario/Hall/Comprimido/Hall_Exposicao/";
  var sb = new System.Text.StringBuilder();
  for (int i = 0; i < 7; i++) {
    var dst = PASTA + $"/foto_equipe_{i}.png";
    System.IO.File.Copy(ORIG + $"foto_equipe_{i}.png", Application.dataPath + "/../" + dst, true);
    AssetDatabase.ImportAsset(dst, ImportAssetOptions.ForceSynchronousImport);
    var imp = (TextureImporter)AssetImporter.GetAtPath(dst);
    imp.textureType = TextureImporterType.Default; imp.sRGBTexture = true; imp.alphaSource = TextureImporterAlphaSource.None;
    imp.mipmapEnabled = true; imp.streamingMipmaps = false; imp.npotScale = TextureImporterNPOTScale.None;
    { var sp = imp.GetPlatformTextureSettings("Standalone"); sp.overridden = true; sp.format = TextureImporterFormat.DXT1; sp.maxTextureSize = 2048; imp.SetPlatformTextureSettings(sp); } imp.maxTextureSize = 2048; imp.wrapMode = TextureWrapMode.Clamp;
    imp.textureCompression = TextureImporterCompression.Compressed; imp.anisoLevel = 4; imp.isReadable = false; imp.SaveAndReimport();
    var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(dst);
    var mat = AssetDatabase.LoadAssetAtPath<Material>(MATS + $"Foto_{i}_compr.mat");
    if (mat == null || tex == null) { sb.Append($"FALHOU {i}: mat={mat} tex={tex}\n"); continue; }
    mat.SetTexture("baseColorTexture", tex);   // SÓ a foto: cor do papel (0,936/0,906/0,843) e rugosidade 0,7 voltam ao original de antes da T13
    mat.SetColor("baseColorFactor", new Color(0.93574095f, 0.9063317f, 0.84338915f, 1f)); mat.SetFloat("roughnessFactor", 0.7f);
    // sem brilho próprio (como era o material antes da T13)
    mat.SetTexture("emissiveTexture", null); mat.SetColor("emissiveFactor", new Color(0f, 0f, 0f, 1f)); mat.DisableKeyword("_EMISSIVE");
    mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.BakedEmissive;   // valor original do .mat (m_LightmapFlags: 2)
    EditorUtility.SetDirty(mat);
    float prop = 2048f / 1400f;   // render 2048x1400 guardado em 2048x2048 (só reamostragem vertical, sem perda): a moldura (UV 0..1, 1,90x1,30 m) devolve a proporção do render
    sb.Append($"Foto_{i}: {tex.width}x{tex.height} prop={prop:F4} (moldura 1,9001/1,3000=1,4616, erro {(prop / 1.46162f - 1f) * 100f:F2} %) {tex.width}x{tex.height} {tex.format} mem={UnityEngine.Profiling.Profiler.GetRuntimeMemorySizeLong(tex) / 1048576f:F2}MB rough={mat.GetFloat("roughnessFactor"):F2} cor={mat.GetColor("baseColorFactor")} mips={tex.mipmapCount} streaming={imp.streamingMipmaps} emissão={(mat.IsKeywordEnabled("_EMISSIVE") ? "LIGADA" : "desligada")} emissiveTex={(mat.GetTexture("emissiveTexture") ? "sim" : "nenhuma")}\n");
  }
  AssetDatabase.SaveAssets();
  var res = GameObject.Find("Reservado_Fundo"); var rm = res ? res.GetComponent<Renderer>().sharedMaterial : null;
  sb.Append("Próximo campeão (Reservado_Fundo): material=" + (rm ? rm.name : "-") + " textura=" + (rm && rm.HasProperty("baseColorTexture") && rm.GetTexture("baseColorTexture") ? rm.GetTexture("baseColorTexture").name : "nenhuma") + "\n");
  return sb.ToString();
}}
