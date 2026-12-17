using UnityEngine;
public static class Script { public static string Run() {
  var sb = new System.Text.StringBuilder();
  foreach (Transform t in GameObject.Find("EscadasLaje").transform) foreach (var mf in t.GetComponentsInChildren<MeshFilter>()) {
    var m = mf.sharedMesh; var v = m.vertices; var n = m.normals; var tr = m.triangles; int inv = 0;
    for (int i = 0; i < tr.Length; i += 3) { var g = Vector3.Cross(v[tr[i+1]] - v[tr[i]], v[tr[i+2]] - v[tr[i]]); if (Vector3.Dot(g, n[tr[i]] + n[tr[i+1]] + n[tr[i+2]]) < 0) inv++; }
    sb.Append(t.name.Replace("EscadaLaje_","") + "/" + mf.name + ": " + inv + "/" + tr.Length/3 + "  ");
  }
  return sb.ToString(); } }
