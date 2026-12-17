// 19/10/2026 (painel fosco, ordem do Eduardo) — FORA DO PLAY. O painel de papelão da parede de pipas da Reelo Pipas divide o
// material MAT_ReeloPipas_Madeira_acm (ACM brilhoso, liso 0,84) com o balcão/prateleiras na mesma malha. Para não mexer no
// resto: cópia da malha SM_Interior_Estrutura_ReeloPipas com os triângulos do painel num submesh próprio + material próprio
// MAT_ReeloPipas_Painel_fosco (liso 0,1, metal 0, especular baixo). Salva no prefab PF_Shop_ReeloPipas (não salva a cena).
using UnityEngine; using UnityEditor; using System.Collections.Generic;
public static class Script {
  const string PREFAB = "Assets/PipaVerse/Environment/Shops/ReeloPipas/Prefabs/PF_Shop_ReeloPipas.prefab";
  const string MALHA = "Assets/PipaVerse/Environment/Shops/ReeloPipas/Models/SM_Interior_Estrutura_ReeloPipas_painel.asset";
  const string MAT = "Assets/PipaVerse/Environment/Shops/ReeloPipas/Materials/MAT_ReeloPipas_Painel_fosco.mat";
  public static string Run() {
    if (EditorApplication.isPlaying) return "RECUSADO: em Play";
    var raiz = PrefabUtility.LoadPrefabContents(PREFAB);
    try {
      MeshFilter mf = null; foreach (var f in raiz.GetComponentsInChildren<MeshFilter>(true)) if (f.name == "SM_Interior_Estrutura_ReeloPipas") mf = f;
      if (mf == null) return "sem SM_Interior_Estrutura_ReeloPipas no prefab";
      var mr = mf.GetComponent<MeshRenderer>(); var mats = mr.sharedMaterials;
      int sub = System.Array.FindIndex(mats, m => m != null && m.name == "MAT_ReeloPipas_Madeira_acm");
      if (sub < 0) return "material Madeira_acm não está nesse renderer";
      if (mf.sharedMesh.name.EndsWith("_painel")) return "já feito antes";
      var m2 = Object.Instantiate(mf.sharedMesh); m2.name = mf.sharedMesh.name + "_painel";
      // caixa do painel no espaço da RAIZ do prefab (no mundo a raiz fica em (25, 0, 55), sem giro): x 29,37..29,87 → 4,37..4,87
      var caixa = new Bounds(new Vector3(4.62f, 1.9f, -1.6f), new Vector3(0.5f, 2.0f, 2.4f));
      var v = m2.vertices; var M = raiz.transform.worldToLocalMatrix * mf.transform.localToWorldMatrix;
      var tri = m2.GetTriangles(sub); var fica = new List<int>(); var painel = new List<int>();
      for (int i = 0; i < tri.Length; i += 3) {
        var c = (M.MultiplyPoint3x4(v[tri[i]]) + M.MultiplyPoint3x4(v[tri[i + 1]]) + M.MultiplyPoint3x4(v[tri[i + 2]])) / 3f;
        (caixa.Contains(c) ? painel : fica).AddRange(new[] { tri[i], tri[i + 1], tri[i + 2] }); }
      if (painel.Count == 0) return "nenhum triângulo do painel na caixa — não mexi";
      int n = m2.subMeshCount; m2.subMeshCount = n + 1;
      m2.SetTriangles(fica, sub); m2.SetTriangles(painel, n); m2.RecalculateBounds();
      AssetDatabase.CreateAsset(m2, MALHA);
      var baseM = mats[sub]; var fosco = new Material(baseM) { name = "MAT_ReeloPipas_Painel_fosco" };
      fosco.SetFloat("_Smoothness", 0.1f); fosco.SetFloat("_Metallic", 0f);
      if (fosco.HasProperty("_SpecularHighlights")) fosco.SetFloat("_SpecularHighlights", 0f);
      fosco.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");
      AssetDatabase.CreateAsset(fosco, MAT);
      mf.sharedMesh = AssetDatabase.LoadAssetAtPath<Mesh>(MALHA);
      var novos = new Material[n + 1]; for (int i = 0; i < n; i++) novos[i] = i < mats.Length ? mats[i] : null; novos[n] = AssetDatabase.LoadAssetAtPath<Material>(MAT);
      mr.sharedMaterials = novos;
      PrefabUtility.SaveAsPrefabAsset(raiz, PREFAB);
      AssetDatabase.SaveAssets();
      // confere a instância da cena
      var inst = GameObject.Find("PF_Shop_ReeloPipas"); string ci = "sem instância";
      if (inst != null) foreach (var f in inst.GetComponentsInChildren<MeshFilter>(true)) if (f.name == "SM_Interior_Estrutura_ReeloPipas") ci = $"instância: malha={f.sharedMesh.name} materiais={f.GetComponent<MeshRenderer>().sharedMaterials.Length}";
      return $"painel: {painel.Count / 3} triângulos para o submesh {n} (fica {fica.Count / 3} na madeira) | {ci}";
    } finally { PrefabUtility.UnloadPrefabContents(raiz); }
  }
}
