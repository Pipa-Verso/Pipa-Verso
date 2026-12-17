// T13 20/10 — religa o MeshCollider (COL) de cada casa de favela à malha COL do glb reimportado. Salva.
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.Linq;
public static class Script { public static string Run() {
  if (EditorApplication.isPlaying) return "ERRO: em Play";
  var raiz = GameObject.Find("ReeloCityBairros")?.transform.Find("CasasNovas/LajeNova_Favela"); if (!raiz) return "sem raiz";
  int ok = 0, falta = 0, rend = 0;
  foreach (var t in raiz.GetComponentsInChildren<Transform>(true).Where(t => t.name == "COL")) {
    var mf = t.GetComponent<MeshFilter>(); var mc = t.GetComponent<MeshCollider>(); if (!mc) mc = t.gameObject.AddComponent<MeshCollider>();
    var r = t.GetComponent<MeshRenderer>(); if (r) { Object.DestroyImmediate(r); rend++; }
    if (mf && mf.sharedMesh) { mc.sharedMesh = mf.sharedMesh; ok++; } else falta++;
  }
  var cena = raiz.gameObject.scene; EditorSceneManager.MarkSceneDirty(cena); bool s = EditorSceneManager.SaveScene(cena);
  return $"COL religados {ok}, sem malha {falta}, renderers de COL removidos {rend}, salvo={s}";
} }
