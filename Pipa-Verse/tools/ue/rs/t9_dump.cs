using UnityEngine; using System.Text; using System.Linq;
public static class Script { public static string Run(){
  var pt = GameObject.Find("ReeloCityBairros/Bairro_Vila/Vila_Rua/Objeto_4_Pedras"); var m = pt.GetComponent<MeshFilter>().sharedMesh; var M = pt.transform.localToWorldMatrix; var v = m.vertices; var n = m.normals;
  var usados = new System.Collections.Generic.HashSet<int>(m.triangles);
  var sb = new StringBuilder(); for (int i = 0; i < v.Length; i++) { var w = M.MultiplyPoint3x4(v[i]); if (w.x > -11.1f && w.x < -10.3f || w.x > -1.7f && w.x < -0.9f) sb.Append($"[{i}{(usados.Contains(i)?"":"x")} {w.x:F3},{w.y:F2},{w.z:F2} n{n[i].x:F1},{n[i].y:F1}] "); }
  return sb.ToString(); } }
