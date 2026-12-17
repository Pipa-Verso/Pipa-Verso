// componentes conexos da Sinalizacao_branca; lista traços isolados (sem outro traço a <=ARG m)
using UnityEngine; using System.Linq; using System.Collections.Generic; using System.Text;
public static class Script { public static string Run() { var sb=new StringBuilder(); float R=float.Parse("@ARG@",System.Globalization.CultureInfo.InvariantCulture);
  foreach (var g in Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).Where(m=>m.name.StartsWith("Sinalizacao_branca"))) {
    var m=g.sharedMesh; var v=m.vertices; var t=m.triangles; var W=g.transform.localToWorldMatrix; int n=v.Length; var p=Enumerable.Range(0,n).ToArray();
    System.Func<int,int> F=null; F=x=>p[x]==x?x:(p[x]=F(p[x]));
    var key=new Dictionary<string,int>(); for(int i=0;i<n;i++){ var k=$"{v[i].x:F3},{v[i].y:F3},{v[i].z:F3}"; if(key.TryGetValue(k,out int j)) p[F(i)]=F(j); else key[k]=i; }
    for(int i=0;i<t.Length;i+=3){ p[F(t[i+1])]=F(t[i]); p[F(t[i+2])]=F(t[i]); }
    var comps=Enumerable.Range(0,n).GroupBy(F).Select(c=>{ var ps=c.Select(i=>W.MultiplyPoint3x4(v[i])).ToList(); var b=new Bounds(ps[0],Vector3.zero); foreach(var q in ps) b.Encapsulate(q); return b; }).ToList();
    sb.Append($"{g.name}: comps={comps.Count} ");
    var iso=new List<Bounds>();
    var faixas=comps.Where(c=>Mathf.Min(c.size.x,c.size.z)>=0.35f&&Mathf.Max(c.size.x,c.size.z)>=2f&&Mathf.Max(c.size.x,c.size.z)<=6f).ToList();
    foreach(var a in comps){ float lx=a.size.x, lz=a.size.z; float L=Mathf.Max(lx,lz), w=Mathf.Min(lx,lz); if(w>0.25f||L<1f||L>5f) continue; var dir=lx>lz?Vector3.right:Vector3.forward;
      bool lado(float s){ foreach(var f in faixas){ var d=f.center-a.center; d.y=0; float along=Vector3.Dot(d,dir)*s; float perp=(d-dir*Vector3.Dot(d,dir)).magnitude; if(along>1f&&along<R&&perp<4f) return true; } return false; }
      if(lado(1)&&lado(-1)) iso.Add(a); }
    sb.Append($"isolados={iso.Count}: "+string.Join(" ",iso.Select(b=>$"({b.center.x:F1},{b.center.z:F1}|{b.size.x:F1}x{b.size.z:F1})"))+" || "); }
  return sb.ToString(); } }
