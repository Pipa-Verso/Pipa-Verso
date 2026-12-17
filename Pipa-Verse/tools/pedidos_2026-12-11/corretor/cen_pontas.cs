// acha pontas arredondadas (cul-de-sac) nas malhas de asfalto: célula de 14 m cujas arestas de borda (orientadas) cobrem ≥ 6 de 12 setores de 30°
using UnityEngine; using System.Linq; using System.Collections.Generic; using System.Text;
public static class Script { public static string Run() { var sb=new StringBuilder(); var res=new List<string>();
  foreach(var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude,FindObjectsSortMode.None)){ if(!r.enabled) continue; var ms=r.sharedMaterials; var mf=r.GetComponent<MeshFilter>(); if(!mf||!mf.sharedMesh||!mf.sharedMesh.isReadable) continue; if(r.name.Contains("LOD1")||r.name.Contains("LOD2")) continue;
    var m=mf.sharedMesh; var v=m.vertices; var W=r.transform.localToWorldMatrix;
    for(int s=0;s<m.subMeshCount&&s<ms.Length;s++){ if(!ms[s]||!ms[s].name.ToLower().Contains("asfalt")) continue; var t=m.GetTriangles(s);
      var cnt=new Dictionary<(long,long),int>(); var dir=new Dictionary<(long,long),(Vector3,Vector3)>();
      long K(Vector3 p)=> ((long)Mathf.RoundToInt(p.x*50))*1000003L+Mathf.RoundToInt(p.z*50);
      for(int i=0;i<t.Length;i+=3){ var A=W.MultiplyPoint3x4(v[t[i]]);var B=W.MultiplyPoint3x4(v[t[i+1]]);var C=W.MultiplyPoint3x4(v[t[i+2]]); if(Vector3.Cross(B-A,C-A).normalized.y<0.7f) continue; var P=new[]{A,B,C};
        for(int e=0;e<3;e++){ var a=P[e]; var b=P[(e+1)%3]; long ka=K(a),kb=K(b); var key= ka<kb?(ka,kb):(kb,ka); cnt[key]=cnt.TryGetValue(key,out int q)?q+1:1; dir[key]=(a,b);} }
      var cel=new Dictionary<(int,int),(int mask,int n,float y)>();
      foreach(var kv in cnt){ if(kv.Value!=1) continue; var (a,b)=dir[kv.Key]; var d=b-a; if(d.magnitude>2.5f||d.magnitude<0.05f) continue; float ang=Mathf.Atan2(d.z,d.x)*Mathf.Rad2Deg; int sec=((int)Mathf.Floor((ang+360)/30))%12; var c=(a+b)/2; var ck=(Mathf.FloorToInt(c.x/14),Mathf.FloorToInt(c.z/14)); cel.TryGetValue(ck,out var o); cel[ck]=(o.mask|(1<<sec),o.n+1,c.y); }
      foreach(var kv in cel){ int bits=0; for(int i=0;i<12;i++) if((kv.Value.mask>>i&1)==1) bits++; if(bits>=6&&kv.Value.n>=8) res.Add($"{r.name}/{ms[s].name} célula({kv.Key.Item1*14},{kv.Key.Item2*14}) setores={bits} arestas={kv.Value.n} y={kv.Value.y:F2}"); } } }
  return string.Join(" | ",res); } }
