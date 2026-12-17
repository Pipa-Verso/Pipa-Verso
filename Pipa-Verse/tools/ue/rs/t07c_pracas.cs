// T07 v3: leitura — manchas de MalhaViaria/Pracas_novas e lotes livres (top hit) em toda a cidade, com o que há em cima
using UnityEngine; using UnityEditor; using System.Linq; using System.Text; using System.Collections.Generic;
public static class Script {
  static string Cam(Transform t){ string s=t.name; for(var p=t.parent;p;p=p.parent) s=p.name+"/"+s; return s; }
  public static string Run() {
    float x0=-215,z0=-135; int W=1220,H=700; var g=new int[W*H]; var cache=new Dictionary<Collider,int>();
    int Tipo(Collider c){ if(cache.TryGetValue(c,out var k)) return k; var l=Cam(c.transform).ToLowerInvariant(); k = l.Contains("pracas_novas")?2 : (l.Contains("quadras_novas_lotes")||l.Contains("bairro_praca/quarteirao_"))?1 : 0; cache[c]=k; return k; }
    for(int j=0;j<H;j++) for(int i=0;i<W;i++){ if(Physics.Raycast(new Vector3(x0+i+0.5f,150,z0+j+0.5f),Vector3.down,out var h,300,~0,QueryTriggerInteraction.Ignore)) g[j*W+i]=Tipo(h.collider); }
    var sb=new StringBuilder(); var vis=new bool[W*H];
    var rs=Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None).Where(r=>r.enabled && r.bounds.size.x<60 && r.bounds.size.z<60 && r.bounds.size.y>0.2f).ToList();
    var cel=new Dictionary<long,List<Renderer>>(); foreach(var r in rs){ int i=Mathf.FloorToInt(r.bounds.center.x-x0), j=Mathf.FloorToInt(r.bounds.center.z-z0); if(i<0||j<0||i>=W||j>=H) continue; long k=(long)j*W+i; if(!cel.TryGetValue(k,out var L)) cel[k]=L=new List<Renderer>(); L.Add(r);} 
    foreach(int tipo in new[]{2,1}) {
      sb.AppendLine(tipo==2?"== PRACAS_NOVAS (manchas >= 60 m2)":"== LOTE LIVRE (top hit = lote) manchas >= 150 m2");
      for(int s=0;s<W*H;s++){ if(vis[s]||g[s]!=tipo) continue; var q=new Queue<int>(); q.Enqueue(s); vis[s]=true; var cells=new List<int>();
        while(q.Count>0){ int c=q.Dequeue(); cells.Add(c); int ci=c%W, cj=c/W; foreach(var (di,dj) in new[]{(1,0),(-1,0),(0,1),(0,-1)}){ int ni=ci+di,nj=cj+dj; if(ni<0||nj<0||ni>=W||nj>=H) continue; int n=nj*W+ni; if(!vis[n]&&g[n]==tipo){vis[n]=true;q.Enqueue(n);} } }
        if(cells.Count < (tipo==2?60:150)) continue;
        int mi=cells.Min(c=>c%W), ma=cells.Max(c=>c%W), mj=cells.Min(c=>c/W), mb=cells.Max(c=>c/W);
        var objs=cells.SelectMany(c=>cel.TryGetValue(c,out var L)?L:new List<Renderer>()).Select(r=>{ var p=Cam(r.transform).Split('/'); return p.Length>2? p[1]+"/"+p[2].Split('_')[0] : p.Last(); }).GroupBy(x=>x).OrderByDescending(x=>x.Count()).Take(6).Select(x=>x.Key+"×"+x.Count());
        sb.AppendLine($"  area={cells.Count} x={x0+mi:F0}..{x0+ma+1:F0} z={z0+mj:F0}..{z0+mb+1:F0} objs: {string.Join(", ",objs)}"); }
    }
    return sb.ToString();
  }
}
