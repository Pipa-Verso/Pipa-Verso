using UnityEngine; using UnityEditor; using System.Linq;
public static class Script { public static string Run() { var sb=new System.Text.StringBuilder();
  var t=GameObject.Find("ReeloCityBairros/Bairro_Vila/Vila_Muros_T04/Mureta_P13_Leste"); var m=t.GetComponent<MeshFilter>().sharedMesh; var v=m.vertices;
  for(int s=0;s<m.subMeshCount;s++){ var tr=m.GetTriangles(s); for(int i=0;i<tr.Length;i+=3){ if(Vector3.Cross(v[tr[i+1]]-v[tr[i]],v[tr[i+2]]-v[tr[i]]).sqrMagnitude<1e-10f) sb.AppendLine($"sub{s} tri{i/3}: {v[tr[i]].ToString("F4")} {v[tr[i+1]].ToString("F4")} {v[tr[i+2]].ToString("F4")}"); } }
  return sb.ToString(); }}
