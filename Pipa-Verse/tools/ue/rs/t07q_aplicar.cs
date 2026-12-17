// 29/10/2026 desempenho (agente T30), pedido do coordenador. @ARG@ = simular | aplicar. Roda com rs_ms.sh (UnityMeshSimplifier).
// A) Ruas LN_R1 (quarteirões com LODGroup do gerador R1, LOD0/1/2 já prontos): os quarteirões têm 30–66 m e ficavam em LOD0 até ~550 m.
//    Transições pelo tamanho real: LOD0 >= 0,80 da tela, LOD1 >= 0,25, LOD2 até 0,005. Malhas do gerador intactas. Q1_4/Q1_5 (T03/T25) ficam de fora.
// B) RE_Postes (857 postes, 7 peças cada, sem LOD): LODGroup por poste. LOD0 = as 7 peças até 12 % da tela; LOD1 = as peças juntadas numa
//    malha só por tipo de poste (1 submalha por material), simplificada a 40 % com curvatura preservada, até 4 %; abaixo disso o poste
//    tem menos de 2 px de largura e some. LuzLED e colisores intactos.
// C) Estatua_Digo (701.732 tris, 43 m, sem LOD): LOD1 30 % e LOD2 8 % (silhueta/bordas preservadas). LOD0 >= 0,60, LOD1 >= 0,20, LOD2 até 0,01.
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using UnityMeshSimplifier; using System.Linq; using System.Text; using System.Collections.Generic;
public static class Script {
  const string DIR = "Assets/PipaVerse/Cenario/CasasNovas/LOD_T30";
  static long T(Mesh m) { long t = 0; for (int s = 0; s < m.subMeshCount; s++) t += m.GetIndexCount(s) / 3; return t; }
  static Mesh Simp(Mesh m, float q, bool bordas, string nome) { var op = SimplificationOptions.Default; op.PreserveBorderEdges = bordas; op.PreserveUVSeamEdges = bordas; op.PreserveSurfaceCurvature = true; op.EnableSmartLink = true;
    var s = new MeshSimplifier(); s.SimplificationOptions = op; s.Initialize(m); s.SimplifyMesh(q); var r = s.ToMesh(); r.name = nome; r.RecalculateBounds(); return r; }
  public static string Run() {
    if (EditorApplication.isPlaying) return "ERRO play";
    bool aplicar = "@ARG@" == "aplicar"; var log = new StringBuilder(); var novas = new List<Mesh>();
    // A) ruas
    int nA = 0; foreach (var lg in GameObject.Find("ReeloCityBairros/MalhaViaria/LN_R1_Ruas").GetComponentsInChildren<LODGroup>()) {
      var nm = lg.gameObject.name; if (nm.EndsWith("Q1_4") || nm.EndsWith("Q1_5")) { log.AppendLine("A pulado (T03/T25): " + nm); continue; }
      var L = lg.GetLODs(); if (L.Length != 3) continue; nA++; if (!aplicar) continue; Undo.RecordObject(lg, "t07q"); L[0].screenRelativeTransitionHeight = 0.80f; L[1].screenRelativeTransitionHeight = 0.25f; L[2].screenRelativeTransitionHeight = 0.005f; lg.SetLODs(L); }
    // B) postes
    int nB = 0; long b0 = 0, b1 = 0; var cache = new Dictionary<string, Mesh>();
    foreach (Transform p in GameObject.Find("ReeloCityBairros/RedeEletrica/RE_Postes").transform) {
      if (p.GetComponent<LODGroup>()) continue; var rs = p.GetComponentsInChildren<MeshRenderer>().Where(r => r.GetComponent<MeshFilter>() && r.GetComponent<MeshFilter>().sharedMesh && (r.transform.parent == p || r.transform == p)).ToArray(); if (rs.Length == 0) continue;   // L08 (02/12/2026): o fuste (renderizador do PRÓPRIO poste, submalha 0 do glTF) entra no LOD; antes ficava fora (grupo 4,35 m, cruzeta solta no médio)
      var w2l = p.worldToLocalMatrix; var mats = new List<Material>(); foreach (var r in rs) foreach (var m in r.sharedMaterials) if (m && !mats.Contains(m)) mats.Add(m);
      var chave = string.Join("|", rs.Select(r => { var M = w2l * r.transform.localToWorldMatrix; return r.GetComponent<MeshFilter>().sharedMesh.name + "@" + string.Join(",", r.sharedMaterials.Select(m => mats.IndexOf(m))) + "@" + string.Join(",", Enumerable.Range(0, 12).Select(i => M[i].ToString("F2"))); }));
      if (!cache.TryGetValue(chave, out var l1)) {
        var cis = new List<CombineInstance>[mats.Count]; for (int i = 0; i < mats.Count; i++) cis[i] = new List<CombineInstance>();
        foreach (var r in rs) { var mm = r.GetComponent<MeshFilter>().sharedMesh; for (int s = 0; s < mm.subMeshCount && s < r.sharedMaterials.Length; s++) { var mt = r.sharedMaterials[s]; if (!mt) continue; cis[mats.IndexOf(mt)].Add(new CombineInstance { mesh = mm, subMeshIndex = s, transform = w2l * r.transform.localToWorldMatrix }); } }
        var partes = new List<CombineInstance>(); foreach (var lst in cis) { var pm = new Mesh(); pm.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32; pm.CombineMeshes(lst.ToArray(), true, true); partes.Add(new CombineInstance { mesh = pm, transform = Matrix4x4.identity }); }
        var junto = new Mesh(); junto.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32; junto.CombineMeshes(partes.ToArray(), false, false);
        l1 = Simp(junto, 0.4f, false, "Poste_LOD1_T30_" + cache.Count); cache[chave] = l1; novas.Add(l1); log.AppendLine($"B tipo {cache.Count}: {rs.Length} peças {T(junto)} tris -> LOD1 {T(l1)} ({p.name})");
        foreach (var pp in partes) Object.DestroyImmediate(pp.mesh); Object.DestroyImmediate(junto); }
      nB++; b0 += rs.Sum(r => T(r.GetComponent<MeshFilter>().sharedMesh)); b1 += T(l1);
      if (!aplicar) continue;
      var go = new GameObject("LOD1_T30"); Undo.RegisterCreatedObjectUndo(go, "t07q"); go.transform.SetParent(p, false); go.layer = rs[0].gameObject.layer; GameObjectUtility.SetStaticEditorFlags(go, GameObjectUtility.GetStaticEditorFlags(rs[0].gameObject));
      go.AddComponent<MeshFilter>().sharedMesh = l1; var nr = go.AddComponent<MeshRenderer>(); nr.sharedMaterials = mats.ToArray(); nr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
      var lg = Undo.AddComponent<LODGroup>(p.gameObject); lg.SetLODs(new[] { new LOD(0.12f, rs), new LOD(0.04f, new Renderer[] { nr }) }); lg.RecalculateBounds(); }
    // C) estátua
    var est = GameObject.Find("ReeloCityBairros/Bairro_Arena/Estatua_Digo"); int nC = 0;
    if (est && !est.GetComponent<LODGroup>()) { var r0 = est.GetComponent<MeshRenderer>(); var m0 = est.GetComponent<MeshFilter>().sharedMesh;
      var m1 = Simp(m0, 0.30f, true, m0.name + "_LOD1_T30"); var m2 = Simp(m0, 0.08f, true, m0.name + "_LOD2_T30"); novas.Add(m1); novas.Add(m2); nC = 1; log.AppendLine($"C estátua {T(m0)} -> LOD1 {T(m1)} -> LOD2 {T(m2)}");
      if (aplicar) { Renderer Filho(string n, Mesh m) { var g = new GameObject(n); Undo.RegisterCreatedObjectUndo(g, "t07q"); g.transform.SetParent(est.transform, false); g.layer = est.layer; GameObjectUtility.SetStaticEditorFlags(g, GameObjectUtility.GetStaticEditorFlags(est));
          g.AddComponent<MeshFilter>().sharedMesh = m; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterials = r0.sharedMaterials; r.shadowCastingMode = r0.shadowCastingMode; return r; }
        var r1 = Filho("Estatua_Digo_LOD1", m1); var r2 = Filho("Estatua_Digo_LOD2", m2);
        var lg = Undo.AddComponent<LODGroup>(est); lg.SetLODs(new[] { new LOD(0.60f, new Renderer[] { r0 }), new LOD(0.20f, new Renderer[] { r1 }), new LOD(0.01f, new Renderer[] { r2 }) }); lg.RecalculateBounds(); } }
    var cab = $"modo={(aplicar ? "APLICAR" : "simular")} ruas_quarteiroes={nA} postes={nB} tipos_poste={cache.Count} postes_tris {b0:N0} -> LOD1 {b1:N0} estatua={nC}";
    if (aplicar) { var cam = DIR + "/cidade_lod_t30.asset"; AssetDatabase.CreateAsset(novas[0], cam); for (int k = 1; k < novas.Count; k++) AssetDatabase.AddObjectToAsset(novas[k], cam); AssetDatabase.SaveAssets();
      var sc = EditorSceneManager.GetActiveScene(); EditorSceneManager.MarkSceneDirty(sc); EditorSceneManager.SaveScene(sc); cab += " SALVO"; }
    else foreach (var m in novas) Object.DestroyImmediate(m);
    System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/agentes_29-10/t07/cidade_lod_" + (aplicar ? "aplicar" : "simular") + ".txt", cab + "\n" + log); return cab; }
}
