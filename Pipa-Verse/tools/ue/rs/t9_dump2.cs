using UnityEngine; using System.Text; using System.Linq;
public static class Script { public static string Run(){
  var pt = GameObject.Find("ReeloCityBairros/Bairro_Vila/Vila_Rua/Objeto_4_Pedras"); var m = pt.GetComponent<MeshFilter>().sharedMesh; var M = pt.transform.localToWorldMatrix; var v = m.vertices; var t = m.triangles;
  var sb = new StringBuilder(); sb.Append("submeshes " + m.subMeshCount + " tris " + t.Length/3 + " | ");
  for (int i = 0; i < t.Length; i += 3) { var c = (M.MultiplyPoint3x4(v[t[i]]) + M.MultiplyPoint3x4(v[t[i+1]]) + M.MultiplyPoint3x4(v[t[i+2]])) / 3f; if (c.x > -11.0f && c.x < -10.4f || c.x > -1.65f && c.x < -0.95f) sb.Append($"[{t[i]},{t[i+1]},{t[i+2]} c{c.x:F2},{c.y:F2},{c.z:F2}] "); }
  var r = pt.GetComponent<MeshRenderer>(); sb.Append(" | bounds " + r.bounds.min.ToString("F2") + ".." + r.bounds.max.ToString("F2") + " mesh.bounds " + m.bounds.ToString("F2"));
  return sb.ToString(); } }
