using UnityEngine; using UnityEditor; using System.Linq;
public static class Script { public static string Run() {
  var rs = GameObject.Find("ReeloCityBairros").GetComponentsInChildren<Renderer>(true).Where(r => r.gameObject.activeInHierarchy);
  var pares = rs.SelectMany(r => { var m = r.GetComponent<MeshFilter>()?.sharedMesh; return r.sharedMaterials.Select((mt, i) => (mt, r, area: m && i < m.subMeshCount ? Area(m, i, r.transform.lossyScale) : 0f)); }).Where(x => x.mt && x.mt.shader.name == "Universal Render Pipeline/Lit" && !x.mt.GetTexture("_BaseMap"));
  var g = pares.GroupBy(x => x.mt).Select(x => (m: x.Key, a: x.Sum(y => y.area), n: x.Count(), ex: x.First().r.name)).OrderByDescending(x => x.a).Take(60);
  return string.Join("\n", g.Select(x => $"{x.m.name} área {x.a:F0} m² x{x.n} cor {ColorUtility.ToHtmlStringRGB(x.m.GetColor("_BaseColor"))} ex {x.ex}"));
}
static float Area(Mesh m, int s, Vector3 e) { if (!m.isReadable) return 0; var v = m.vertices; var t = m.GetTriangles(s); float a = 0; for (int k = 0; k < t.Length; k += 3) a += Vector3.Cross(Vector3.Scale(v[t[k + 1]] - v[t[k]], e), Vector3.Scale(v[t[k + 2]] - v[t[k]], e)).magnitude / 2; return a; }
}
