// T08 integração 22/10 (aprovado pelo Eduardo 08h) — PASSO 1: importa .glb + texturas, cria materiais URP e prefabs com LODGroup.
// Não mexe na cena. Materiais próprios (texturas PNG comprimidas <=2048, mips, streaming); nenhum material do .glb fica em uso.
using UnityEngine; using UnityEditor; using System.IO; using System.Linq; using System.Collections.Generic; using System.Globalization;
public static class Script {
  const string RAIZ = "D:/Pipa Verse/Pipa-Verse/tools/agentes_21-10/T08_flores_lowpoly/";
  const string DEST = "Assets/PipaVerse/Cenario/PlantasPraca";
  public static string Run() {
    if (EditorApplication.isPlaying || EditorApplication.isCompiling) return "ERRO: play/compilando";
    var log = new System.Text.StringBuilder(); var CI = CultureInfo.InvariantCulture;
    Directory.CreateDirectory(Path.GetFullPath(DEST + "/tex"));
    foreach (var f in Directory.GetFiles(RAIZ + "integracao/glb", "*.glb")) File.Copy(f, Path.GetFullPath(DEST + "/" + Path.GetFileName(f)), true);
    foreach (var f in Directory.GetFiles(RAIZ + "integracao/glb/tex")) File.Copy(f, Path.GetFullPath(DEST + "/tex/" + Path.GetFileName(f)), true);
    AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
    AssetDatabase.StartAssetEditing();
    try {
      foreach (var p in Directory.GetFiles(Path.GetFullPath(DEST + "/tex")).Where(x => !x.EndsWith(".meta"))) {
        var ap = DEST + "/tex/" + Path.GetFileName(p); var ti = (TextureImporter)AssetImporter.GetAtPath(ap); if (ti == null) { log.Append("sem importador " + ap + "; "); continue; }
        bool nor = ap.Contains("_nor") || ap.Contains("Normal"); bool dado = nor || ap.Contains("_arm") || ap.Contains("rough") || ap.Contains("Roughness");
        bool alfa = ap.Contains("_diff") || ap.Contains("_atlas");
        ti.textureType = nor ? TextureImporterType.NormalMap : TextureImporterType.Default; ti.sRGBTexture = !dado;
        ti.alphaSource = alfa ? TextureImporterAlphaSource.FromInput : TextureImporterAlphaSource.None; ti.alphaIsTransparency = alfa;
        ti.mipmapEnabled = true; ti.mipMapsPreserveCoverage = alfa; if (alfa) ti.alphaTestReferenceValue = 0.5f;
        ti.maxTextureSize = 2048; ti.textureCompression = TextureImporterCompression.Compressed; ti.compressionQuality = 50;
        ti.streamingMipmaps = true; ti.wrapMode = ap.Contains("_atlas") ? TextureWrapMode.Clamp : TextureWrapMode.Repeat; ti.anisoLevel = 4; ti.isReadable = false;
        ti.SaveAndReimport(); }
    } finally { AssetDatabase.StopAssetEditing(); }
    Texture2D T(string n) { var t = AssetDatabase.LoadAssetAtPath<Texture2D>(DEST + "/tex/" + n); if (!t) log.Append("FALTA tex " + n + "; "); return t; }
    var lit = Shader.Find("Universal Render Pipeline/Lit");
    Material Mat(string nome, Texture2D cor, Texture2D nor, float liso, bool recorte) {
      var ap = DEST + "/" + nome + ".mat"; var m = AssetDatabase.LoadAssetAtPath<Material>(ap); if (!m) { m = new Material(lit); AssetDatabase.CreateAsset(m, ap); }
      m.shader = lit; m.SetFloat("_Surface", 0); m.SetTexture("_BaseMap", cor); m.SetColor("_BaseColor", Color.white); m.SetFloat("_Smoothness", liso); m.SetFloat("_Metallic", 0);
      if (recorte) { m.SetFloat("_AlphaClip", 1); m.SetFloat("_Cutoff", 0.5f); m.EnableKeyword("_ALPHATEST_ON"); m.SetFloat("_Cull", 0); m.doubleSidedGI = true; m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.AlphaTest; m.SetOverrideTag("RenderType", "TransparentCutout"); }
      else { m.SetFloat("_AlphaClip", 0); m.DisableKeyword("_ALPHATEST_ON"); m.SetFloat("_Cull", 2); m.doubleSidedGI = false; m.renderQueue = -1; m.SetOverrideTag("RenderType", "Opaque"); }
      if (nor) { m.SetTexture("_BumpMap", nor); m.SetFloat("_BumpScale", 1); m.EnableKeyword("_NORMALMAP"); } else { m.SetTexture("_BumpMap", null); m.DisableKeyword("_NORMALMAP"); }
      m.enableInstancing = true; EditorUtility.SetDirty(m); return m; }
    var mats = new Dictionary<string, Material>();
    foreach (var cor in new[] { "vermelha", "rosa", "branca" }) {
      mats["Vinca_" + cor] = Mat("Vinca_" + cor, T("vinca_" + cor + "_diff.png"), T("vinca_nor.png"), 0.35f, true);
      mats["Vinca_" + cor + "_LOD3_mat"] = Mat("Vinca_" + cor + "_impostor", T("Vinca_" + cor + "_LOD3_atlas.png"), null, 0.2f, true); }
    mats["Arbusto_folha"] = Mat("Arbusto_folha", T("arbusto_folha_diff.png"), T("arbusto_folha_nor.png"), 0.3f, true);
    mats["Arbusto_casca"] = Mat("Arbusto_casca", T("Bark012_1K-JPG_Color.jpg"), T("Bark012_1K-JPG_NormalGL.jpg"), 0.15f, false);
    foreach (var a in new[] { "Arbusto_A", "Arbusto_B" }) mats[a + "_LOD3_mat"] = Mat(a + "_impostor", T(a + "_LOD3_atlas.png"), null, 0.2f, true);
    // prefabs: raiz com LODGroup, filhos LOD0..LOD3 (malhas do .glb). Faixas aprovadas (m, FOV 60): Vinca 8/18/35/80, Arbusto 12/25/45/150.
    var faixa = new Dictionary<string, float[]> { { "Vinca", new[] { 8f, 18f, 35f, 80f } }, { "Arbusto", new[] { 12f, 25f, 45f, 150f } } };
    foreach (var nome in new[] { "Vinca_vermelha", "Vinca_rosa", "Vinca_branca", "Arbusto_A", "Arbusto_B" }) {
      var tudo = AssetDatabase.LoadAllAssetsAtPath(DEST + "/" + nome + ".glb");
      var malhas = tudo.OfType<Mesh>().ToList(); var rsGlb = tudo.OfType<GameObject>().SelectMany(g => g.GetComponentsInChildren<MeshRenderer>(true)).Distinct().ToList();
      if (malhas.Count < 4) { log.Append("ERRO " + nome + ": " + malhas.Count + " malhas no glb (" + string.Join(",", tudo.Select(x => x.GetType().Name + ":" + x.name)) + "); "); continue; }
      var raiz = new GameObject(nome); var lods = new LOD[4]; var b = new Bounds(); bool primeiro = true; var tris = new int[4];
      for (int n = 0; n < 4; n++) {
        var me = malhas.FirstOrDefault(x => x.name.StartsWith(nome + "_LOD" + n)) ?? malhas.First(x => x.name.Contains("LOD" + n));
        var r0 = rsGlb.FirstOrDefault(x => x.GetComponent<MeshFilter>() && x.GetComponent<MeshFilter>().sharedMesh == me);
        var go = new GameObject(nome + "_LOD" + n); go.transform.SetParent(raiz.transform, false);
        if (r0) { go.transform.localPosition = r0.transform.localPosition; go.transform.localRotation = r0.transform.localRotation; go.transform.localScale = r0.transform.localScale; }
        go.AddComponent<MeshFilter>().sharedMesh = me; var r = go.AddComponent<MeshRenderer>();
        var nomesMat = r0 ? r0.sharedMaterials.Select(m => m ? m.name : "").ToArray() : new string[0];
        r.sharedMaterials = nomesMat.Select(mn => mats.TryGetValue(mn, out var mm) ? mm : mats.Where(k => mn.StartsWith(k.Key)).Select(k => k.Value).FirstOrDefault()).ToArray();
        if (r.sharedMaterials.Any(m => m == null) || r.sharedMaterials.Length != me.subMeshCount) log.Append("ERRO mat " + nome + " LOD" + n + ": [" + string.Join(",", nomesMat) + "] sub=" + me.subMeshCount + "; ");
        r.shadowCastingMode = n == 3 ? UnityEngine.Rendering.ShadowCastingMode.Off : UnityEngine.Rendering.ShadowCastingMode.On;
        r.receiveShadows = true; r.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.BlendProbes; r.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.BlendProbes;
        var wb = r.bounds; if (n < 3) { if (primeiro) { b = wb; primeiro = false; } else b.Encapsulate(wb); }
        tris[n] = me.triangles.Length / 3; lods[n] = new LOD(0.5f / (n + 1), new Renderer[] { r }); }
      var lg = raiz.AddComponent<LODGroup>(); lg.SetLODs(lods); lg.RecalculateBounds();
      float tam = lg.size; var fx = faixa[nome.StartsWith("Vinca") ? "Vinca" : "Arbusto"];
      for (int n = 0; n < 4; n++) lods[n].screenRelativeTransitionHeight = tam / (2f * fx[n] * Mathf.Tan(30f * Mathf.Deg2Rad));
      lg.SetLODs(lods); lg.fadeMode = LODFadeMode.CrossFade; lg.animateCrossFading = true;
      PrefabUtility.SaveAsPrefabAsset(raiz, DEST + "/" + nome + ".prefab"); Object.DestroyImmediate(raiz);
      log.Append("\n" + nome + ": tam=" + b.size.x.ToString("F2", CI) + "x" + b.size.y.ToString("F2", CI) + "x" + b.size.z.ToString("F2", CI) + " minY=" + b.min.y.ToString("F4", CI) + " centro=(" + b.center.x.ToString("F2", CI) + "," + b.center.z.ToString("F2", CI) + ") tris=" + string.Join("/", tris) + " lgSize=" + tam.ToString("F2", CI) + " LOD%=" + string.Join("/", lods.Select(l => (l.screenRelativeTransitionHeight * 100).ToString("F2", CI))));
    }
    AssetDatabase.SaveAssets();
    return log.ToString();
  }
}
