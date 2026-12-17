// T09 (21/10/2026) — Campão da Praça do Vento: troca o recorte borrado do desenho (u_campao.png, 1024x512 esticado em 204x113 m)
// por grama PBR Grass004 (ambientCG, CC0; a mesma aprovada na mansão em 18/10) com tile de 2,5 m, normal map e variação macro
// tileável de 60 m no slot Detail (x2) do URP Lit para não ver repetição. Só mexe no material Campao_grama_terra (único usuário: o campão).
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.IO;
public static class Script { public static string Run() {
  if (EditorApplication.isPlaying || EditorApplication.isCompiling) return "ERRO: em Play/compilando";
  const string FONTE = "D:/Pipa Verse/Pipa-Verse/tools/agentes_21-10/T09_grama_praca/fonte/";
  const string PASTA = "Assets/PipaVerse/Cenario/ReeloCity/Texturas/GramaCampao";
  if (!AssetDatabase.IsValidFolder(PASTA)) AssetDatabase.CreateFolder("Assets/PipaVerse/Cenario/ReeloCity/Texturas", "GramaCampao");
  var raizProj = Application.dataPath.Substring(0, Application.dataPath.Length - 6);
  string[] arqs = { "Grass004_Cor.jpg", "Grass004_Normal.jpg", "Campao_Macro.png" };
  foreach (var a in arqs) File.Copy(FONTE + a, raizProj + PASTA + "/" + a, true);
  foreach (var a in arqs) AssetDatabase.ImportAsset(PASTA + "/" + a, ImportAssetOptions.ForceSynchronousImport);
  void Conf(string a, bool normal, bool srgb, int max) {
    var ti = (TextureImporter)AssetImporter.GetAtPath(PASTA + "/" + a);
    ti.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default; ti.sRGBTexture = srgb && !normal;
    ti.mipmapEnabled = true; ti.wrapMode = TextureWrapMode.Repeat; ti.filterMode = FilterMode.Trilinear; ti.anisoLevel = 8;
    ti.maxTextureSize = max; ti.textureCompression = TextureImporterCompression.Compressed; ti.crunchedCompression = false; ti.isReadable = false;
    ti.streamingMipmaps = false; ti.SaveAndReimport(); }
  Conf("Grass004_Cor.jpg", false, true, 2048); Conf("Grass004_Normal.jpg", true, false, 2048); Conf("Campao_Macro.png", false, false, 1024);
  var cor = AssetDatabase.LoadAssetAtPath<Texture2D>(PASTA + "/Grass004_Cor.jpg");
  var nor = AssetDatabase.LoadAssetAtPath<Texture2D>(PASTA + "/Grass004_Normal.jpg");
  var mac = AssetDatabase.LoadAssetAtPath<Texture2D>(PASTA + "/Campao_Macro.png");
  if (!cor || !nor || !mac) return "ERRO: textura não importou";
  var mat = AssetDatabase.LoadAssetAtPath<Material>("Assets/PipaVerse/Cenario/ReeloCity/Materiais/Campao_grama_terra.mat");
  // UV do campão: 0..1 = 204,2 m (U) x 112,9 m (V) (medido por triângulo, t09_uv.cs) -> tile de 2,5 m
  var tile = new Vector2(204.2f / 2.5f, 112.9f / 2.5f);
  mat.SetTexture("_BaseMap", cor); mat.SetTexture("_MainTex", cor); mat.SetTextureScale("_BaseMap", tile); mat.SetTextureScale("_MainTex", tile);
  mat.SetTextureOffset("_BaseMap", Vector2.zero); mat.SetColor("_BaseColor", Color.white); mat.SetColor("_Color", Color.white);
  mat.SetTexture("_BumpMap", nor); mat.SetFloat("_BumpScale", 1f); mat.EnableKeyword("_NORMALMAP");
  mat.SetTexture("_DetailAlbedoMap", mac); mat.SetTextureScale("_DetailAlbedoMap", new Vector2(2.5f / 60f, 2.5f / 60f)); // macro de 60 m
  mat.SetFloat("_DetailAlbedoMapScale", 1f); mat.EnableKeyword("_DETAIL_MULX2"); mat.DisableKeyword("_DETAIL_SCALED");
  mat.SetFloat("_Smoothness", 0.1f); mat.SetFloat("_Metallic", 0f); mat.SetTexture("_OcclusionMap", null);
  EditorUtility.SetDirty(mat); AssetDatabase.SaveAssets();
  var go = GameObject.Find("ReeloCityBairros/Bairro_Praca/Campao_grama_terra"); var r = go.GetComponent<Renderer>();
  if (r.sharedMaterial != mat) return "ERRO: campão não usa o material esperado: " + r.sharedMaterial.name;
  // apaga o recorte antigo (substituído = apagado; cópia em tools/agentes_21-10/T09_grama_praca/antes)
  bool apagou = AssetDatabase.DeleteAsset("Assets/PipaVerse/Cenario/ReeloCity/Texturas/u_campao.png");
  EditorSceneManager.MarkSceneDirty(go.scene); EditorSceneManager.SaveScene(go.scene);
  return $"ok: cor {cor.width}x{cor.height} {cor.format}, normal {nor.width}x{nor.height} {nor.format}, macro {mac.width}x{mac.height} {mac.format}; tile {tile}; u_campao apagado={apagou}; keywords={string.Join(",", mat.shaderKeywords)}";
}}
