// resumo de uma malha: por submalha, área de faces p/ cima, p/ baixo, verticais; e faces verticais dentro da caixa ARG2
using UnityEngine; using System.Linq; using System.Globalization;
public static class Script { public static string Run() { var a="@ARG@".Split('|'); var g=GameObject.Find(a[0]); if(!g) return "nao"; var r=g.GetComponent<Renderer>(); var m=g.GetComponent<MeshFilter>().sharedMesh; var W=g.transform.localToWorldMatrix; var v=m.vertices; var sb=new System.Text.StringBuilder();
  float[] bx = a.Length>1? a[1].Split(';').Select(x=>float.Parse(x,CultureInfo.InvariantCulture)).ToArray():null;
  sb.Append($"{g.name} mesh={m.name} path={UnityEditor.AssetDatabase.GetAssetPath(m)} v={v.Length} col={(g.GetComponent<MeshCollider>()&&g.GetComponent<MeshCollider>().sharedMesh?g.GetComponent<MeshCollider>().sharedMesh.name:"-")} ");
  for(int s=0;s<m.subMeshCount;s++){ var t=m.GetTriangles(s); float up=0,dn=0,vert=0, vb=0; int nb=0; float ymin=99,ymax=-99;
    for(int i=0;i<t.Length;i+=3){ var A=W.MultiplyPoint3x4(v[t[i]]); var B=W.MultiplyPoint3x4(v[t[i+1]]); var C=W.MultiplyPoint3x4(v[t[i+2]]); var n=Vector3.Cross(B-A,C-A); float ar=n.magnitude*0.5f; n.Normalize(); if(n.y>0.7f) up+=ar; else if(n.y<-0.7f) dn+=ar; else vert+=ar;
      var c=(A+B+C)/3f; if(bx!=null && c.x>=bx[0]&&c.x<=bx[1]&&c.z>=bx[2]&&c.z<=bx[3]){ nb++; if(Mathf.Abs(n.y)<0.7f) vb+=ar; ymin=Mathf.Min(ymin,Mathf.Min(A.y,Mathf.Min(B.y,C.y))); ymax=Mathf.Max(ymax,Mathf.Max(A.y,Mathf.Max(B.y,C.y))); } }
    sb.Append($"[sub{s} {(s<r.sharedMaterials.Length&&r.sharedMaterials[s]?r.sharedMaterials[s].name:"-")}: cima={up:F0}m² baixo={dn:F0} vertical={vert:F0} | caixa: tris={nb} vert={vb:F2}m² y {ymin:F2}..{ymax:F2}] "); }
  return sb.ToString(); } }
