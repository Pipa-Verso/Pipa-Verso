using UnityEngine; using System.Linq;
public static class Script { public static string Run() { var sb=new System.Text.StringBuilder();
  foreach (var n in new[]{"R-1","R-2","R-19_60","R-19_30","R-19_40","A-2b","A-2a","R-24a_dir","R-3","A-32b","R-19_50"}) {
    var pf=Resources.Load<GameObject>("Placas/"+n); if(pf==null){sb.Append(n+":null | ");continue;}
    var rs=pf.GetComponentsInChildren<MeshFilter>(); Bounds b=new Bounds(); bool t=false;
    foreach(var mf in rs){ if(!mf.sharedMesh) continue; var mb=mf.sharedMesh.bounds; var m=pf.transform.worldToLocalMatrix*mf.transform.localToWorldMatrix;
      for(int i=0;i<8;i++){ var c=mb.center+Vector3.Scale(mb.extents,new Vector3((i&1)*2-1,((i>>1)&1)*2-1,((i>>2)&1)*2-1)); var w=m.MultiplyPoint3x4(c); if(!t){b=new Bounds(w,Vector3.zero);t=true;} else b.Encapsulate(w);} }
    sb.Append(n+": "+b.min.ToString("F2")+".."+b.max.ToString("F2")+" | "); }
  return sb.ToString(); } }
