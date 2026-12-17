// [07/10/2026] Item 8 ("palmeiras com tábuas"): LIB_Palmeira3D_1/2/3 (folhas chapadas de cor lisa) -> palmeira realista da cena
// (malha "Arvores", Palm_Tree_by_00amza: folhas recortadas), mesma posição, giro e ALTURA. Lista as Canteiro_palma para foto.
using UnityEngine; using UnityEditor; using System.Linq;
public static class Script { public static string Run() {
  if (EditorApplication.isPlaying) return "ERRO: em Play";
  var mfs = Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Include, FindObjectsSortMode.None);
  var real = mfs.First(m => m.sharedMesh && m.sharedMesh.name == "Arvores" && m.GetComponent<Renderer>().bounds.size.y > 5); int n = 0;
  foreach (var mf in mfs.Where(m => m.sharedMesh && m.sharedMesh.name.StartsWith("LIB_Palmeira3D")).ToList()) {
    var r = mf.GetComponent<MeshRenderer>(); float h = r.bounds.size.y, y0 = r.bounds.min.y; Undo.RecordObject(mf, "p"); Undo.RecordObject(r, "p"); Undo.RecordObject(mf.transform, "p");
    mf.sharedMesh = real.sharedMesh; r.sharedMaterials = real.GetComponent<MeshRenderer>().sharedMaterials;
    float h2 = r.bounds.size.y; if (h2 > 0.01f) mf.transform.localScale *= h / h2; mf.transform.position += Vector3.up * (y0 - r.bounds.min.y);
    var mc = mf.GetComponent<MeshCollider>(); if (mc) mc.sharedMesh = real.sharedMesh; n++; }
  var cp = mfs.Where(m => m.name.StartsWith("Canteiro_palma")).Take(1).Select(m => m.GetComponent<Renderer>().bounds.center).FirstOrDefault();
  UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(real.gameObject.scene);
  return $"palmeiras trocadas {n}; canteiro_palma em {cp:F1}"; } }
