// O12L (16/11): só lê. Vértices e triângulos da malha de COLISÃO do gramado perto do beira-mar.
using UnityEngine; using UnityEditor; using System.Linq; using System.Text;
public static class Script { public static string Run() {
  var g = GameObject.Find("ReeloCityBairros/Chao_grama_cidade"); var m = g.GetComponent<MeshCollider>().sharedMesh; var vs = m.vertices; var tr = m.triangles; var t = g.transform;
  var sb = new StringBuilder(); var w = vs.Select(v => t.TransformPoint(v)).ToArray();
  for (int i = 0; i < tr.Length; i += 3) { var a = w[tr[i]]; var b = w[tr[i + 1]]; var c = w[tr[i + 2]]; var cx = (a + b + c) / 3f;
    float minx = Mathf.Min(a.x, Mathf.Min(b.x, c.x)), maxx = Mathf.Max(a.x, Mathf.Max(b.x, c.x)), minz = Mathf.Min(a.z, Mathf.Min(b.z, c.z)), maxz = Mathf.Max(a.z, Mathf.Max(b.z, c.z));
    if (maxx < -236 || minx > -218 || maxz < 221 || minz > 246) continue;
    sb.Append($"[{a.x:F0},{a.y:F2},{a.z:F0} | {b.x:F0},{b.y:F2},{b.z:F0} | {c.x:F0},{c.y:F2},{c.z:F0}] "); }
  return sb.ToString(); } }
