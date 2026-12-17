using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic;
public static class Script {
  static string P(Transform t) { var s = t.name; while (t.parent) { t = t.parent; s = t.name + "/" + s; } return s; }
  public static string Run() {
    var sb = new System.Text.StringBuilder(); var c = new Vector3(9.8f, 9.6f, 40.6f); Physics.SyncTransforms();
    var cols = Physics.OverlapBox(new Vector3(13f, 9f, 34f), new Vector3(6f, 3f, 9f)).Where(k => k.name.Contains("G107")).ToArray();
    sb.AppendLine("colisores G107: " + string.Join(", ", cols.Select(k => k.name + "[" + k.GetType().Name + "]")));
    foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None)) {
      if (!r.enabled || r.bounds.SqrDistance(c) > 4f || r is MeshRenderer || r.name.Contains("G107") || r.name.Contains("Platibanda")) continue;
      var mf = r.GetComponent<MeshFilter>(); int n = 0;
      if (mf && mf.sharedMesh) { var M = r.transform.localToWorldMatrix; foreach (var v in mf.sharedMesh.vertices) { var w = M.MultiplyPoint3x4(v);
        foreach (var k in cols) { var q = k.ClosestPoint(w); if ((q - w).sqrMagnitude < 1e-8f) { n++; break; } } } }
      sb.AppendLine($"{r.GetType().Name} {P(r.transform)} b={r.bounds.min:F2}..{r.bounds.max:F2} mats={string.Join(",", r.sharedMaterials.Select(m => m ? m.name : "-"))} pos={r.transform.position:F2} rot={r.transform.eulerAngles:F0} esc={r.transform.lossyScale:F2} vertsDentroDaCasa={n}");
    }
    return sb.ToString(); } }
