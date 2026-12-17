// faces de topo (n.y>0.7) com material de meio-fio nas calçadas do Centro (Calcada_quadra_*): área e caixas
using UnityEngine; using System.Linq; using System.Collections.Generic;
public static class Script { public static string Run() { var sb=new System.Text.StringBuilder(); var cen=GameObject.Find("ReeloCityBairros/Bairro_Centro").transform;
  foreach(Transform c in cen){ if(!c.name.StartsWith("Calcada_quadra")) continue; var r=c.GetComponent<MeshRenderer>(); var mf=c.GetComponent<MeshFilter>(); if(!r||!mf||!mf.sharedMesh||!mf.sharedMesh.isReadable) continue; var m=mf.sharedMesh; var v=m.vertices; var W=c.localToWorldMatrix; var ms=r.sharedMaterials;
    for(int s=0;s<m.subMeshCount&&s<ms.Length;s++){ if(!ms[s]||!ms[s].name.StartsWith("Meio_fio")) continue; var t=m.GetTriangles(s); float area=0; var cel=new Dictionary<string,float>();
      for(int i=0;i<t.Length;i+=3){ var A=W.MultiplyPoint3x4(v[t[i]]);var B=W.MultiplyPoint3x4(v[t[i+1]]);var C=W.MultiplyPoint3x4(v[t[i+2]]); var n=Vector3.Cross(B-A,C-A); if(n.normalized.y<0.7f) continue; float ar=n.magnitude/2; area+=ar; var ce=(A+B+C)/3; string k=$"{Mathf.Floor(ce.x/10)*10:F0},{Mathf.Floor(ce.z/10)*10:F0}"; cel[k]=cel.TryGetValue(k,out float q)?q+ar:ar; }
      sb.Append($"{c.name}[{ms[s].name}] topo={area:F1} m² trisTot={t.Length/3}; maiores: {string.Join(" ",cel.OrderByDescending(x=>x.Value).Take(6).Select(x=>$"({x.Key}):{x.Value:F1}"))} | "); } }
  return sb.ToString(); } }
