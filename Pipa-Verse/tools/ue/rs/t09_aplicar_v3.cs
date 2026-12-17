// T09 v2 (21/10/2026, 2ª tentativa) — campão da Praça do Vento, numa chamada só (termina com SaveScene):
// 1) backup em tools/agentes_21-10/T09_grama_praca/antes_v2 (material, malha, macro e .meta atuais)
// 2) macro novo (variação de 60 m mais forte, ±16% de brilho e verde viçoso ↔ amarelado, centrado em 1,4 para o gramado ficar no brilho
//    dos canteiros — a foto Grass001 fica intacta) + mapa de brilho (smoothness 0,05–0,25 da rugosidade da própria Grass001)
// 3) as 4 texturas com mipmap streaming LIGADO (igual às outras texturas da cidade: entram no orçamento do StreamingTexturas)
// 4) material: _MetallicGlossMap + _METALLICSPECGLOSSMAP, _Smoothness = 1 (multiplicador do mapa)
// 5) talude: normais do anel de cima = para cima, do anel de baixo inclinadas no máx. ~6° (antes 14°) → some a faixa escura que a
//    normal inclinada do anel de cima espalhava pela borda do gramado; geometria, UV e colisor intactos; tangentes recalculadas
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.IO; using System.Text;
public static class Script { public static string Run() {
  if (EditorApplication.isPlaying || EditorApplication.isCompiling) return "ERRO: em Play/compilando";
  const string T = "D:/Pipa Verse/Pipa-Verse/tools/agentes_21-10/T09_grama_praca/";
  const string PASTA = "Assets/PipaVerse/Cenario/ReeloCity/Texturas/GramaCampao/";
  const string MAT = "Assets/PipaVerse/Cenario/ReeloCity/Materiais/Campao_grama_terra.mat";
  const string MALHA = "Assets/PipaVerse/Cenario/ReeloCity/Recortes/Campao_sobre_piso.asset";
  var raiz = Application.dataPath.Substring(0, Application.dataPath.Length - 6);
  var sb = new StringBuilder();
  var go = GameObject.Find("ReeloCityBairros/Bairro_Praca/Campao_grama_terra"); if (!go) return "ERRO: campão não achado";
  var mf = go.GetComponent<MeshFilter>(); var m = mf.sharedMesh; if (AssetDatabase.GetAssetPath(m) != MALHA) return "ERRO: malha inesperada " + AssetDatabase.GetAssetPath(m);
  int usam = 0; foreach (var f in Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Include, FindObjectsSortMode.None)) if (f.sharedMesh == m) usam++;
  if (usam != 1) return "ERRO: malha usada por " + usam + " objetos (esperado 1)";
  // 1) backup
  Directory.CreateDirectory(T + "antes_v2");
  foreach (var a in new[] { MAT, MAT + ".meta", MALHA, MALHA + ".meta", PASTA + "Campao_Macro.png", PASTA + "Campao_Macro.png.meta", PASTA + "Grass001_Cor.jpg.meta", PASTA + "Grass001_Normal.jpg.meta" })
    File.Copy(raiz + a, T + "antes_v2/" + Path.GetFileName(a), true);
  // 2) arquivos novos
  File.Copy(T + "v2/Campao_Macro_v2.png", raiz + PASTA + "Campao_Macro.png", true);
  File.Copy(T + "v2/Campao_Brilho.png", raiz + PASTA + "Campao_Brilho.png", true);
  AssetDatabase.ImportAsset(PASTA + "Campao_Macro.png", ImportAssetOptions.ForceSynchronousImport | ImportAssetOptions.ForceUpdate);
  AssetDatabase.ImportAsset(PASTA + "Campao_Brilho.png", ImportAssetOptions.ForceSynchronousImport);
  // 3) importação (streaming ligado em todas)
  void Conf(string a, TextureImporterType tipo, bool srgb, int max) {
    var ti = (TextureImporter)AssetImporter.GetAtPath(PASTA + a);
    ti.textureType = tipo; ti.sRGBTexture = srgb; ti.mipmapEnabled = true; ti.streamingMipmaps = true; ti.wrapMode = TextureWrapMode.Repeat;
    ti.filterMode = FilterMode.Trilinear; ti.anisoLevel = 8; ti.maxTextureSize = max; ti.textureCompression = TextureImporterCompression.Compressed;
    ti.crunchedCompression = false; ti.isReadable = false; if (a == "Campao_Brilho.png") { ti.alphaSource = TextureImporterAlphaSource.FromInput; ti.alphaIsTransparency = false; }
    ti.SaveAndReimport(); }
  Conf("Grass001_Cor.jpg", TextureImporterType.Default, true, 2048); Conf("Grass001_Normal.jpg", TextureImporterType.NormalMap, false, 2048);
  Conf("Campao_Macro.png", TextureImporterType.Default, false, 1024); Conf("Campao_Brilho.png", TextureImporterType.Default, false, 1024);
  var mac = AssetDatabase.LoadAssetAtPath<Texture2D>(PASTA + "Campao_Macro.png"); var bri = AssetDatabase.LoadAssetAtPath<Texture2D>(PASTA + "Campao_Brilho.png");
  var cor = AssetDatabase.LoadAssetAtPath<Texture2D>(PASTA + "Grass001_Cor.jpg"); var nor = AssetDatabase.LoadAssetAtPath<Texture2D>(PASTA + "Grass001_Normal.jpg");
  if (!mac || !bri || !cor || !nor) return "ERRO: textura não carregou";
  // 4) material
  var mat = AssetDatabase.LoadAssetAtPath<Material>(MAT); var r = go.GetComponent<MeshRenderer>(); if (r.sharedMaterial != mat) return "ERRO: material inesperado";
  mat.SetTexture("_DetailAlbedoMap", mac); mat.SetTexture("_MetallicGlossMap", bri); mat.EnableKeyword("_METALLICSPECGLOSSMAP");
  mat.SetFloat("_Smoothness", 1f); mat.SetFloat("_SmoothnessTextureChannel", 0f); mat.SetFloat("_Metallic", 0f);
  EditorUtility.SetDirty(mat);
  // 5) normais do talude
  var V = m.vertices; var N = m.normals; int cima = 0, baixo = 0; float maxIncl = 0;
  for (int i = 0; i < V.Length; i++) {
    float y = go.transform.TransformPoint(V[i]).y; if (N[i].y >= 0.9999f) continue;
    if (y > 0.4f) { N[i] = Vector3.up; cima++; }
    else { N[i] = Vector3.Lerp(N[i], Vector3.up, 0.6f).normalized; baixo++; }
  }
  for (int i = 0; i < N.Length; i++) maxIncl = Mathf.Max(maxIncl, Vector3.Angle(N[i], Vector3.up));
  m.normals = N; m.RecalculateTangents(); EditorUtility.SetDirty(m);
  AssetDatabase.SaveAssets();
  EditorSceneManager.MarkSceneDirty(go.scene); bool salvou = EditorSceneManager.SaveScene(go.scene);
  sb.AppendLine($"ok: macro {mac.width} {mac.format}, brilho {bri.width} {bri.format}, cor {cor.width} {cor.format}, normal {nor.width} {nor.format}");
  foreach (var a in new[] { "Grass001_Cor.jpg", "Grass001_Normal.jpg", "Campao_Macro.png", "Campao_Brilho.png" }) sb.Append(a + " streaming=" + ((TextureImporter)AssetImporter.GetAtPath(PASTA + a)).streamingMipmaps + "; ");
  sb.AppendLine($"\nnormais: anel de cima {cima} → para cima, anel de baixo {baixo} suavizadas; maior inclinação agora {maxIncl:F1}°; keywords={string.Join(",", mat.shaderKeywords)}; cena salva={salvou}");
  return sb.ToString();
}}
