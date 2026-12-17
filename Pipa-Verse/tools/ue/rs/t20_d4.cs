using UnityEngine; using UnityEditor; using System.Text; using System.Linq;
public static class Script { public static string Run() {
  var sb = new StringBuilder(); var g = GameObject.Find("Casa_G124_Paredes_fada75"); var m = g.GetComponent<MeshFilter>().sharedMesh;
  var v=m.vertices; var t=m.triangles; var n=m.normals; var uv=m.uv;
  for (int i=0;i<t.Length;i+=3){ var a=v[t[i]];var b=v[t[i+1]];var c=v[t[i+2]]; sb.AppendLine($"tri{i/3} n={Vector3.Cross(b-a,c-a).normalized:F2} {a:F3} {b:F3} {c:F3}"); }
  var mat = g.GetComponent<MeshRenderer>().sharedMaterial; var sh = mat.shader; sb.AppendLine("shader path "+AssetDatabase.GetAssetPath(sh));
  for (int i=0;i<sh.GetPropertyCount();i++) sb.Append(sh.GetPropertyName(i)+" ");
  sb.AppendLine(); var me = GameObject.Find("ReeloCityBairros/Bairro_Vila/Vila_Casas"); 
  // o que é atingido de cima nas areas: raio de cima a 2,5 m
  foreach (var p in new[]{ new Vector3(38.6f,2.5f,53f), new Vector3(36.5f,2.5f,52f), new Vector3(38.6f,2.5f,49.5f), new Vector3(36f,2.5f,48.2f), new Vector3(41.3f,2.5f,50f)}) {
    var hs = Physics.RaycastAll(p, Vector3.down, 3f, ~0, QueryTriggerInteraction.Ignore).OrderBy(h=>h.distance);
    sb.AppendLine($"raio {p:F1}: "+string.Join(" ; ", hs.Select(h=>h.collider.name+" y="+h.point.y.ToString("F3")))); }
  return sb.ToString(); }}
