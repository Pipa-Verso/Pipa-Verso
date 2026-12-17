using UnityEngine; using System.Linq;
public static class Script { public static string Run() { var g=GameObject.Find("@ARG@"); var m=g.GetComponent<MeshFilter>().sharedMesh; var W=g.transform.localToWorldMatrix; var v=m.vertices; var t=m.GetTriangles(1); var sb=new System.Text.StringBuilder(); sb.Append("tris="+t.Length/3+" ");
  var ys=t.Select(i=>W.MultiplyPoint3x4(v[i]).y).ToList(); sb.Append($"y {ys.Min():F2}..{ys.Max():F2} ");
  for(int i=0;i<t.Length&&i<45;i+=3){ var A=W.MultiplyPoint3x4(v[t[i]]); var B=W.MultiplyPoint3x4(v[t[i+1]]); var C=W.MultiplyPoint3x4(v[t[i+2]]); sb.Append($"[({A.x:F2},{A.y:F2},{A.z:F2})({B.x:F2},{B.y:F2},{B.z:F2})({C.x:F2},{C.y:F2},{C.z:F2})] "); }
  return sb.ToString(); } }
