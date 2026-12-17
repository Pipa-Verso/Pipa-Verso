// 29/10/2026 T07 desempenho (agente T30). @ARG@ = simular | aplicar.   Roda com rs_ms.sh (precisa do UnityMeshSimplifier).
// 1) SEM PERDA no LOD0: malhas pesadas das casas da Praça recebem a versão "lossless" do UnityMeshSimplifier (só tira vértice de erro zero,
//    bordas, costuras de UV e curvatura preservadas): Praca_Casa1_Fer_forgé 61.877 -> 35.564; Praca_Casa2 Material.023/PLASTIC/020/021/002.
// 2) LOD do MEIO na Praca_Casa1 (LOD0 até 45 % da tela; meio até 22 %; LOD1 antigo depois): Concrete e Fer_forgé a 50 % com silhueta preservada,
//    as peças leves continuam as do LOD0 (o mesmo renderer nos dois níveis).
// 3) Favela (CasaFavela_LN_*): LOD1/LOD2 já existentes entram mais cedo (0,30 -> 0,45 e 0,10 -> 0,15).
// Mexe só nas casas (CasasNovas/Quadras, Quadras_T07, Praca, LajeNova_Favela). Termina com SaveScene. Cópia da cena antes (feita fora).
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using UnityMeshSimplifier; using System.Linq; using System.Text; using System.Collections.Generic;
public static class Script {
  const string DIR = "Assets/PipaVerse/Cenario/CasasNovas/LOD_T30";
  static readonly HashSet<string> SEM_PERDA = new HashSet<string> { "Praca_Casa1_Fer_forgé", "Praca_Casa2_Material.023", "Praca_Casa2_PLASTIC", "Praca_Casa2_Material.020", "Praca_Casa2_Material.021", "Praca_Casa2_Material.002" };
  static readonly HashSet<string> MEIO = new HashSet<string> { "Praca_Casa1_Concrete", "Praca_Casa1_Fer_forgé" };
  static SimplificationOptions Op() { var op = SimplificationOptions.Default; op.PreserveBorderEdges = true; op.PreserveUVSeamEdges = true; op.PreserveSurfaceCurvature = true; op.EnableSmartLink = true; return op; }
  static Mesh Simp(Mesh m, float q, string suf) { var s = new MeshSimplifier(); s.SimplificationOptions = Op(); s.Initialize(m); if (q >= 1f) s.SimplifyMeshLossless(); else s.SimplifyMesh(q); var r = s.ToMesh(); r.name = m.name + suf; r.RecalculateBounds(); return r; }
  static int T(Mesh m) { int t = 0; for (int i = 0; i < m.subMeshCount; i++) t += (int)m.GetIndexCount(i) / 3; return t; }
  static string Base(Mesh m) => System.Text.RegularExpressions.Regex.Replace(m.name, @"(_T30(sp|meio))+$", "");
  public static string Run() {
    if (EditorApplication.isPlaying) return "ERRO play";
    bool aplicar = "aplicar" == "aplicar"; var log = new StringBuilder();
    var semPerda = new Dictionary<Mesh, Mesh>(); var meio = new Dictionary<Mesh, Mesh>(); var novas = new List<Mesh>();
    int nSp = 0, nMeio = 0, nFav = 0; long antes0 = 0, depois0 = 0;
    foreach (var gp in new[] { "ReeloCityBairros/CasasNovas/Quadras", "ReeloCityBairros/CasasNovas/Quadras_T07", "ReeloCityBairros/CasasNovas/Praca", "ReeloCityBairros/CasasNovas/LajeNova_Favela" }) {
      var g = GameObject.Find(gp); if (!g) continue;
      foreach (Transform u in g.transform) {
        var lg = u.GetComponentInChildren<LODGroup>(); if (!lg) continue; var L = lg.GetLODs(); if (L.Length < 2) continue;
        if (u.name.StartsWith("CasaFavela_LN_")) { // 3) favela: transições mais cedo
          if (L.Length >= 3 && L[0].screenRelativeTransitionHeight < 0.449f) { nFav++; if (aplicar) { Undo.RecordObject(lg, "t07p"); L[0].screenRelativeTransitionHeight = 0.45f; L[1].screenRelativeTransitionHeight = 0.15f; lg.SetLODs(L); } }
          continue; }
        bool praca1 = u.name.Contains("Praca_Casa1"); var r0 = L[0].renderers.Where(r => r).ToArray();
        foreach (var r in r0) { var mf = r.GetComponent<MeshFilter>(); if (!mf || !mf.sharedMesh) continue; var src = mf.sharedMesh; antes0 += T(src);
          if (SEM_PERDA.Contains(Base(src)) && !src.name.EndsWith("_T30sp")) {
            if (!semPerda.TryGetValue(src, out var sp)) { sp = Simp(src, 1f, "_T30sp"); semPerda[src] = sp; novas.Add(sp); log.AppendLine($"SEM_PERDA {src.name} {T(src)} -> {T(sp)}"); }
            nSp++; depois0 += T(sp); if (aplicar) { Undo.RecordObject(mf, "t07p"); mf.sharedMesh = sp; } }
          else depois0 += T(src); }
        if (!praca1 || L.Length != 2 || lg.transform.Find("LOD_meio")) continue;
        // 2) LOD do meio
        var meioRends = new List<Renderer>(); GameObject raiz = null;
        foreach (var r in r0) { var mf = r.GetComponent<MeshFilter>(); if (!mf || !mf.sharedMesh) continue; var orig = semPerda.FirstOrDefault(kv => kv.Value == mf.sharedMesh).Key ?? mf.sharedMesh; // simplifica a partir do original
          if (!MEIO.Contains(Base(orig))) { meioRends.Add(r); continue; }
          if (!meio.TryGetValue(orig, out var mm)) { mm = Simp(orig, Base(orig).Contains("Fer_forg") ? 0.3f : 0.5f, "_T30meio"); meio[orig] = mm; novas.Add(mm); log.AppendLine($"MEIO {orig.name} {T(orig)} -> {T(mm)}"); }
          if (!aplicar) continue;
          if (raiz == null) { raiz = new GameObject("LOD_meio"); Undo.RegisterCreatedObjectUndo(raiz, "t07p"); raiz.transform.SetParent(lg.transform, false); GameObjectUtility.SetStaticEditorFlags(raiz, GameObjectUtility.GetStaticEditorFlags(r.gameObject)); raiz.layer = r.gameObject.layer; }
          var go = new GameObject(r.name + "_meio"); go.transform.SetParent(raiz.transform, false); go.transform.SetPositionAndRotation(r.transform.position, r.transform.rotation);
          var ls = r.transform.lossyScale; var ps = raiz.transform.lossyScale; go.transform.localScale = new Vector3(ls.x / ps.x, ls.y / ps.y, ls.z / ps.z);
          go.layer = r.gameObject.layer; GameObjectUtility.SetStaticEditorFlags(go, GameObjectUtility.GetStaticEditorFlags(r.gameObject));
          go.AddComponent<MeshFilter>().sharedMesh = mm; var nr = go.AddComponent<MeshRenderer>(); nr.sharedMaterials = r.sharedMaterials; nr.shadowCastingMode = r.shadowCastingMode; nr.receiveShadows = r.receiveShadows;
          meioRends.Add(nr); }
        nMeio++;
        if (aplicar && raiz != null) { Undo.RecordObject(lg, "t07p"); var novo = new[] { new LOD(0.45f, r0), new LOD(0.22f, meioRends.ToArray()), new LOD(L[1].screenRelativeTransitionHeight > 0.02f ? 0.012f : L[1].screenRelativeTransitionHeight, L[1].renderers) };
          novo[2].screenRelativeTransitionHeight = 0.012f; lg.SetLODs(novo); }
      } }
    var cab = $"modo={(aplicar ? "APLICAR" : "simular")} sem_perda_trocas={nSp} casas_com_LOD_meio={nMeio} favela_transicoes={nFav} tris_LOD0_soma {antes0:N0} -> {depois0:N0} malhas_novas={novas.Count}";
    if (aplicar) {
      System.IO.Directory.CreateDirectory("D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/" + DIR);
      var cam = DIR + "/lod_t30.asset"; AssetDatabase.CreateAsset(novas[0], cam); for (int k = 1; k < novas.Count; k++) AssetDatabase.AddObjectToAsset(novas[k], cam); AssetDatabase.SaveAssets();
      var sc = EditorSceneManager.GetActiveScene(); EditorSceneManager.MarkSceneDirty(sc); EditorSceneManager.SaveScene(sc); cab += " SALVO"; }
    else foreach (var m in novas) Object.DestroyImmediate(m);
    System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/agentes_29-10/t07/lod_" + (aplicar ? "aplicar" : "simular") + ".txt", cab + "\n" + log);
    return cab;
  }
}
