// acha triângulos coplanares (<=3 cm) sobrepostos a cada vidro de vitrine (ARG = nome contém)
using UnityEngine; using System.Linq; using System.Text;
public static class Script { public static string Run() { var sb=new StringBuilder();
  var todos = Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
  foreach (var g in todos.Where(m=>m.name.Contains("@ARG@"))) {
    var r=g.GetComponent<Renderer>(); var b=r.bounds; bool emX = b.size.x < 0.05f; float plano = emX ? b.center.x : b.center.z;
    sb.Append($"[{g.transform.parent.name}/{g.name} plano {(emX?"x":"z")}={plano:F3} mats={string.Join(",",r.sharedMaterials.Select(m=>m.name+"/"+m.renderQueue))}] ");
    foreach (var o in todos) { if (o==g||o.sharedMesh==null) continue; var ro=o.GetComponent<Renderer>(); if(!ro||!ro.enabled) continue; if(!ro.bounds.Intersects(new Bounds(b.center,b.size+Vector3.one*0.1f))) continue;
      var m=o.sharedMesh; if(!m.isReadable){ sb.Append(o.name+"(nao legivel) "); continue; }
      var v=m.vertices; var W=o.transform.localToWorldMatrix; int cop=0;
      for (int s=0;s<m.subMeshCount;s++){ var t=m.GetTriangles(s); int cs=0; float dmin=9,dmax=-9;
        for(int i=0;i<t.Length;i+=3){ var A=W.MultiplyPoint3x4(v[t[i]]); var B=W.MultiplyPoint3x4(v[t[i+1]]); var C=W.MultiplyPoint3x4(v[t[i+2]]);
          float da=emX?A.x:A.z, db=emX?B.x:B.z, dc=emX?C.x:C.z; if(Mathf.Abs(da-plano)>0.35f||Mathf.Abs(db-plano)>0.35f||Mathf.Abs(dc-plano)>0.35f) continue;
          var cen=(A+B+C)/3f; float u=emX?cen.z:cen.x; float umin=emX?b.min.z:b.min.x, umax=emX?b.max.z:b.max.x; if(u<umin||u>umax||cen.y<b.min.y||cen.y>b.max.y) continue; cs++; float dd=((da+db+dc)/3f-plano); dmin=Mathf.Min(dmin,dd); dmax=Mathf.Max(dmax,dd); }
        if(cs>0){ cop+=cs; sb.Append($"{o.transform.parent?.name}/{o.name}[sub{s}:{(s<ro.sharedMaterials.Length&&ro.sharedMaterials[s]?ro.sharedMaterials[s].name:"-")}] coplanares={cs} dist={dmin:F3}..{dmax:F3} "); } }
    }
    sb.Append(" || "); }
  return sb.ToString(); } }
