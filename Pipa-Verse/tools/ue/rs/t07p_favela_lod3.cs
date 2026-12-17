// 29/10/2026 T07 desempenho (agente T30). @ARG@ = simular | aplicar. Roda com rs_ms.sh.
// Casas da favela (CasaFavela_LN_*) vistas de longe (da Vila, a 150–400 m) ainda desenham o LOD2 inteiro (~11 mil tris, ~23 peças).
// Novo LOD3 POR CASA (objeto próprio, mapa por objeto mantido): as peças do LOD2 juntadas numa malha só (1 submalha por material, mesmos
// materiais da casa) e simplificada a 25 % com a curvatura preservada (a 150 m+ a casa tem ~60 px de altura). LOD2 vai até 6 % da altura da tela; LOD3 até 1,2 %.
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using UnityMeshSimplifier; using System.Linq; using System.Text; using System.Collections.Generic;
public static class Script {
  const string DIR = "Assets/PipaVerse/Cenario/CasasNovas/LOD_T30";
  static int T(Mesh m) { int t = 0; for (int i = 0; i < m.subMeshCount; i++) t += (int)m.GetIndexCount(i) / 3; return t; }
  public static string Run() {
    if (EditorApplication.isPlaying) return "ERRO play";
    bool aplicar = "@ARG@" == "aplicar"; var log = new StringBuilder(); var cache = new Dictionary<string, Mesh>(); var novas = new List<Mesh>(); int n = 0; long a2 = 0, a3 = 0;
    foreach (Transform u in GameObject.Find("ReeloCityBairros/CasasNovas/LajeNova_Favela").transform) {
      var lg = u.GetComponentInChildren<LODGroup>(); if (!lg) continue; var L = lg.GetLODs(); if (L.Length != 3) continue;
      var r2 = L[2].renderers.Where(r => r && r.GetComponent<MeshFilter>() && r.GetComponent<MeshFilter>().sharedMesh).ToArray(); if (r2.Length == 0) continue;
      // materiais na ordem de aparição; chave = tipo (malhas) — a geometria é a mesma entre as cores
      var mats = new List<Material>(); foreach (var r in r2) foreach (var m in r.sharedMaterials) if (m && !mats.Contains(m)) mats.Add(m);
      var chave = string.Join("|", r2.Select(r => r.GetComponent<MeshFilter>().sharedMesh.name + "@" + string.Join(",", r.sharedMaterials.Select(m => m ? mats.IndexOf(m) : -1))));
      var raizM = lg.transform.worldToLocalMatrix;
      if (!cache.TryGetValue(chave, out var lod3)) {
        var cis = new List<CombineInstance>[mats.Count]; for (int i = 0; i < mats.Count; i++) cis[i] = new List<CombineInstance>();
        foreach (var r in r2) { var mm = r.GetComponent<MeshFilter>().sharedMesh; for (int s = 0; s < mm.subMeshCount && s < r.sharedMaterials.Length; s++) { var mt = r.sharedMaterials[s]; if (!mt) continue; cis[mats.IndexOf(mt)].Add(new CombineInstance { mesh = mm, subMeshIndex = s, transform = raizM * r.transform.localToWorldMatrix }); } }
        var partes = new List<CombineInstance>(); foreach (var lst in cis) { var p = new Mesh(); p.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32; p.CombineMeshes(lst.ToArray(), true, true); partes.Add(new CombineInstance { mesh = p, transform = Matrix4x4.identity }); }
        var junto = new Mesh(); junto.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32; junto.CombineMeshes(partes.ToArray(), false, false);
        var op = SimplificationOptions.Default; op.PreserveBorderEdges = false; op.PreserveUVSeamEdges = false; op.PreserveSurfaceCurvature = true; op.EnableSmartLink = true;
        var s2 = new MeshSimplifier(); s2.SimplificationOptions = op; s2.Initialize(junto); s2.SimplifyMesh(0.25f); lod3 = s2.ToMesh(); lod3.name = "Favela_LOD3_T30_" + cache.Count; lod3.RecalculateBounds();
        cache[chave] = lod3; novas.Add(lod3); log.AppendLine($"{lod3.name}: LOD2 {T(junto)} tris em {r2.Length} peças -> LOD3 {T(lod3)} tris, {mats.Count} submalhas ({u.name})");
        foreach (var p in partes) Object.DestroyImmediate(p.mesh); Object.DestroyImmediate(junto); }
      n++; a2 += r2.Sum(r => (long)T(r.GetComponent<MeshFilter>().sharedMesh)); a3 += T(lod3);
      if (!aplicar || lg.transform.Find("LOD3_T30")) continue;
      var go = new GameObject("LOD3_T30"); Undo.RegisterCreatedObjectUndo(go, "t07p"); go.transform.SetParent(lg.transform, false); go.layer = r2[0].gameObject.layer; GameObjectUtility.SetStaticEditorFlags(go, GameObjectUtility.GetStaticEditorFlags(r2[0].gameObject));
      go.AddComponent<MeshFilter>().sharedMesh = lod3; var nr = go.AddComponent<MeshRenderer>(); nr.sharedMaterials = mats.ToArray(); nr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
      Undo.RecordObject(lg, "t07p"); var novo = new[] { L[0], L[1], new LOD(0.06f, L[2].renderers), new LOD(0.012f, new Renderer[] { nr }) }; novo[0].screenRelativeTransitionHeight = L[0].screenRelativeTransitionHeight; novo[1].screenRelativeTransitionHeight = L[1].screenRelativeTransitionHeight; lg.SetLODs(novo);
    }
    var cab = $"modo={(aplicar ? "APLICAR" : "simular")} casas={n} tipos={cache.Count} tris_longe LOD2 {a2:N0} -> LOD3 {a3:N0}";
    if (aplicar) { var cam = DIR + "/favela_lod3_t30.asset"; AssetDatabase.CreateAsset(novas[0], cam); for (int k = 1; k < novas.Count; k++) AssetDatabase.AddObjectToAsset(novas[k], cam); AssetDatabase.SaveAssets();
      var sc = EditorSceneManager.GetActiveScene(); EditorSceneManager.MarkSceneDirty(sc); EditorSceneManager.SaveScene(sc); cab += " SALVO"; }
    else foreach (var m in novas) Object.DestroyImmediate(m);
    System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/agentes_29-10/t07/favela_lod3_" + (aplicar ? "aplicar" : "simular") + ".txt", cab + "\n" + log); return cab; }
}
