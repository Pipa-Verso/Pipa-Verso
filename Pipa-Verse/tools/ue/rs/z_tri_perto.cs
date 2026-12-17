// 05/11/2026 agente Z — SÓ LEITURA: triângulos baixos (y < 0,7) de uma unidade perto de um ponto: normal, alturas, se a aresta é contorno.
using UnityEngine; using System.Text; using System.Linq; using System.Collections.Generic;
public static class Script { public static string Run() {
  var go = GameObject.Find("ReeloCityBairros/Bairro_Centro/PrediosNovos/Predio_137_pr_dio_para_sketchfab"); var sb = new StringBuilder();
  Vector3 c = new Vector3(464.8f, 0, 512.5f); var hist = new Dictionary<string, int>();
  foreach (var mf in go.GetComponentsInChildren<MeshFilter>(false)) { if (!mf.sharedMesh || mf.name == "Z_Rodape" || mf.transform.parent.name.Contains("LOD1")) continue; var M = mf.transform.localToWorldMatrix; var v = mf.sharedMesh.vertices; var t = mf.sharedMesh.triangles; int n = 0;
    for (int k = 0; k + 2 < t.Length; k += 3) { var a = M.MultiplyPoint3x4(v[t[k]]); var b = M.MultiplyPoint3x4(v[t[k+1]]); var d = M.MultiplyPoint3x4(v[t[k+2]]); var m = (a + b + d) / 3; if (Mathf.Max(a.y, b.y, d.y) > 0.7f || new Vector2(m.x - c.x, m.z - c.z).magnitude > 3f) continue;
      var nr = Vector3.Cross(b - a, d - a).normalized; string key = $"{mf.name} ny={nr.y:F1} y={Mathf.Min(a.y,b.y,d.y):F2}..{Mathf.Max(a.y,b.y,d.y):F2}"; hist[key] = hist.TryGetValue(key, out var q) ? q + 1 : 1; n++; }
  }
  foreach (var kv in hist.OrderBy(k => k.Key)) sb.AppendLine(kv.Key + " x" + kv.Value);
  return sb.ToString();
} }
