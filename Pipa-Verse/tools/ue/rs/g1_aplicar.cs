// G1 (20/10/2026): APLICA o chão de terra com grama rala + capim alto/grama baixa na Laje Nova, numa chamada só (termina salvando a cena).
// 1) backup (cena + LN_piso.mat) em tools/agentes_20-10/G1/antes  2) texturas ambientCG Ground067/Ground003 2K comprimidas + máscara
// 3) LN_piso (topo de Chao_Nivel_Baixo/Patamar_Medio/Patamar_Alto) passa para PipaVerse/ChaoTerraGrama  4) materiais do capim
// 5) instâncias do plano (G1/dados/plano.bin) assentadas por raio: só onde o 1º objeto atingido é o topo do chão LN (nunca rua, calçada,
//    escada, praça, casa)  6) objeto ReeloCityBairros/Bairro_LajeNova/Vegetacao_Chao_G1 com VegetacaoChao  7) SaveScene.
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.IO; using System.Collections.Generic;
public static class Script {
  const string V = "Assets/PipaVerse/Cenario/ReeloCity/Vegetacao_G1/";
  const string G = "D:/Pipa Verse/Pipa-Verse/tools/agentes_20-10/G1/";
  const string TX = "D:/Pipa Verse/Pipa-Verse/Texturas gratuitas/ambientcg_chao/";
  static Texture2D Tex(string origem, string nome, bool cor, bool normal, int max, bool comprimir = true) {
    Directory.CreateDirectory(V + "Texturas"); var dst = V + "Texturas/" + nome; File.Copy(origem, dst, true);
    AssetDatabase.ImportAsset(dst, ImportAssetOptions.ForceSynchronousImport);
    var ti = (TextureImporter)AssetImporter.GetAtPath(dst);
    ti.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default; ti.sRGBTexture = cor; ti.maxTextureSize = max;
    ti.textureCompression = comprimir ? TextureImporterCompression.Compressed : TextureImporterCompression.Uncompressed; ti.crunchedCompression = false;
    ti.mipmapEnabled = true; ti.anisoLevel = 4; ti.isReadable = false; ti.wrapMode = comprimir ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
    if (!comprimir) ti.npotScale = TextureImporterNPOTScale.None;
    ti.SaveAndReimport();
    return AssetDatabase.LoadAssetAtPath<Texture2D>(dst);
  }
  public static string Run() {
    if (EditorApplication.isPlaying || EditorApplication.isCompiling) return "ERRO: em Play/compilando";
    var chaoSh = Shader.Find("PipaVerse/ChaoTerraGrama"); var capSh = Shader.Find("PipaVerse/CapimVento");
    if (!chaoSh || !capSh) return "ERRO: shaders não importados";
    var tipoComp = System.Type.GetType("PipaVerse.VegetacaoChao, Assembly-CSharp"); if (tipoComp == null) return "ERRO: VegetacaoChao não compilado";
    var cena = EditorSceneManager.GetActiveScene(); if (!cena.path.EndsWith("ReeloCity.unity")) return "ERRO: cena ativa " + cena.path;
    // 1) backup
    Directory.CreateDirectory(G + "antes");
    if (!File.Exists(G + "antes/ReeloCity_antes_G1.unity")) File.Copy(cena.path, G + "antes/ReeloCity_antes_G1.unity");
    const string PISO = "Assets/PipaVerse/Cenario/ReeloCity/Materiais/LN_piso.mat";
    if (!File.Exists(G + "antes/LN_piso.mat")) File.Copy(PISO, G + "antes/LN_piso.mat");
    // 2) texturas
    var tc = Tex(TX + "Ground067/Ground067_2K-JPG_Color.jpg", "G1_Terra_Cor.jpg", true, false, 2048);
    var tn = Tex(TX + "Ground067/Ground067_2K-JPG_NormalGL.jpg", "G1_Terra_Normal.jpg", false, true, 2048);
    var tr = Tex(TX + "Ground067/Ground067_2K-JPG_Roughness.jpg", "G1_Terra_Rug.jpg", false, false, 1024);
    var gc = Tex(TX + "Ground003/Ground003_2K-JPG_Color.jpg", "G1_Grama_Cor.jpg", true, false, 2048);
    var gn = Tex(TX + "Ground003/Ground003_2K-JPG_NormalGL.jpg", "G1_Grama_Normal.jpg", false, true, 2048);
    var gr = Tex(TX + "Ground003/Ground003_2K-JPG_Roughness.jpg", "G1_Grama_Rug.jpg", false, false, 1024);
    var mk = Tex(G + "dados/mascara.png", "G1_Mascara_LN.png", false, false, 1024, false);
    // 3) chão
    var piso = AssetDatabase.LoadAssetAtPath<Material>(PISO);
    piso.shader = chaoSh;
    piso.SetTexture("_TerraCor", tc); piso.SetTexture("_TerraN", tn); piso.SetTexture("_TerraR", tr);
    piso.SetTexture("_GramaCor", gc); piso.SetTexture("_GramaN", gn); piso.SetTexture("_GramaR", gr); piso.SetTexture("_Mascara", mk);
    piso.SetColor("_BaseColor", Color.white); piso.SetFloat("_Smoothness", 0f);
    piso.SetVector("_MascaraRet", new Vector4(-185, 205, 350, 240)); piso.SetVector("_Escalas", new Vector4(2.7f, 9.1f, 2.3f, 7.9f));
    piso.SetFloat("_ForcaNormal", 1.0f); piso.SetFloat("_Contraste", 0.5f); piso.SetFloat("_GramaBase", 0.42f);
    EditorUtility.SetDirty(piso);
    // 4) materiais do capim
    Material Mat(string nome, float balanco, float secura, float transl) {
      var cam = V + nome + ".mat"; var m = AssetDatabase.LoadAssetAtPath<Material>(cam);
      if (!m) { m = new Material(capSh) { name = nome }; AssetDatabase.CreateAsset(m, cam); }
      m.shader = capSh; m.enableInstancing = true; m.SetFloat("_Balanco", balanco); m.SetFloat("_Secura", secura); m.SetFloat("_Translucidez", transl);
      EditorUtility.SetDirty(m); return m;
    }
    var mCap = Mat("G1_Capim_Alto", 0.10f, 0.32f, 0.45f);
    var mGra = Mat("G1_Grama_Baixa", 0.012f, 0.22f, 0.35f);
    mGra.SetColor("_VerdeEscuro", new Color(0.10f, 0.15f, 0.045f)); mGra.SetColor("_VerdeClaro", new Color(0.27f, 0.34f, 0.11f)); mGra.SetFloat("_OcBase", 0.45f);
    // 4b) atlas e material dos cartões de cobertura (alpha cutout)
    var atl = V + "Texturas/G1_Atlas_Touceira.png"; File.Copy(G + "dados/G1_Atlas_Touceira.png", atl, true); AssetDatabase.ImportAsset(atl, ImportAssetOptions.ForceSynchronousImport);
    var tia = (TextureImporter)AssetImporter.GetAtPath(atl); tia.textureType = TextureImporterType.Default; tia.sRGBTexture = true; tia.alphaSource = TextureImporterAlphaSource.FromInput;
    tia.alphaIsTransparency = true; tia.mipmapEnabled = true; tia.mipMapsPreserveCoverage = true; tia.alphaTestReferenceValue = 0.42f; tia.maxTextureSize = 2048;
    tia.textureCompression = TextureImporterCompression.Compressed; tia.wrapMode = TextureWrapMode.Clamp; tia.anisoLevel = 4; tia.SaveAndReimport();
    var shC = Shader.Find("PipaVerse/CapimCartao"); if (!shC) return "ERRO: CapimCartao";
    var camC = V + "G1_Cartao_Cobertura.mat"; var mCar = AssetDatabase.LoadAssetAtPath<Material>(camC); if (!mCar) { mCar = new Material(shC) { name = "G1_Cartao_Cobertura" }; AssetDatabase.CreateAsset(mCar, camC); }
    mCar.shader = shC; mCar.enableInstancing = true; mCar.SetTexture("_Atlas", AssetDatabase.LoadAssetAtPath<Texture2D>(atl)); mCar.SetFloat("_Cutoff", 0.42f); mCar.SetFloat("_FimDist", 10f);
    mCar.SetColor("_Tinta", new Color(0.95f, 0.97f, 0.82f)); EditorUtility.SetDirty(mCar);
    // 5) instâncias assentadas por raio
    Physics.SyncTransforms();
    var chaoNomes = new HashSet<string> { "Chao_Nivel_Baixo", "Patamar_Medio", "Patamar_Alto" };
    var b = File.ReadAllBytes(G + "dados/plano.bin"); int n = System.BitConverter.ToInt32(b, 0), p = 4;
    var ms = new MemoryStream(); var w = new BinaryWriter(ms); w.Write(0); int ok = 0; var porTipo = new int[7]; int foraChao = 0, inclinado = 0;
    for (int i = 0; i < n; i++) {
      float x = System.BitConverter.ToSingle(b, p), z = System.BitConverter.ToSingle(b, p + 4), giro = System.BitConverter.ToSingle(b, p + 8), esc = System.BitConverter.ToSingle(b, p + 12);
      int tipo = b[p + 20]; p += 21;
      if (!Physics.Raycast(new Vector3(x, 90, z), Vector3.down, out var h, 200, ~0, QueryTriggerInteraction.Ignore)) { foraChao++; continue; }
      var t = h.collider.transform; if (!chaoNomes.Contains(t.name) || t.parent == null || t.parent.name != "Bairro_LajeNova") { foraChao++; continue; }
      if (h.normal.y < 0.92f) { inclinado++; continue; }
      var mc = h.collider as MeshCollider;
      if (mc && mc.sharedMesh && mc.sharedMesh.subMeshCount > 1 && h.triangleIndex >= 0) { var sm = mc.sharedMesh.GetSubMesh(1); int t3 = h.triangleIndex * 3; if (t3 >= sm.indexStart && t3 < sm.indexStart + sm.indexCount) { foraChao++; continue; } }
      // folga: nada sólido logo acima do tufo (beiral, mureta, carro estacionado...)
      float alt = (tipo < 2 || tipo == 4 ? 0.65f : (tipo >= 5 ? 0.45f : 0.10f)) * esc;
      if (Physics.CheckCapsule(h.point + Vector3.up * 0.12f, h.point + Vector3.up * Mathf.Max(0.13f, alt), tipo < 2 ? 0.10f : (tipo >= 4 ? 0.06f : 0.04f), ~0, QueryTriggerInteraction.Ignore)) { foraChao++; continue; }
      w.Write(x); w.Write(h.point.y - 0.015f); w.Write(z); w.Write(giro); w.Write(esc); w.Write((byte)tipo); ok++; porTipo[tipo]++;
    }
    w.Seek(0, SeekOrigin.Begin); w.Write(ok); w.Flush();
    var camBytes = V + "G1_Vegetacao_LajeNova.bytes"; File.WriteAllBytes(camBytes, ms.ToArray()); AssetDatabase.ImportAsset(camBytes, ImportAssetOptions.ForceSynchronousImport);
    var ta = AssetDatabase.LoadAssetAtPath<TextAsset>(camBytes);
    // 6) objeto na cena
    var ln = GameObject.Find("ReeloCityBairros/Bairro_LajeNova"); if (!ln) return "ERRO: sem Bairro_LajeNova";
    var velho = ln.transform.Find("Vegetacao_Chao_G1"); if (velho) Object.DestroyImmediate(velho.gameObject);
    var go = new GameObject("Vegetacao_Chao_G1"); go.transform.SetParent(ln.transform, false); go.transform.localPosition = Vector3.zero;
    go.transform.position = Vector3.zero; go.transform.rotation = Quaternion.identity;
    var comp = (PipaVerse.VegetacaoChao)go.AddComponent(tipoComp);
    Mesh L(string nm) => AssetDatabase.LoadAssetAtPath<Mesh>(V + "Malhas/" + nm + ".asset");
    comp.enabled = false;
    comp.Tipos = new[] {
      new PipaVerse.VegetacaoChao.Tipo { Nome = "Capim A (com semente)", Perto = L("G1_CapimA_perto"), Longe = L("G1_CapimA_longe"), Material = mCap, Alto = true },
      new PipaVerse.VegetacaoChao.Tipo { Nome = "Capim B (folha larga)", Perto = L("G1_CapimB_perto"), Longe = L("G1_CapimB_longe"), Material = mCap, Alto = true },
      new PipaVerse.VegetacaoChao.Tipo { Nome = "Grama baixa C", Perto = L("G1_GramaC_perto"), Longe = L("G1_GramaC_longe"), Material = mGra, Alto = false },
      new PipaVerse.VegetacaoChao.Tipo { Nome = "Grama baixa D", Perto = L("G1_GramaD_perto"), Longe = L("G1_GramaD_longe"), Material = mGra, Alto = false },
      new PipaVerse.VegetacaoChao.Tipo { Nome = "Capim baixo (entre aglomerados)", Perto = L("G1_CapimBaixo_perto"), Longe = L("G1_CapimBaixo_longe"), Material = mCap, Alto = false },
      new PipaVerse.VegetacaoChao.Tipo { Nome = "Cartões de cobertura (alpha cutout)", Perto = L("G1_Cartoes_A"), Longe = L("G1_Cartoes_A"), Material = mCar, Alto = false, DistanciaMax = 10f },
      new PipaVerse.VegetacaoChao.Tipo { Nome = "Cartões de cobertura B", Perto = L("G1_Cartoes_B"), Longe = L("G1_Cartoes_B"), Material = mCar, Alto = false, DistanciaMax = 10f },
    };
    foreach (var tp in comp.Tipos) if (!tp.Perto || !tp.Longe) return "ERRO: malha faltando " + tp.Nome;
    comp.Instancias = ta; comp.enabled = true;
    AssetDatabase.SaveAssets();
    EditorSceneManager.MarkSceneDirty(cena);
    bool salvo = EditorSceneManager.SaveScene(cena);
    return $"ok salvo={salvo} instâncias {ok}/{n} (capimA {porTipo[0]}, capimB {porTipo[1]}, gramaC {porTipo[2]}, gramaD {porTipo[3]}, capimBaixo {porTipo[4]}, cartoes {porTipo[5] + porTipo[6]}); fora do chão/obstruído {foraChao}, inclinado {inclinado}";
  }
}
