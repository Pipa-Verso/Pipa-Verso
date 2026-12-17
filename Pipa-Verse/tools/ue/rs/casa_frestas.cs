using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine; using System.Linq; using System.Collections.Generic;
// 16/10/2026: o "Preenchimento_frestas" (tapa-frestas da cidade, uma malha só) tinha pedaços na porta antiga da G131 que agora
// invadem o vão do portão da garagem. Cópia da malha sem os triângulos dentro do vão (a malha original fica intacta).
public static class Script { public static string Run() {
  if (EditorApplication.isPlaying) return "em Play";
  var vao = new Bounds(); vao.SetMinMax(new Vector3(-40.86f, -0.2f, 54.2f), new Vector3(-38.51f, 2.15f, 55.7f));
  string s = "";
  foreach (var mf in Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Include, FindObjectsSortMode.None).Where(m => m.name.StartsWith("Preenchimento_frestas")))
  {
    var r = mf.GetComponent<Renderer>(); if (r == null || !r.bounds.Intersects(vao)) continue;
    var orig = mf.sharedMesh; var vs = orig.vertices; var m = Object.Instantiate(orig); m.name = orig.name + "_semVaoG131";
    int tirados = 0;
    for (int sm = 0; sm < m.subMeshCount; sm++)
    {
      var tri = m.GetTriangles(sm); var nova = new List<int>();
      for (int i = 0; i < tri.Length; i += 3)
      {
        var c = mf.transform.TransformPoint((vs[tri[i]] + vs[tri[i + 1]] + vs[tri[i + 2]]) / 3f);
        if (vao.Contains(c)) { tirados++; continue; }
        nova.Add(tri[i]); nova.Add(tri[i + 1]); nova.Add(tri[i + 2]);
      }
      m.SetTriangles(nova, sm);
    }
    if (tirados == 0) continue;
    var caminho = $"Assets/PipaVerse/Cenario/Casa/{m.name}.asset"; AssetDatabase.CreateAsset(m, caminho);
    Undo.RecordObject(mf, "frestas"); mf.sharedMesh = m;
    var mc = mf.GetComponent<MeshCollider>(); if (mc != null && mc.sharedMesh == orig) mc.sharedMesh = m;
    s += $"{mf.name}: {tirados} triângulos fora (original {AssetDatabase.GetAssetPath(orig)}) | ";
  }
  var sc = UnityEngine.SceneManagement.SceneManager.GetActiveScene(); EditorSceneManager.MarkSceneDirty(sc); EditorSceneManager.SaveScene(sc);
  return s == "" ? "nada no vão" : s + "cena salva";
} }
