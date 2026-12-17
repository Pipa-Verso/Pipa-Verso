using UnityEngine; using System.Linq;
public static class Script { public static string Run() { var g = GameObject.Find("@ARG@"); var mf = g.GetComponent<MeshFilter>(); var r = g.GetComponent<Renderer>(); var m = mf.sharedMesh;
  var v = m.vertices; var uv = m.uv; var W = g.transform.localToWorldMatrix; string s = "mats=" + string.Join(",", r.sharedMaterials.Select(x => x ? x.name : "null")) + " sub=" + m.subMeshCount + " layer=" + g.layer + " static=" + g.isStatic + " cols=" + string.Join(",", g.GetComponents<Collider>().Select(c => c.GetType().Name)) + " pos=" + g.transform.position + " | ";
  var t = m.GetTriangles(0); for (int i = 0; i < 6; i++) { var p = W.MultiplyPoint3x4(v[t[i]]); s += $"{p:F2} uv{uv[t[i]]:F3}; "; }
  if (m.subMeshCount > 1) { var t1 = m.GetTriangles(1); for (int i = 0; i < 3; i++) { var p = W.MultiplyPoint3x4(v[t1[i]]); s += $" g{p:F2} uv{uv[t1[i]]:F3}; "; } }
  return s; } }
