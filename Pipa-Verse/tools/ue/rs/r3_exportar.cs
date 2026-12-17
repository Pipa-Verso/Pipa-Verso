// R3 20/10: só leitura — exporta malhas (mundo) para OBJ: contexto das frentes G125/G126 + todos os *_Pedras da Vila
using UnityEngine; using UnityEditor; using System.Text; using System.Linq; using System.IO; using System.Collections.Generic;
public static class Script {
  static string P(Transform t){ var s=t.name; while(t.parent){t=t.parent; s=t.name+"/"+s;} return s; }
  static int vb;
  static void Exp(StringBuilder sb, Renderer r, Mesh m, Bounds? box){
    var tr=r.transform; var v=m.vertices; var uv=m.uv; bool hasuv=uv!=null&&uv.Length==v.Length;
    for(int s=0;s<m.subMeshCount;s++){
      var tri=m.GetTriangles(s); var mat=(s<r.sharedMaterials.Length&&r.sharedMaterials[s])?r.sharedMaterials[s].name:"null";
      var map=new Dictionary<int,int>(); var faces=new List<int>();
      for(int i=0;i<tri.Length;i+=3){
        var a=tr.TransformPoint(v[tri[i]]); var b=tr.TransformPoint(v[tri[i+1]]); var c=tr.TransformPoint(v[tri[i+2]]);
        if(box.HasValue && !box.Value.Contains((a+b+c)/3f)) continue;
        for(int k=0;k<3;k++){ int id=tri[i+k]; if(!map.ContainsKey(id)) map[id]=map.Count; faces.Add(map[id]); }
      }
      if(faces.Count==0) continue;
      sb.AppendLine("o "+P(r.transform).Replace(' ','_')+"|"+mat.Replace(' ','_'));
      var inv=new int[map.Count]; foreach(var kv in map) inv[kv.Value]=kv.Key;
      foreach(var id in inv){ var w=tr.TransformPoint(v[id]); sb.AppendLine($"v {w.x:F4} {w.y:F4} {w.z:F4}"); }
      foreach(var id in inv){ var t=hasuv?uv[id]:Vector2.zero; sb.AppendLine($"vt {t.x:F4} {t.y:F4}"); }
      for(int i=0;i<faces.Count;i+=3){ int a=faces[i]+vb+1,b=faces[i+1]+vb+1,c=faces[i+2]+vb+1; sb.AppendLine($"f {a}/{a} {b}/{b} {c}/{c}"); }
      vb+=map.Count;
    }
  }
  public static string Run(){
    var dir="D:/Pipa Verse/Pipa-Verse/tools/agentes_20-10/R3/dump/";
    var rs=Object.FindObjectsByType<Renderer>(FindObjectsInactive.Exclude,FindObjectsSortMode.None);
    var regs=new Dictionary<string,Bounds>();
    var b1=new Bounds(); b1.SetMinMax(new Vector3(-32,-1.5f,44),new Vector3(-13,7,62)); regs["ctx_G125"]=b1;
    var b2=new Bounds(); b2.SetMinMax(new Vector3(-71,-1.5f,44),new Vector3(-48,7,62)); regs["ctx_G126"]=b2;
    var log=new StringBuilder();
    foreach(var kv in regs){
      var sb=new StringBuilder(); vb=0; int n=0;
      foreach(var r in rs){ if(!r.enabled||!r.bounds.Intersects(kv.Value)) continue; if(r is SkinnedMeshRenderer) continue;
        var mf=r.GetComponent<MeshFilter>(); if(!mf||!mf.sharedMesh||!mf.sharedMesh.isReadable) { if(mf&&mf.sharedMesh) log.AppendLine("naoLegivel "+P(r.transform)); continue; }
        if(r.GetComponentInParent<LODGroup>()){ var lg=r.GetComponentInParent<LODGroup>(); var lods=lg.GetLODs(); if(lods.Length>0 && !lods[0].renderers.Contains(r)) continue; }
        Exp(sb,r,mf.sharedMesh,kv.Value); n++; }
      File.WriteAllText(dir+kv.Key+".obj",sb.ToString()); log.AppendLine(kv.Key+" objs="+n+" v="+vb);
    }
    { var sb=new StringBuilder(); vb=0; int n=0;
      foreach(var r in rs){ if(!r.name.EndsWith("_Pedras")) continue; if(!P(r.transform).Contains("Bairro_Vila")) continue;
        var mf=r.GetComponent<MeshFilter>(); if(!mf||!mf.sharedMesh) continue; if(!mf.sharedMesh.isReadable){log.AppendLine("naoLegivel "+r.name); continue;}
        Exp(sb,r,mf.sharedMesh,null); n++; }
      File.WriteAllText(dir+"vila_pedras.obj",sb.ToString()); log.AppendLine("pedras objs="+n+" v="+vb); }
    { var sb=new StringBuilder(); vb=0; int n=0;  // paredes das casas da Vila (footprint)
      foreach(var r in rs){ var p=P(r.transform); if(!p.Contains("Bairro_Vila/Vila_Casas/Casa_")) continue; if(!(r.name.Contains("_Paredes")||r.name.EndsWith("_Tijolo")||r.name.EndsWith("_Laje"))) continue;
        var mf=r.GetComponent<MeshFilter>(); if(!mf||!mf.sharedMesh||!mf.sharedMesh.isReadable) continue; Exp(sb,r,mf.sharedMesh,null); n++; }
      File.WriteAllText(dir+"vila_paredes.obj",sb.ToString()); log.AppendLine("paredes objs="+n+" v="+vb); }
    return log.ToString();
  }
}
