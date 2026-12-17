using UnityEngine;
public static class Script { public static string Run() {
  var sb = new System.Text.StringBuilder();
  foreach (Transform t in GameObject.Find("EscadasLaje").transform) { var mf = t.Find("alvenaria").GetComponent<MeshFilter>();
    var m = mf.sharedMesh; var v = m.vertices; var tr = m.triangles; double vol = 0; var c = m.bounds.center;
    for (int i = 0; i < tr.Length; i += 3) { var a = v[tr[i]] - c; var b = v[tr[i+1]] - c; var d = v[tr[i+2]] - c; vol += Vector3.Dot(a, Vector3.Cross(b - a, d - a)) / 6.0; }
    sb.Append(t.name.Replace("EscadaLaje_","") + ": " + vol.ToString("F2") + "  "); }
  // referência: um cubo do Unity
  var cubo = GameObject.CreatePrimitive(PrimitiveType.Cube); var cm = cubo.GetComponent<MeshFilter>().sharedMesh; var cv = cm.vertices; var ct = cm.triangles; double cvol = 0;
  for (int i = 0; i < ct.Length; i += 3) { var a = cv[ct[i]]; var b = cv[ct[i+1]]; var d = cv[ct[i+2]]; cvol += Vector3.Dot(a, Vector3.Cross(b - a, d - a)) / 6.0; }
  Object.DestroyImmediate(cubo);
  return sb.ToString() + " | cubo_unity=" + cvol.ToString("F2"); } }
