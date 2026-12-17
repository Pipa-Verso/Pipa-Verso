// junta as lascas de bairro (corte da caixa) das ruas locais 4–6 no material da maioria (resto) e salva
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.Linq; using System.Collections.Generic;
public static class Script { public static string Run() {
  if (EditorApplication.isPlaying) return "em Play";
  var raiz = GameObject.Find("ReeloCityBairros").transform.Find("MalhaViaria"); var s = "";
  foreach (var n in new[] { "Asfalto_Rua_local_4", "Asfalto_Rua_local_5", "Asfalto_Rua_local_6", "Calcada_Rua_local_4", "Calcada_Rua_local_5", "Calcada_Rua_local_6" }) {
    var t = raiz.Find(n); var mr = t.GetComponent<MeshRenderer>(); var mesh = t.GetComponent<MeshFilter>().sharedMesh; int k = mesh.subMeshCount;
    if (k <= 2) continue;
    var ms = mr.sharedMaterials; int maior = Enumerable.Range(0, k - 1).OrderByDescending(i => mesh.GetTriangles(i).Length).First();
    var topo = new List<int>(); for (int i = 0; i < k - 1; i++) topo.AddRange(mesh.GetTriangles(i)); var par = mesh.GetTriangles(k - 1);
    mesh.subMeshCount = 2; mesh.SetTriangles(topo, 0); mesh.SetTriangles(par, 1);
    mr.sharedMaterials = new[] { ms[maior], ms[k - 1] }; EditorUtility.SetDirty(mesh); EditorUtility.SetDirty(mr); s += n + "=" + ms[maior].name + "; ";
  }
  AssetDatabase.SaveAssets(); var c = raiz.gameObject.scene; EditorSceneManager.MarkSceneDirty(c); return s + " salva=" + EditorSceneManager.SaveScene(c);
} }
