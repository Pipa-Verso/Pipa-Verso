using UnityEngine; using UnityEditor; using System.Linq;
public static class Script { public static string Run() {
  if (EditorApplication.isPlaying) return "ERRO: em Play";
  var bom = Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Include, FindObjectsSortMode.None).First(f => f.sharedMesh && f.sharedMesh.name == "Arvores");
  var bm = bom.sharedMesh; var bmat = bom.GetComponent<MeshRenderer>().sharedMaterials;
  int n = 0;
  foreach (var f in Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Include, FindObjectsSortMode.None).Where(f => f.sharedMesh && f.sharedMesh.name == "LIB_PalmeiraGLB").ToList()) {
    var r = f.GetComponent<MeshRenderer>(); float hAntes = r.bounds.size.y; float baseY = r.bounds.min.y;
    f.sharedMesh = bm; r.sharedMaterials = bmat;
    var hNovo = r.bounds.size.y; if (hNovo > 0.01f) f.transform.localScale *= hAntes / hNovo;
    f.transform.position += Vector3.up * (baseY - r.bounds.min.y);
    var mc = f.GetComponent<MeshCollider>(); if (mc) mc.sharedMesh = bm; n++;
  }
  // floresta: o modelo LIB_PalmeiraGLB também
  var flo = GameObject.Find("ReeloCityBairros/Floresta").GetComponents<MonoBehaviour>().First(m => m.GetType().Name == "FlorestaReelo");
  var so = new SerializedObject(flo); var pm = so.FindProperty("Modelos"); int nf = 0;
  for (int i = 0; i < pm.arraySize; i++) { var e = pm.GetArrayElementAtIndex(i); var m = e.FindPropertyRelative("Perto").objectReferenceValue as Mesh;
    if (m && m.name == "LIB_PalmeiraGLB") { e.FindPropertyRelative("Perto").objectReferenceValue = bm; e.FindPropertyRelative("Longe").objectReferenceValue = null; var mm = e.FindPropertyRelative("Materiais"); mm.arraySize = bmat.Length; for (int k = 0; k < bmat.Length; k++) mm.GetArrayElementAtIndex(k).objectReferenceValue = bmat[k]; nf++; } }
  so.ApplyModifiedProperties();
  UnityEditor.SceneManagement.EditorSceneManager.SaveScene(bom.gameObject.scene); return $"palmeiras trocadas {n}; floresta {nf}";
} }
