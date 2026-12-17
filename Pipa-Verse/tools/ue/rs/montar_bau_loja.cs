using UnityEngine; using UnityEditor;
// 19/10/2026: baú da loja (aprovado no Blender: cenarios/Lojas/Bau_Loja_APROVADO_2026-10-19.blend) → prefab em Resources/Lojas/Bau_Loja.
// Pré-requisito: Bau_Loja.glb e tex/*.jpg copiados para Assets/PipaVerse/Lojas/Bau. Materiais URP/Lit com as texturas PBR e os
// tons do Blender (o glTF não leva o tom multiplicado do ferro e do latão). Só fora do Play.
public static class Script {
  const string D = "Assets/PipaVerse/Lojas/Bau/";
  static Texture2D T(string n, bool normal) {
    var p = D + "tex/" + n; var imp = (TextureImporter)AssetImporter.GetAtPath(p);
    if (imp != null && normal && imp.textureType != TextureImporterType.NormalMap) { imp.textureType = TextureImporterType.NormalMap; imp.SaveAndReimport(); }
    return AssetDatabase.LoadAssetAtPath<Texture2D>(p);
  }
  static Material M(string nome, string cor, string nor, Color tom, float metal, float liso, float tiling) {
    var p = D + nome + ".mat"; var m = AssetDatabase.LoadAssetAtPath<Material>(p);
    if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, p); }
    if (cor != null) { m.SetTexture("_BaseMap", T(cor, false)); m.SetTextureScale("_BaseMap", Vector2.one * tiling); }
    if (nor != null) { m.SetTexture("_BumpMap", T(nor, true)); m.EnableKeyword("_NORMALMAP"); }
    m.SetColor("_BaseColor", tom); m.SetFloat("_Metallic", metal); m.SetFloat("_Smoothness", liso);
    EditorUtility.SetDirty(m); return m;
  }
  public static string Run() {
    if (EditorApplication.isPlaying) return "em Play: nada feito";
    AssetDatabase.Refresh();
    var madeira = M("Bau_Loja_Madeira", "madeira_cor.jpg", "madeira_normal.jpg", new Color(1.3f, 1.22f, 1.15f), 0f, 0.42f, 1f);   // o palco da vitrine não tem reflexo de ambiente: um pouco mais clara
    var ferro = M("Bau_Loja_Ferro", "ferro_cor.jpg", "ferro_normal.jpg", new Color(0.58f, 0.57f, 0.56f), 0.65f, 0.5f, 2f);
    var latao = M("Bau_Loja_Latao", "latao_cor.jpg", "latao_normal.jpg", new Color(1.15f, 0.86f, 0.42f), 0.8f, 0.62f, 3f);
    var escuro = M("Bau_Loja_Fundo", null, null, new Color(0.01f, 0.01f, 0.01f), 0f, 0.1f, 1f);
    var glb = AssetDatabase.LoadAssetAtPath<GameObject>(D + "Bau_Loja.glb");
    if (glb == null) return "glb não importado";
    var g = (GameObject)Object.Instantiate(glb); g.name = "Bau_Loja";
    int n = 0;
    foreach (var r in g.GetComponentsInChildren<Renderer>(true)) {
      string s = r.name; var t = r.transform; while (t.parent != null && t.parent != g.transform) { t = t.parent; s = t.name + "/" + s; }
      Material m = s.Contains("Tabua") || s.Contains("Aduela") || s.Contains("Tampo") || s.StartsWith("Fundo") ? madeira
        : s.Contains("Fechadura_buraco") || s.Contains("Interior_escuro") ? escuro
        : s.Contains("Fechadura_espelho") || s.Contains("Lingueta") || s.Contains("Canto_tampa") || s.Contains("Rebite_fech") || s.Contains("Rebite_ct") ? latao
        : ferro;
      var mats = r.sharedMaterials; for (int i = 0; i < mats.Length; i++) mats[i] = m; r.sharedMaterials = mats;
      r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On; n++;
    }
    System.IO.Directory.CreateDirectory("Assets/PipaVerse/Resources/Lojas");
    PrefabUtility.SaveAsPrefabAsset(g, "Assets/PipaVerse/Resources/Lojas/Bau_Loja.prefab");
    Object.DestroyImmediate(g);
    AssetDatabase.SaveAssets();
    return $"prefab salvo: {n} renderers";
  }
}
