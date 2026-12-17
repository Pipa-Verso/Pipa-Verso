// [20/10/2026 T5] Leitura em Play: raios horizontais contra as fachadas de algumas Casa2 e diz qual material foi atingido (submesh)
using UnityEngine; using System.Linq; using System.Text;
public static class Script { public static string Run() {
  var g = GameObject.Find("ReeloCityBairros").transform.Find("CasasNovas/LajeNova_mais"); var sb = new StringBuilder();
  foreach (Transform t in g.Cast<Transform>().Where(x => x.name.Contains("Vila_Casa2")).Take(6)) {
    var rs = t.GetComponentsInChildren<Renderer>(); var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
    var f = t.rotation * new Vector3(0,0,-1); sb.Append($"\n{t.name}:");
    foreach (var h in new[]{1.5f, 3f, 4.5f, 6f}) {
      var o = new Vector3(b.center.x, b.min.y + h, b.center.z) + f * 12f;
      // intersecção com as malhas (sem colisor): testa triângulos dos MeshFilter desta casa
      float best = 99; string mat = "-";
      foreach (var mf in t.GetComponentsInChildren<MeshFilter>()) { if (mf.name.Contains("LOD1")) continue; var m = mf.sharedMesh; if (!m || !m.isReadable) continue; var v = m.vertices; var R = mf.GetComponent<Renderer>();
        for (int s = 0; s < m.subMeshCount; s++) { var tri = m.GetTriangles(s);
          for (int i = 0; i < tri.Length; i += 3) { var a = mf.transform.TransformPoint(v[tri[i]]); var bb = mf.transform.TransformPoint(v[tri[i+1]]); var c = mf.transform.TransformPoint(v[tri[i+2]]);
            if (Ray(o, -f, a, bb, c, out float d) && d < best) { best = d; mat = R.sharedMaterials[Mathf.Min(s, R.sharedMaterials.Length-1)].name + "@" + mf.name; } } } }
      sb.Append($" h{h}:{mat}");
    }
  }
  return sb.ToString();
}
  static bool Ray(Vector3 o, Vector3 d, Vector3 a, Vector3 b, Vector3 c, out float t) { t = 0; var e1 = b - a; var e2 = c - a; var p = Vector3.Cross(d, e2); float det = Vector3.Dot(e1, p); if (Mathf.Abs(det) < 1e-7f) return false; float inv = 1/det; var s = o - a; float u = Vector3.Dot(s, p)*inv; if (u < 0 || u > 1) return false; var q = Vector3.Cross(s, e1); float v = Vector3.Dot(d, q)*inv; if (v < 0 || u+v > 1) return false; t = Vector3.Dot(e2, q)*inv; return t > 0; }
}
