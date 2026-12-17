// [07/10/2026] Itens 8/9, segunda parte:
//  • LIB_Arvore_grande_claro/escuro: a folhagem recortada (Copa_verde texturizada) deixava a copa pelada nessa malha (feita para folha
//    opaca) -> materiais próprios Copa_grande_claro/escuro = cópia de Folhas01 (folhagem densa da LIB_Arvore_grande) tingida.
//    Troca nos renderers da cena e nos modelos da FlorestaReelo.
//  • LIB_ArvoreGLB_1/2 (low-poly escuras, facetadas) na cena -> LIB_ArvoreGLB_3/4 (folha recortada, realistas), mesma posição,
//    rotação e ALTURA (escala ajustada pela altura da malha).
using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic;
public static class Script { public static string Run() {
  if (EditorApplication.isPlaying) return "ERRO: em Play";
  const string M = "Assets/PipaVerse/Cenario/ReeloCity/Materiais/"; var s = "";
  var base_ = AssetDatabase.LoadAssetAtPath<Material>(M + "Folhas01.mat"); var troca = new Dictionary<Material, Material>();
  foreach (var (cv, nome, t) in new[] { ("Copa_verde_claro", "Copa_grande_claro", new Color(1.10f, 1.14f, 0.95f)), ("Copa_verde_escuro", "Copa_grande_escuro", new Color(0.70f, 0.78f, 0.68f)) }) {
    var m = new Material(base_) { name = nome }; m.SetColor("_BaseColor", t); m.SetFloat("_Cull", 0); m.enableInstancing = true;
    var arq = M + nome + ".mat"; if (AssetDatabase.LoadAssetAtPath<Material>(arq)) AssetDatabase.DeleteAsset(arq); AssetDatabase.CreateAsset(m, arq);
    troca[AssetDatabase.LoadAssetAtPath<Material>(M + cv + ".mat")] = m; }
  int nc = 0;
  foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None)) {
    var mf = r.GetComponent<MeshFilter>(); if (!mf || !mf.sharedMesh || !mf.sharedMesh.name.StartsWith("LIB_Arvore_grande_")) continue;
    var ms = r.sharedMaterials; bool mud = false; for (int i = 0; i < ms.Length; i++) if (ms[i] && troca.TryGetValue(ms[i], out var n)) { ms[i] = n; mud = true; }
    if (mud) { Undo.RecordObject(r, "copa"); r.sharedMaterials = ms; nc++; } }
  s += $"copa das grandes na cena: {nc}; ";
  var flo = Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None).First(m => m.GetType().Name == "FlorestaReelo"); var so = new SerializedObject(flo); var mod = so.FindProperty("Modelos"); int nf = 0;
  for (int i = 0; i < mod.arraySize; i++) { var e = mod.GetArrayElementAtIndex(i); var p = e.FindPropertyRelative("Perto").objectReferenceValue as Mesh; if (!p || !p.name.StartsWith("LIB_Arvore_grande_")) continue;
    var mats = e.FindPropertyRelative("Materiais"); for (int k = 0; k < mats.arraySize; k++) { var mm = mats.GetArrayElementAtIndex(k).objectReferenceValue as Material; if (mm && troca.TryGetValue(mm, out var n)) { mats.GetArrayElementAtIndex(k).objectReferenceValue = n; nf++; } } }
  so.ApplyModifiedProperties(); s += $"floresta: {nf} slots; ";
  // GLB_1/2 -> GLB_3/4
  var mfs = Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Include, FindObjectsSortMode.None);
  var m3 = mfs.First(m => m.sharedMesh && m.sharedMesh.name == "LIB_ArvoreGLB_3"); var m4 = mfs.First(m => m.sharedMesh && m.sharedMesh.name == "LIB_ArvoreGLB_4"); int ng = 0;
  foreach (var mf in mfs.Where(m => m.sharedMesh && (m.sharedMesh.name == "LIB_ArvoreGLB_1" || m.sharedMesh.name == "LIB_ArvoreGLB_2")).ToList()) {
    var alvo = mf.sharedMesh.name == "LIB_ArvoreGLB_1" ? m3 : m4; var r = mf.GetComponent<MeshRenderer>();
    float hVelha = r.bounds.size.y; Undo.RecordObject(mf, "glb"); Undo.RecordObject(r, "glb"); Undo.RecordObject(mf.transform, "glb");
    float baseY = r.bounds.min.y;
    mf.sharedMesh = alvo.sharedMesh; r.sharedMaterials = alvo.GetComponent<MeshRenderer>().sharedMaterials;
    float hNova = r.bounds.size.y; if (hNova > 0.01f) mf.transform.localScale *= hVelha / hNova;
    mf.transform.position += Vector3.up * (baseY - r.bounds.min.y);
    var mc = mf.GetComponent<MeshCollider>(); if (mc) mc.sharedMesh = alvo.sharedMesh; ng++; }
  s += $"GLB_1/2 trocadas por GLB_3/4: {ng}";
  AssetDatabase.SaveAssets(); UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(flo.gameObject.scene); return s;
} }
