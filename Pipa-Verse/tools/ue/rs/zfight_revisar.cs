// [07/10/2026] Revisão do zfight_corrigir: a auditoria de 2 m acertava a EMENDA de pedaços vizinhos do mesmo piso (falso positivo) e
// o corretor subia/descia um deles 1–2 cm, criando degrau na emenda. Para cada objeto deslocado: se, devolvido à altura original,
// nenhum centro de triângulo deitado dele fica a < 1,5 cm de outra superfície (sobreposição de verdade), o deslocamento é desfeito.
using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic; using Newtonsoft.Json.Linq;
public static class Script { public static string Run() {
  if (EditorApplication.isPlaying) return "ERRO: em Play";
  var arq = "D:/Pipa Verse/Pipa-Verse/tools/malha/unity/zfight_desfazer.json"; var D = JObject.Parse(System.IO.File.ReadAllText(arq));
  var porCam = new Dictionary<string, Transform>(); foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None)) { var c = Cam(t); if (!porCam.ContainsKey(c)) porCam[c] = t; }
  int desf = 0, ficam = 0; var log = ""; var novo = new JObject();
  foreach (var kv in D) {
    if (!porCam.TryGetValue(kv.Key, out var t)) { novo[kv.Key] = kv.Value; continue; }
    float dy = (float)kv.Value; var mf = t.GetComponent<MeshFilter>(); if (!mf || !mf.sharedMesh || !mf.sharedMesh.isReadable) { novo[kv.Key] = kv.Value; ficam++; continue; }
    t.position -= Vector3.up * dy; Physics.SyncTransforms();
    var m = mf.sharedMesh; var V = m.vertices; var T = m.triangles; var M = t.localToWorldMatrix; int sob = 0, tot = 0;
    for (int k = 0; k < T.Length && tot < 4000; k += 3 * Mathf.Max(1, T.Length / 3 / 4000)) {
      Vector3 a = M.MultiplyPoint3x4(V[T[k]]), b = M.MultiplyPoint3x4(V[T[k + 1]]), c = M.MultiplyPoint3x4(V[T[k + 2]]);
      var n = Vector3.Cross(b - a, c - a); if (n.sqrMagnitude < 1e-10f || Mathf.Abs(n.normalized.y) < 0.9f) continue; tot++;
      var q = (a + b + c) / 3f;
      foreach (var h in Physics.RaycastAll(q + Vector3.up * 0.3f, Vector3.down, 0.6f)) {
        if (h.collider.transform == t || !h.collider.GetComponent<Renderer>()) continue;
        if (Mathf.Abs(h.point.y - q.y) < 0.015f) { sob++; break; } }
    }
    if (sob == 0) { desf++; log += t.name + " (" + dy + "); "; }          // fica na altura original
    else { t.position += Vector3.up * dy; novo[kv.Key] = kv.Value; ficam++; }
  }
  System.IO.File.WriteAllText(arq, novo.ToString());
  UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
  return $"deslocamentos desfeitos (eram falso positivo) {desf}; mantidos {ficam} | {log}";
}
static string Cam(Transform t) { var s = t.name; while (t.parent) { t = t.parent; s = t.name + "/" + s; } return s; }
}
