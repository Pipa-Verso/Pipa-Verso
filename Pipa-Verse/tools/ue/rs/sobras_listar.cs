// [07/10/2026] Sobras da rua antiga da Vila dentro da pista nova (ex.: Objeto_6_Pedras, sarjeta de pedra a 30 cm para dentro do
// asfalto da avenida 2+2): objeto baixo (< 0,6 m) cuja maior parte (amostras na pegada) está sobre o asfalto/sinalização da
// MalhaViaria -> desligado (não apagado). Lista o que desligou.
using UnityEngine; using UnityEditor; using System.Linq;
public static class Script { public static string Run() {
  if (EditorApplication.isPlaying) return "ERRO: em Play";
  var raiz = GameObject.Find("ReeloCityBairros"); var s = ""; int n = 0;
  foreach (var r in raiz.GetComponentsInChildren<MeshRenderer>(false)) {
    var b = r.bounds; if (b.size.y > 0.6f || b.min.y > 0.5f || r.transform.parent.name == "MalhaViaria" || r.name.StartsWith("Trafego") || r.name.StartsWith("carro_")) continue;
    var mf = r.GetComponent<MeshFilter>(); if (!mf || !mf.sharedMesh || !mf.sharedMesh.isReadable) continue;
    var V = mf.sharedMesh.vertices; var M = r.transform.localToWorldMatrix; int tot = 0, asf = 0;
    for (int i = 0; i < V.Length; i += Mathf.Max(1, V.Length / 400)) {
      var w = M.MultiplyPoint3x4(V[i]); tot++;
      foreach (var h in Physics.RaycastAll(new Vector3(w.x, 5f, w.z), Vector3.down, 10f))
        if (h.collider.transform.parent && h.collider.transform.parent.name == "MalhaViaria" && h.collider.name.StartsWith("Asfalto")) { asf++; break; }
    }
    if (tot > 0 && asf > tot * 0.6f) { s += $"{r.transform.parent.name}/{r.name} ({asf}/{tot}) b {b.min:F0}-{b.max:F0}; "; n++; }
  }
  UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(raiz.scene);
  return $"desligados {n}: " + s;
} }
