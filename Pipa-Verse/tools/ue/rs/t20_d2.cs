using UnityEngine; using System.Text; using System.Linq; using System.Collections.Generic;
public static class Script {
  static string P(Transform t){ var s=t.name; while(t.parent){t=t.parent; s=t.name+"/"+s;} return s; }
  class Tri { public Vector3 a,b,c; public string dono; public string mat; public float ny; }
  static void Coleta(Renderer r, Bounds area, List<Tri> lista, float ymin, float ymax, bool soCima) {
    var mf = r.GetComponent<MeshFilter>(); if (!mf || !mf.sharedMesh) return; var m = mf.sharedMesh; var M = r.localToWorldMatrix;
    Vector3[] v; try { v = m.vertices; } catch { return; } if (v.Length==0) return;
    var w = new Vector3[v.Length]; for (int i=0;i<v.Length;i++) w[i]=M.MultiplyPoint3x4(v[i]);
    for (int s=0;s<m.subMeshCount;s++){ var idx=m.GetTriangles(s); var mat = s<r.sharedMaterials.Length && r.sharedMaterials[s]? r.sharedMaterials[s].name:"-";
      for(int i=0;i<idx.Length;i+=3){ var a=w[idx[i]];var b=w[idx[i+1]];var c=w[idx[i+2]];
        var n=Vector3.Cross(b-a,c-a); if(n.sqrMagnitude<1e-12) continue; n.Normalize(); if(soCima && n.y<0.9f) continue; if(Mathf.Abs(n.y)<0.9f) continue;
        float my=Mathf.Max(a.y,Mathf.Max(b.y,c.y)); if(my>ymax||Mathf.Min(a.y,Mathf.Min(b.y,c.y))<ymin) continue;
        if(Mathf.Max(a.x,Mathf.Max(b.x,c.x))<area.min.x||Mathf.Min(a.x,Mathf.Min(b.x,c.x))>area.max.x||Mathf.Max(a.z,Mathf.Max(b.z,c.z))<area.min.z||Mathf.Min(a.z,Mathf.Min(b.z,c.z))>area.max.z) continue;
        lista.Add(new Tri{a=a,b=b,c=c,dono=P(r.transform),mat=mat,ny=n.y}); } }
  }
  static bool H(Tri t, float x, float z, out float y){ y=0; float d=(t.b.z-t.c.z)*(t.a.x-t.c.x)+(t.c.x-t.b.x)*(t.a.z-t.c.z); if(Mathf.Abs(d)<1e-9f) return false;
    float l1=((t.b.z-t.c.z)*(x-t.c.x)+(t.c.x-t.b.x)*(z-t.c.z))/d, l2=((t.c.z-t.a.z)*(x-t.c.x)+(t.a.x-t.c.x)*(z-t.c.z))/d, l3=1-l1-l2;
    if(l1<-1e-4f||l2<-1e-4f||l3<-1e-4f) return false; y=l1*t.a.y+l2*t.b.y+l3*t.c.y; return true; }
  public static string Run() {
    var sb = new StringBuilder(); var L = GameObject.Find("PF_Shop_BarbeariaDaQuebrada");
    var est = L.GetComponentsInChildren<MeshRenderer>().Where(r=>r.name.StartsWith("SM_Interior_Estrutura")||r.name.StartsWith("SM_Interior_Detalhes")||r.name.StartsWith("SM_Facade")).ToArray();
    var bb = new Bounds(new Vector3(38.65f,0,52.95f), new Vector3(5.9f,2,3.4f)); // interior
    var tl = new List<Tri>(); foreach (var r in est) Coleta(r, bb, tl, -0.3f, 0.3f, true);
    var mats = tl.GroupBy(t=>t.dono.Split('/').Last()+"["+t.mat+"]").Select(g=>$"{g.Key}:{g.Count()} y{g.Min(t=>Mathf.Min(t.a.y,Mathf.Min(t.b.y,t.c.y))):F4}..{g.Max(t=>Mathf.Max(t.a.y,Mathf.Max(t.b.y,t.c.y))):F4}");
    sb.AppendLine("tris piso loja: "+string.Join(" | ",mats));
    var to = new List<Tri>();
    foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None)) { if(!r.enabled||!r.gameObject.activeInHierarchy) continue; if (r.transform.IsChildOf(L.transform)) continue; if (!r.bounds.Intersects(new Bounds(bb.center,bb.size+Vector3.one))) continue; Coleta(r, bb, to, -0.5f, 0.5f, false); }
    sb.AppendLine("tris outros: "+string.Join(" | ", to.GroupBy(t=>t.dono+"["+t.mat+"] ny"+(t.ny>0?"+":"-")).Select(g=>$"{g.Key}:{g.Count()} y{g.Min(t=>t.a.y):F4}..{g.Max(t=>t.a.y):F4}")));
    var cont = new Dictionary<string,int>(); var ex = new Dictionary<string,string>(); int pts=0, pv=0;
    for (float x=bb.min.x+0.025f;x<bb.max.x;x+=0.05f) for (float z=bb.min.z+0.025f;z<bb.max.z;z+=0.05f) {
      float best=-99; Tri bt=null; foreach(var t in tl){ if(H(t,x,z,out var y)&&y>best){best=y;bt=t;} }
      if (bt==null) continue; pts++; bool viz=false;
      foreach(var t in to){ if(H(t,x,z,out var y)&&y-best>-0.05f){ viz=true; var kk = bt.mat+" x "+t.dono+"["+t.mat+"] ny"+(t.ny>0?"+":"-"); cont[kk]=(cont.TryGetValue(kk,out var c)?c:0)+1; if(!ex.ContainsKey(kk)) ex[kk]=$"ex ({x:F2},{z:F2}) loja y={best:F4} outro y={y:F4} dy={(y-best)*1000:F1}mm"; } }
      if (viz) pv++;
    }
    sb.AppendLine($"pontos piso loja (grade 5 cm): {pts}  com outra superficie a <=5 cm abaixo ou acima: {pv}");
    foreach (var kv in cont.OrderByDescending(k=>k.Value)) sb.AppendLine($"   {kv.Value} pts  {kv.Key}  {ex[kv.Key]}");
    return sb.ToString();
  }}
