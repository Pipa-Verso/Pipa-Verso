using UnityEngine; using UnityEditor; using System.Collections.Generic; using System.Text;
// 18/11/2026 (T5): carretéis de quebrada (latinha, garrafa PET, lata de leite) → Resources/Lojas/Carreteis/carretel_*.prefab.
// Fonte: cenarios/Lojas/Carreteis_Quebrada_APROVAR_2026-11-18.blend → tools/pedidos_2026-11-18/t5/glb/*.glb, copiados para
// Assets/PipaVerse/FonteGlb/Lojas/Carreteis. O prefab: raiz = corpo (submalhas sem a linha), filho "linha" = linha enrolada.
// Madeira e linha = os MESMOS materiais do carretel_manivela aprovado; os outros viram URP/Lit (textura extraída em PNG).
// Malha no mesmo referencial do carretel_manivela (confere: o toco do eixo e a manivela batem com os dele). Só fora do Play.
public static class Script {
  const string FONTE = "Assets/PipaVerse/FonteGlb/Lojas/Carreteis/";
  const string DEST = "Assets/PipaVerse/Lojas/Carreteis/";
  const string RES = "Assets/PipaVerse/Resources/Lojas/Carreteis/";
  static readonly string[] Nomes = { "carretel_latinha", "carretel_pet", "carretel_lata" };

