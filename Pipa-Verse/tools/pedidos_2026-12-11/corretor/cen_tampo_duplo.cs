// Pedido 11/12 (CORRETOR): o cen_item13_tampo.cs cria um Guias_tampo_Parque novo sem apagar o anterior; apaga os antigos e deixa só o último criado.
using UnityEngine; using System.Linq;
public static class Script { public static string Run() { var p = GameObject.Find("ReeloCityBairros/Bairro_Parque"); if (!p) return "sem parque";
  var l = p.transform.Cast<Transform>().Where(t => t.name == "Guias_tampo_Parque").ToList(); string r = "achados " + l.Count + "; ";
  for (int i = 0; i < l.Count - 1; i++) { r += "apagado (malha " + (l[i].GetComponent<MeshFilter>()?.sharedMesh ? "ok" : "vazia") + "); "; Object.DestroyImmediate(l[i].gameObject); }
  var u = p.transform.Cast<Transform>().Last(t => t.name == "Guias_tampo_Parque"); r += "fica: vértices " + u.GetComponent<MeshFilter>().sharedMesh.vertexCount;
  UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(p.scene); return r; } }
