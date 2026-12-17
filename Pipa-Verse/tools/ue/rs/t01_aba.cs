using UnityEngine; using System.Linq;
// T01: só lê os vértices (mundo) da aba A da caixa do Prólogo
public static class Script { public static string Run() {
  foreach (var r in Resources.FindObjectsOfTypeAll<MeshFilter>()) {
    if (r.name != "Caixa_Aba_A" || !r.gameObject.scene.IsValid() || r.sharedMesh == null) continue;
    var vs = r.sharedMesh.vertices.Select(v => r.transform.TransformPoint(v)).Select(v => new Vector3(Mathf.Round(v.x*1000)/1000, Mathf.Round(v.y*1000)/1000, Mathf.Round(v.z*1000)/1000)).Distinct().ToArray();
    return vs.Length + ": " + string.Join(" ", vs.Select(v => v.ToString("F3")));
  }
  return "nada";
}}
