using UnityEngine; using UnityEditor; using System.Linq; using System.Text; using System.Collections.Generic;
public static class Script { public static string Run() {
  var s = new StringBuilder(); var raiz = GameObject.Find("/ReeloCityBairros/Bairro_Vila/Lojas_Reelo/Barbearia_Interior_T22");
  foreach (var mf in raiz.GetComponentsInChildren<MeshFilter>(true).Where(m => m.name.StartsWith("Object_3")).Take(6)) {
    var me = mf.sharedMesh; var v = me.vertices; var t = me.triangles; var tr = mf.transform; var hs = new List<float>(); float area = 0;
    for (int i = 0; i < t.Length; i += 3) { var a = tr.TransformPoint(v[t[i]]); var b = tr.TransformPoint(v[t[i+1]]); var c = tr.TransformPoint(v[t[i+2]]); var cr = Vector3.Cross(b - a, c - a); var n = cr.normalized;
      if (n.y > 0.9f && (a.y + b.y + c.y) / 3 < 0.06f) { hs.Add((a.y + b.y + c.y) / 3); area += cr.magnitude / 2; } }
    hs.Sort(); s.Append(mf.name + " mesh=" + me.name + " v=" + me.vertexCount + " sub=" + me.subMeshCount + " bounds=" + mf.GetComponent<Renderer>().bounds.min.ToString("F3") + ".." + mf.GetComponent<Renderer>().bounds.max.ToString("F3") + " facesTopo=" + hs.Count + " area=" + area.ToString("F3") + " y=" + (hs.Count > 0 ? hs.First().ToString("F4") + ".." + hs.Last().ToString("F4") : "-") + "\n"); }
  return s.ToString(); } }
