// 19/10/2026: só leitura — triângulos da MalhaViaria/Calcadas perto das rampas da mecânica (G129)
using UnityEngine; using UnityEditor; using System.Linq;
public static class Script { public static string Run() {
  var go = Resources.FindObjectsOfTypeAll<GameObject>().First(g => g.name == "Calcadas" && g.scene.IsValid() && g.transform.parent && g.transform.parent.name == "MalhaViaria");
  var m = go.GetComponent<MeshFilter>().sharedMesh; var v = m.vertices; var M = go.transform.localToWorldMatrix; var s = $"sub={m.subMeshCount} | ";
  for (int sm = 0; sm < m.subMeshCount; sm++) { var t = m.GetTriangles(sm);
    for (int i = 0; i < t.Length; i += 3) {
      Vector3 a = M.MultiplyPoint3x4(v[t[i]]), b = M.MultiplyPoint3x4(v[t[i+1]]), c = M.MultiplyPoint3x4(v[t[i+2]]); var cc = (a + b + c) / 3;
      bool perto = new[] { a, b, c }.Any(p => p.x > -12f && p.x < 0f && p.z > 57.0f && p.z < 59f) || (cc.x > -12f && cc.x < 0f && cc.z > 56f && cc.z < 59f);
      if (perto) s += $"sm{sm} {a.ToString("F2")} {b.ToString("F2")} {c.ToString("F2")} | ";
    } }
  return s; } }
