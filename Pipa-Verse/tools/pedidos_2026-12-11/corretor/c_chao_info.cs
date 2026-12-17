using UnityEngine; using System.Linq;
public static class Script { public static string Run() { var g = GameObject.Find("ReeloCityBairros/Bairro_LajeNova/Chao_Nivel_Baixo"); var r = g.GetComponent<Renderer>(); var m = g.GetComponent<MeshFilter>().sharedMesh; var W = g.transform.localToWorldMatrix;
  string s = "mats=" + string.Join(",", r.sharedMaterials.Select(x => x ? x.name : "-")) + " sub=" + m.subMeshCount + " uvs=" + m.uv.Length + " v=" + m.vertexCount + " static=" + g.isStatic + " cols=" + string.Join(",", g.GetComponents<Collider>().Select(c => c.GetType().Name)) + " | ";
  var v = m.vertices; var uv = m.uv; for (int i = 0; i < 4 && i < v.Length; i++) s += $"{W.MultiplyPoint3x4(v[i]):F2} uv{(uv.Length > i ? uv[i].ToString("F3") : "-")}; "; return s; } }
