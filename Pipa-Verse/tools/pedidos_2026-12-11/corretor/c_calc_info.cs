using UnityEngine; using System.Linq;
public static class Script { public static string Run() { var g = GameObject.Find("@ARG@"); var mf = g.GetComponent<MeshFilter>(); var r = g.GetComponent<Renderer>(); var m = mf.sharedMesh;
  var v = m.vertices; var uv = m.uv; var W = g.transform.localToWorldMatrix; string s = "mats=" + string.Join(",", r.sharedMaterials.Select(x => x ? x.name : "null")) + " sub=" + m.subMeshCount + " layer=" + g.layer + " static=" + g.isStatic + " cols=" + string.Join(",", g.GetComponents<Collider>().Select(c => c.GetType().Name)) + " | ";
  for (int i = 0; i < 6 && i < v.Length; i++) { var p = W.MultiplyPoint3x4(v[i]); s += $"{p:F2} uv{uv[i]:F3}; "; }
  var rn = GameObject.Find("ReeloCityBairros/Bairro_Centro/Rua_NO_v1"); s += " | Rua filhos=" + rn.transform.childCount + " comps=" + string.Join(",", rn.GetComponents<Component>().Select(c => c.GetType().Name));
  foreach (var n in new[]{"Rua_NO_v1_colisor"}) { var o = GameObject.FindObjectsByType<Transform>(FindObjectsSortMode.None).Where(t => t.name == n).Select(t => t.parent ? t.parent.name : "-"); s += " | " + n + " em " + string.Join(",", o); }
  return s; } }
