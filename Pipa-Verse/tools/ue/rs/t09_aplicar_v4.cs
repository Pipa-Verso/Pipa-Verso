// T09 v4 (21/10/2026, rodada final) — textura da grama do campão da Praça do Vento, numa chamada só (termina com SaveScene).
// Corrige a reprovação da v2: gramado escuro/oliva no fim de tarde, manchas de "camuflagem" (macro centrado em 1,4 = ganho 0,8–2,0),
// _BaseColor 1,2 (HDR) e faixa de brilho fora de 0,05–0,25.
// 1) backup em tools/agentes_21-10/T09_grama_praca/antes2/
// 2) base = foto Grass005 do ambientCG (CC0, gramado escaneado, albedo médio sRGB 0,40/0,52/0,17 — o mesmo nível dos canteiros
//    0,34/0,50/0,16; a Grass001 tinha 0,27/0,36/0,16 e por isso escurecia) + NormalGL da própria Grass005; foto NÃO recolorida
// 3) macro v3 centrado em 0,5 (= ganho médio 1,0 no Detail x2): ±7% de brilho (limite ±14%), manchas de 15–40 m + quebra de 3–5 m
// 4) brilho v3: smoothness 0,05–0,25 da rugosidade da Grass005; metálico 0
// 5) _BaseColor = 1 (sem ganho HDR); tile 2,5 m; macro 60 m; streaming de mip ligado; Grass001 apagada (substituído = apagado)
// A malha (normais do talude corrigidas na v2) não é mexida.
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.IO; using System.Text;
public static class Script { public static string Run() {
  if (EditorApplication.isPlaying || EditorApplication.isCompiling) return "ERRO: em Play/compilando";
  const string T = "D:/Pipa Verse/Pipa-Verse/tools/agentes_21-10/T09_grama_praca/";
  const string PASTA = "Assets/PipaVerse/Cenario/ReeloCity/Texturas/GramaCampao/";
  const string MAT = "Assets/PipaVerse/Cenario/ReeloCity/Materiais/Campao_grama_terra.mat";
  var raiz = Application.dataPath.Substring(0, Application.dataPath.Length - 6);
  var sb = new StringBuilder();
  var go = GameObject.Find("ReeloCityBairros/Bairro_Praca/Campao_grama_terra"); if (!go) return "ERRO: campão não achado";
  var mat = AssetDatabase.LoadAssetAtPath<Material>(MAT); var r = go.GetComponent<MeshRenderer>(); if (r.sharedMaterial != mat) return "ERRO: material inesperado";
  int usamMat = 0; foreach (var rr in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include, FindObjectsSortMode.None)) foreach (var mm in rr.sharedMaterials) if (mm == mat) usamMat++;
  if (usamMat != 1) return "ERRO: material usado por " + usamMat + " renderers (esperado 1)";
  // 1) backup
  Directory.CreateDirectory(T + "antes2");
  foreach (var a in new[] { MAT, MAT + ".meta", PASTA + "Campao_Macro.png", PASTA + "Campao_Macro.png.meta", PASTA + "Campao_Brilho.png", PASTA + "Campao_Brilho.png.meta",
                            PASTA + "Grass001_Cor.jpg", PASTA + "Grass001_Cor.jpg.meta", PASTA + "Grass001_Normal.jpg", PASTA + "Grass001_Normal.jpg.meta" })
    if (File.Exists(raiz + a)) File.Copy(raiz + a, T + "antes2/" + Path.GetFileName(a), true);
  // 2) arquivos novos
  File.Copy(T + "fonte/Grass005_Cor.jpg", raiz + PASTA + "Grass005_Cor.jpg", true);
  File.Copy(T + "fonte/Grass005_Normal.jpg", raiz + PASTA + "Grass005_Normal.jpg", true);
  File.Copy(T + "v3/Campao_Macro_v3.png", raiz + PASTA + "Campao_Macro.png", true);
  File.Copy(T + "v3/Campao_Brilho_v3.png", raiz + PASTA + "Campao_Brilho.png", true);
  foreach (var a in new[] { "Grass005_Cor.jpg", "Grass005_Normal.jpg", "Campao_Macro.png", "Campao_Brilho.png" })
    AssetDatabase.ImportAsset(PASTA + a, ImportAssetOptions.ForceSynchronousImport | ImportAssetOptions.ForceUpdate);
  void Conf(string a, TextureImporterType tipo, bool srgb, int max) {
    var ti = (TextureImporter)AssetImporter.GetAtPath(PASTA + a);
    ti.textureType = tipo; ti.sRGBTexture = srgb; ti.mipmapEnabled = true; ti.streamingMipmaps = true; ti.wrapMode = TextureWrapMode.Repeat;
    ti.filterMode = FilterMode.Trilinear; ti.anisoLevel = 8; ti.maxTextureSize = max; ti.textureCompression = TextureImporterCompression.Compressed;
    ti.crunchedCompression = false; ti.isReadable = false;
    if (a == "Campao_Brilho.png") { ti.alphaSource = TextureImporterAlphaSource.FromInput; ti.alphaIsTransparency = false; }
    ti.SaveAndReimport(); }
  Conf("Grass005_Cor.jpg", TextureImporterType.Default, true, 2048); Conf("Grass005_Normal.jpg", TextureImporterType.NormalMap, false, 2048);
  Conf("Campao_Macro.png", TextureImporterType.Default, false, 1024); Conf("Campao_Brilho.png", TextureImporterType.Default, false, 1024);
  var cor = AssetDatabase.LoadAssetAtPath<Texture2D>(PASTA + "Grass005_Cor.jpg"); var nor = AssetDatabase.LoadAssetAtPath<Texture2D>(PASTA + "Grass005_Normal.jpg");
  var mac = AssetDatabase.LoadAssetAtPath<Texture2D>(PASTA + "Campao_Macro.png"); var bri = AssetDatabase.LoadAssetAtPath<Texture2D>(PASTA + "Campao_Brilho.png");
  if (!mac || !bri || !cor || !nor) return "ERRO: textura não carregou";
  // 3) material
  var st = new Vector2(81.68f, 45.16f);
  mat.SetTexture("_BaseMap", cor); mat.SetTextureScale("_BaseMap", st); mat.SetTexture("_MainTex", cor); mat.SetTextureScale("_MainTex", st);
  mat.SetTexture("_BumpMap", nor); mat.SetFloat("_BumpScale", 1f); mat.EnableKeyword("_NORMALMAP");
  mat.SetTexture("_DetailAlbedoMap", mac); mat.SetTextureScale("_DetailAlbedoMap", new Vector2(2.5f / 60f, 2.5f / 60f)); mat.SetFloat("_DetailAlbedoMapScale", 1f); mat.EnableKeyword("_DETAIL_MULX2");
  mat.SetTexture("_MetallicGlossMap", bri); mat.EnableKeyword("_METALLICSPECGLOSSMAP");
  mat.SetFloat("_Smoothness", 1f); mat.SetFloat("_SmoothnessTextureChannel", 0f); mat.SetFloat("_Metallic", 0f);
  mat.SetColor("_BaseColor", Color.white); mat.SetColor("_Color", Color.white);
  EditorUtility.SetDirty(mat); AssetDatabase.SaveAssets();
  // 4) substituído = apagado (cópia em antes2/)
  foreach (var a in new[] { "Grass001_Cor.jpg", "Grass001_Normal.jpg" }) if (File.Exists(raiz + PASTA + a)) sb.Append("apagada " + a + "=" + AssetDatabase.DeleteAsset(PASTA + a) + "; ");
  EditorSceneManager.MarkSceneDirty(go.scene); bool salvou = EditorSceneManager.SaveScene(go.scene);
  sb.AppendLine($"\nok: cor {cor.width} {cor.format}, normal {nor.width} {nor.format}, macro {mac.width} {mac.format}, brilho {bri.width} {bri.format}");
  foreach (var a in new[] { "Grass005_Cor.jpg", "Grass005_Normal.jpg", "Campao_Macro.png", "Campao_Brilho.png" }) sb.Append(a + " streaming=" + ((TextureImporter)AssetImporter.GetAtPath(PASTA + a)).streamingMipmaps + "; ");
  sb.AppendLine($"\nmaterial: base={mat.GetTexture("_BaseMap").name} tile={mat.GetTextureScale("_BaseMap")} detail={mat.GetTextureScale("_DetailAlbedoMap")} cor={mat.GetColor("_BaseColor")} keywords={string.Join(",", mat.shaderKeywords)}; renderers com o material={usamMat}; cena salva={salvou}");
  return sb.ToString();
}}