  static Texture2D Png(Texture t, string nome) {
    if (t == null) return null;
    var p = DEST + "tex/" + nome + ".png";
    var rt = RenderTexture.GetTemporary(t.width, t.height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
    Graphics.Blit(t, rt); var ant = RenderTexture.active; RenderTexture.active = rt;
    var tx = new Texture2D(t.width, t.height, TextureFormat.RGBA32, false); tx.ReadPixels(new Rect(0, 0, t.width, t.height), 0, 0); tx.Apply();
    RenderTexture.active = ant; RenderTexture.ReleaseTemporary(rt);
    System.IO.File.WriteAllBytes(p, tx.EncodeToPNG()); Object.DestroyImmediate(tx);
    AssetDatabase.ImportAsset(p);
    var imp = (TextureImporter)AssetImporter.GetAtPath(p); imp.maxTextureSize = 256; imp.mipmapEnabled = true; imp.SaveAndReimport();
    return AssetDatabase.LoadAssetAtPath<Texture2D>(p);
  }

  static Material Urp(Material g, string nome) {
    var p = DEST + nome + ".mat"; var m = AssetDatabase.LoadAssetAtPath<Material>(p);
    if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, p); }
    Color cor = g.HasProperty("baseColorFactor") ? g.GetColor("baseColorFactor") : g.HasProperty("_BaseColor") ? g.GetColor("_BaseColor") : Color.white;
    float metal = g.HasProperty("metallicFactor") ? g.GetFloat("metallicFactor") : 0f;
    float rug = g.HasProperty("roughnessFactor") ? g.GetFloat("roughnessFactor") : 0.5f;
    Texture tex = g.HasProperty("baseColorTexture") ? g.GetTexture("baseColorTexture") : null;
    m.SetColor("_BaseColor", cor); m.SetFloat("_Metallic", metal); m.SetFloat("_Smoothness", 1f - rug);
    m.SetTexture("_BaseMap", tex != null ? Png(tex, nome) : null);
    bool transp = cor.a < 0.99f;
    m.SetFloat("_Surface", transp ? 1 : 0); m.SetFloat("_Blend", 0);
    m.SetFloat("_SrcBlend", transp ? (float)UnityEngine.Rendering.BlendMode.SrcAlpha : 1f);
    m.SetFloat("_DstBlend", transp ? (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha : 0f);
    m.SetFloat("_ZWrite", transp ? 0 : 1); m.SetFloat("_Cull", 2);
    if (transp) { m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); m.renderQueue = 3000; m.SetOverrideTag("RenderType", "Transparent"); }
    else { m.DisableKeyword("_SURFACE_TYPE_TRANSPARENT"); m.renderQueue = -1; m.SetOverrideTag("RenderType", "Opaque"); }
    EditorUtility.SetDirty(m); return m;
  }

  /// <summary>Malha só com as submalhas pedidas, vértices no referencial da raiz do glb.</summary>
  static Mesh Parte(Mesh src, Matrix4x4 M, int[] subs, string nome) {
    var vs = src.vertices; var ns = src.normals; var uv = src.uv;
    var mapa = new Dictionary<int, int>(); var nv = new List<Vector3>(); var nn = new List<Vector3>(); var nu = new List<Vector2>();
    var m = new Mesh { name = nome };
    var tris = new List<int[]>();
    foreach (var s in subs) {
      var t = src.GetTriangles(s); var o = new int[t.Length];
      for (int i = 0; i < t.Length; i++) {
        if (!mapa.TryGetValue(t[i], out int k)) { k = nv.Count; mapa[t[i]] = k; nv.Add(M.MultiplyPoint3x4(vs[t[i]])); nn.Add(M.MultiplyVector(ns[t[i]]).normalized); nu.Add(uv.Length > 0 ? uv[t[i]] : Vector2.zero); }
        o[i] = k;
      }
      tris.Add(o);
    }
    m.SetVertices(nv); m.SetNormals(nn); m.SetUVs(0, nu); m.subMeshCount = tris.Count;
    for (int i = 0; i < tris.Count; i++) m.SetTriangles(tris[i], i);
    m.RecalculateBounds(); m.RecalculateTangents(); m.UploadMeshData(false);
    return m;
  }

  public static string Run() {
    if (EditorApplication.isPlaying) return "em Play: nada feito";
    System.IO.Directory.CreateDirectory(FONTE); System.IO.Directory.CreateDirectory(DEST + "tex"); System.IO.Directory.CreateDirectory(RES);
    foreach (var n in Nomes) System.IO.File.Copy("D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-18/t5/glb/" + n + ".glb", FONTE + n + ".glb", true);
    AssetDatabase.Refresh();
    var man = Resources.Load<GameObject>("CarretelManivela/carretel_manivela");
    var manMats = man.GetComponent<MeshRenderer>().sharedMaterials; var manMesh = man.GetComponent<MeshFilter>().sharedMesh;
    var sb = new StringBuilder($"manivela bounds {manMesh.bounds.min:F4}..{manMesh.bounds.max:F4}\n");
    foreach (var nome in Nomes) {
      var glb = AssetDatabase.LoadAssetAtPath<GameObject>(FONTE + nome + ".glb");
      if (glb == null) { sb.Append(nome + ": glb não importou\n"); continue; }
      var inst = (GameObject)Object.Instantiate(glb);
      // o glTFast divide a malha por material (um MeshRenderer por primitiva): junta o corpo (uma submalha por material) e separa a linha
      var corpo = new List<CombineInstance>(); var mats = new List<Material>(); var lin = new List<CombineInstance>();
      foreach (var mfx in inst.GetComponentsInChildren<MeshFilter>()) {
        var mrx = mfx.GetComponent<MeshRenderer>(); var M = inst.transform.worldToLocalMatrix * mfx.transform.localToWorldMatrix;
        for (int s = 0; s < mfx.sharedMesh.subMeshCount; s++) {
          var gmat = mrx.sharedMaterials[Mathf.Min(s, mrx.sharedMaterials.Length - 1)];
          var ci = new CombineInstance { mesh = mfx.sharedMesh, subMeshIndex = s, transform = M };
          string mn = gmat != null ? gmat.name : "";
          if (mn.Contains("linha")) { lin.Add(ci); continue; }
          corpo.Add(ci);
          mats.Add(mn.Contains("madeira") ? manMats[0] : Urp(gmat, mn.Replace("t5_", "carretel_").Replace(".", "_").Replace(" ", "_")));
        }
      }
      var mc = new Mesh { name = nome + "_corpo" }; mc.CombineMeshes(corpo.ToArray(), false, true);
      var ml = new Mesh { name = nome + "_linha" }; ml.CombineMeshes(lin.ToArray(), true, true);
      mc.RecalculateBounds(); ml.RecalculateBounds();
      AssetDatabase.CreateAsset(mc, DEST + nome + "_corpo.asset"); AssetDatabase.CreateAsset(ml, DEST + nome + "_linha.asset");
      Object.DestroyImmediate(inst);
      var g = new GameObject(nome);
      g.AddComponent<MeshFilter>().sharedMesh = mc; g.AddComponent<MeshRenderer>().sharedMaterials = mats.ToArray();
      var l = new GameObject("linha"); l.transform.SetParent(g.transform, false);
      l.AddComponent<MeshFilter>().sharedMesh = ml; l.AddComponent<MeshRenderer>().sharedMaterial = manMats[1];
      PrefabUtility.SaveAsPrefabAsset(g, RES + nome + ".prefab"); Object.DestroyImmediate(g);
      sb.Append($"{nome}: corpo {mc.triangles.Length / 3} tris ({mc.subMeshCount} sub) {mc.bounds.min:F4}..{mc.bounds.max:F4}; linha {ml.triangles.Length / 3} tris\n");
    }
    AssetDatabase.SaveAssets();
    return sb.ToString();
  }
}
