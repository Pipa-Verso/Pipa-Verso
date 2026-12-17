// T04 v3: corte das platibandas (só leitura): triângulos de todas as malhas em caixas na borda oeste e leste dos telhados G82/G107
using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic;
public static class Script {
  static string P(Transform t) { var s = t.name; while (t.parent) { t = t.parent; s = t.name + "/" + s; } return s; }
  public static string Run() {
    var sb = new System.Text.StringBuilder();
    var caixas = new (string, Bounds)[] { ("G82_oeste", B(17.6f, 18.4f, 11.2f, 12.5f, 30f, 31f)), ("G82_leste", B(25.7f, 26.4f, 11.2f, 12.5f, 30f, 31f)), ("G82_sul", B(21f, 22f, 11.2f, 12.5f, 26.6f, 27.3f)), ("G82_canto_so", B(17.6f, 18.4f, 11.2f, 12.5f, 26.6f, 27.3f)),
      ("G107_oeste", B(8.6f, 9.4f, 8.4f, 9.7f, 30f, 31f)), ("G107_leste", B(14.7f, 15.4f, 8.4f, 9.7f, 30f, 31f)), ("G107_canto_no", B(8.6f, 9.4f, 8.4f, 9.7f, 40.7f, 41.4f)) };
    foreach (var (n, cx) in caixas) {
      sb.AppendLine("== " + n + " " + cx.min.ToString("F2") + ".." + cx.max.ToString("F2"));
      foreach (var mf in Object.FindObjectsByType<MeshFilter>(FindObjectsSortMode.None)) {
        var r = mf.GetComponent<Renderer>(); if (!r || !r.enabled || !mf.sharedMesh || !r.bounds.Intersects(cx) || r.bounds.size.x > 100) continue;
        var m = mf.sharedMesh; var v = m.vertices; var M = mf.transform.localToWorldMatrix;
        for (int s = 0; s < m.subMeshCount; s++) { var t = m.GetTriangles(s); var mat = r.sharedMaterials.Length > s && r.sharedMaterials[s] ? r.sharedMaterials[s].name : "?"; int k = 0;
          for (int i = 0; i < t.Length; i += 3) { var a = M.MultiplyPoint3x4(v[t[i]]); var b = M.MultiplyPoint3x4(v[t[i + 1]]); var d = M.MultiplyPoint3x4(v[t[i + 2]]);
            var tb = new Bounds(a, Vector3.zero); tb.Encapsulate(b); tb.Encapsulate(d); if (!tb.Intersects(cx)) continue; if (++k > 30) break;
            sb.AppendLine($"  {P(mf.transform).Replace("ReeloCityBairros/Bairro_Vila/", "")} [{mat}] {tb.min:F3}..{tb.max:F3} n={Vector3.Cross(b - a, d - a).normalized:F2}"); } }
      }
    }
    System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/agentes_21-10/T04_muros/plat.txt", sb.ToString()); return "ok";
  }
  static Bounds B(float x0, float x1, float y0, float y1, float z0, float z1) { var b = new Bounds(); b.SetMinMax(new Vector3(x0, y0, z0), new Vector3(x1, y1, z1)); return b; }
}
