// [07/10/2026] Casas G28, G122, G75 da Vila: a tampa de cima das paredes coincide com a face de baixo da laje (mesma cota) e,
// onde a laje é recortada (abertura da escada), as duas aparecem juntas = z-fighting. A tampa (escondida na laje) desce 3 cm.
using UnityEngine; using UnityEditor; using System.Linq;
public static class Script { public static string Run() {
  if (EditorApplication.isPlaying) return "ERRO: em Play";
  var s = ""; var mfs = Object.FindObjectsByType<MeshFilter>(FindObjectsSortMode.None);
  foreach (var (lj, pa, cota) in new[] { ("Casa_G122_Laje", "Casa_G122_Paredes_f48989", 5.6f), ("Casa_G75_Laje", "Casa_G75_Paredes_fc7446", 11.6f) }) {
    var L = mfs.First(m => m.name == lj).GetComponent<Renderer>().bounds; var mf = mfs.First(m => m.name == pa);
    var m = Object.Instantiate(mf.sharedMesh); m.name = mf.sharedMesh.name + "_tampa"; var V = m.vertices; var M = mf.transform.localToWorldMatrix; var Mi = mf.transform.worldToLocalMatrix; int n = 0;
    float base_ = cota;                                                   // cota onde coincidem (auditoria)
    for (int i = 0; i < V.Length; i++) { var w = M.MultiplyPoint3x4(V[i]);
      if (Mathf.Abs(w.y - base_) < 0.005f && w.x > L.min.x - 0.01f && w.x < L.max.x + 0.01f && w.z > L.min.z - 0.01f && w.z < L.max.z + 0.01f) { w.y -= 0.03f; V[i] = Mi.MultiplyPoint3x4(w); n++; } }
    m.vertices = V; m.RecalculateBounds();
    var arq = "Assets/PipaVerse/Cenario/ReeloCity/Recortes/" + m.name + ".asset"; if (AssetDatabase.LoadAssetAtPath<Mesh>(arq)) AssetDatabase.DeleteAsset(arq); AssetDatabase.CreateAsset(m, arq);
    var velho = mf.sharedMesh; mf.sharedMesh = m; var mc = mf.GetComponent<MeshCollider>(); if (mc && mc.sharedMesh == velho) mc.sharedMesh = m;
    s += $"{pa}: {n} vértices da tampa -3 cm (laje em {base_:F2}); "; }
  UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
  return s; } }
