// O12G (13/11/2026, aprovado pelo Eduardo) — importa a pasta Cenario/LowPoly_Predios, acerta as texturas UMA POR VEZ
// (cor sRGB, normal map, máscara linear; 1024, comprimida, mips + streaming) e cria UM material URP/Lit por nome LP_*
// a partir de materiais_lp.json (compartilhado por todos os prédios novos). Não mexe na cena.
using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic; using Newtonsoft.Json.Linq;
public static class Script {
  const string P = "Assets/PipaVerse/Cenario/LowPoly_Predios";
  public static string Run() {
    if (EditorApplication.isPlaying) return "ERRO: em Play";
    var t0 = System.Diagnostics.Stopwatch.StartNew();
    AssetDatabase.ImportAsset(P, ImportAssetOptions.ImportRecursive | ImportAssetOptions.ForceSynchronousImport);
    int tex = 0;
    foreach (var arq in System.IO.Directory.GetFiles(P + "/Texturas", "*.png")) {
      var ap = arq.Replace('\\', '/'); var ti = (TextureImporter)AssetImporter.GetAtPath(ap); if (ti == null) continue;
      var n = System.IO.Path.GetFileNameWithoutExtension(ap);
      ti.textureType = n.EndsWith("_normal") ? TextureImporterType.NormalMap : TextureImporterType.Default;
      ti.sRGBTexture = n.EndsWith("_cor"); ti.maxTextureSize = 1024; ti.textureCompression = TextureImporterCompression.Compressed;
      ti.mipmapEnabled = true; ti.streamingMipmaps = true; ti.wrapMode = TextureWrapMode.Repeat; ti.anisoLevel = 4;
      ti.alphaSource = (n.EndsWith("_urp") || n == "LP_guardacorpo_cor") ? TextureImporterAlphaSource.FromInput : TextureImporterAlphaSource.None;
      ti.alphaIsTransparency = n == "LP_guardacorpo_cor";
      ti.SaveAndReimport(); tex++; }
    var j = JObject.Parse(System.IO.File.ReadAllText("D:/Pipa Verse/Pipa-Verse/tools/agentes_2026-11-12/o12g/exportar/materiais_lp.json"));
    var lit = Shader.Find("Universal Render Pipeline/Lit"); int mats = 0;
    Texture2D T(string png) { if (string.IsNullOrEmpty(png)) return null; var t = AssetDatabase.LoadAssetAtPath<Texture2D>(P + "/Texturas/" + png); return t; }
    foreach (var p in j.Properties()) {
      var v = p.Value; var cam = $"{P}/Materiais/{p.Name}.mat";
      var m = AssetDatabase.LoadAssetAtPath<Material>(cam); bool novo = m == null; if (novo) m = new Material(lit);
      m.shader = lit; m.name = p.Name;
      var tinta = v["tinta_linear"].ToObject<float[]>(); var cor = new Color(tinta[0], tinta[1], tinta[2], 1f).gamma;
      var baseTex = T((string)v["cor"]);
      m.SetTexture("_BaseMap", baseTex); m.SetColor("_BaseColor", cor);
      var nrm = T((string)v["normal"]);
      if (nrm != null) { m.SetTexture("_BumpMap", nrm); m.SetFloat("_BumpScale", 1f); m.EnableKeyword("_NORMALMAP"); } else m.DisableKeyword("_NORMALMAP");
      var mas = (string)v["mascara_metal_R_rugosidade_G"];
      if (!string.IsNullOrEmpty(mas)) { var mt = T(mas.Replace(".png", "_urp.png")); m.SetTexture("_MetallicGlossMap", mt); m.SetFloat("_Smoothness", 1f); m.SetFloat("_Metallic", 1f); m.EnableKeyword("_METALLICSPECGLOSSMAP"); m.SetFloat("_SmoothnessTextureChannel", 0f); }
      else { var rug = v["rugosidade"].Type == JTokenType.Null ? 0.8f : (float)v["rugosidade"]; m.SetFloat("_Smoothness", 1f - rug); m.SetFloat("_Metallic", 0f); m.DisableKeyword("_METALLICSPECGLOSSMAP"); }
      if ((bool)v["recorte_alfa"]) { m.SetFloat("_AlphaClip", 1f); m.SetFloat("_Cutoff", 0.5f); m.EnableKeyword("_ALPHATEST_ON"); m.SetFloat("_Cull", 0f); m.renderQueue = 2450; m.doubleSidedGI = true; }
      m.enableInstancing = true;
      if (novo) AssetDatabase.CreateAsset(m, cam); else EditorUtility.SetDirty(m);
      mats++; }
    AssetDatabase.SaveAssets();
    int glb = System.IO.Directory.GetFiles(P + "/Glb", "*.glb").Count(f => AssetDatabase.LoadMainAssetAtPath(f.Replace('\\', '/')) != null);
    return $"texturas {tex}, materiais {mats}, glb importados {glb}, {t0.Elapsed.TotalSeconds:F0}s";
  }
}
