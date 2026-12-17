// ARG "caminho;x0;x1;z0;z1": x distintos (e faixas de z) dos vértices do objeto dentro da caixa
using UnityEngine; using System.Linq; using System.Globalization;
public static class Script { public static string Run() { var ci = CultureInfo.InvariantCulture; var a = "@ARG@".Split(';'); var g = GameObject.Find(a[0]); if (!g) return "sem " + a[0];
  float x0 = float.Parse(a[1], ci), x1 = float.Parse(a[2], ci), z0 = float.Parse(a[3], ci), z1 = float.Parse(a[4], ci); var W = g.transform.localToWorldMatrix;
  var p = g.GetComponent<MeshFilter>().sharedMesh.vertices.Select(q => W.MultiplyPoint3x4(q)).Where(q => q.x >= x0 && q.x <= x1 && q.z >= z0 && q.z <= z1).ToList();
  return string.Join("; ", p.GroupBy(q => Mathf.Round(q.x * 1000) / 1000).OrderBy(gr => gr.Key).Select(gr => $"x={gr.Key:F3} z[{gr.Min(q => q.z):F2}..{gr.Max(q => q.z):F2}] y[{gr.Min(q => q.y):F2}..{gr.Max(q => q.y):F2}] n={gr.Count()}")); } }
