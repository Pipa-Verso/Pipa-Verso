// [20/10/2026 T5] Leitura: área (m²) por material e por direção da normal em cada modelo Vila_Casa (para achar a parede)
using UnityEngine; using System.Linq; using System.Collections.Generic; using System.Text;
public static class Script { public static string Run() {
  var cn = GameObject.Find("ReeloCityBairros").transform.Find("CasasNovas/LajeNova"); var sb = new StringBuilder();
  foreach (var nm in new[]{"Vila_Casa1","Vila_Casa2","Vila_Casa3_c1"}) {
    var t = cn.Cast<Transform>().First(x => x.name.EndsWith("_"+nm)); sb.Append($"\n== {nm}");
    var area = new Dictionary<string, float[]>();
    foreach (var mf in t.GetComponentsInChildren<MeshFilter>()) {
      if (mf.transform.parent && mf.GetComponentInParent<LODGroup>() && mf.name.Contains("LOD1")) continue;
      var r = mf.GetComponent<Renderer>(); var m = mf.sharedMesh; if (!m || !m.isReadable) { sb.Append($" [{mf.name} ilegivel]"); continue; }
      var v = m.vertices;
      for (int s = 0; s < m.subMeshCount; s++) { var tri = m.GetTriangles(s); var mat = r.sharedMaterials[Mathf.Min(s, r.sharedMaterials.Length-1)]; var k = mat ? mat.name : "null";
        if (!area.ContainsKey(k)) area[k] = new float[2];
        for (int i = 0; i < tri.Length; i += 3) { var a = mf.transform.TransformPoint(v[tri[i]]); var b = mf.transform.TransformPoint(v[tri[i+1]]); var c = mf.transform.TransformPoint(v[tri[i+2]]);
          var n = Vector3.Cross(b-a, c-a); float A = n.magnitude/2; if (Mathf.Abs(n.normalized.y) < 0.3f) area[k][0] += A; else area[k][1] += A; } }
    }
    foreach (var kv in area.OrderByDescending(k => k.Value[0])) sb.Append($"\n  {kv.Key}: vertical {kv.Value[0]:F1} m² horizontal {kv.Value[1]:F1} m²");
  }
  return sb.ToString();
} }
