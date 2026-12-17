using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic;
// T22 (29/10): só leitura — mede faceta (ângulo entre faces vizinhas, por comprimento de aresta) de tudo que é desenhado na barbearia
public static class Script {
  public static string Run() {
    var raiz=GameObject.Find("ReeloCityBairros/Bairro_Vila/Lojas_Reelo/PF_Shop_BarbeariaDaQuebrada"); var s=new System.Text.StringBuilder();
    var extra=GameObject.Find("Interiores/Interior_barbearia");
    var rs=new List<Renderer>(); if(raiz) rs.AddRange(raiz.GetComponentsInChildren<Renderer>(true)); if(extra) rs.AddRange(extra.GetComponentsInChildren<Renderer>(true));
    s.AppendLine("renderers="+rs.Count);
    var vistos=new HashSet<Mesh>();
    foreach (var r in rs) { Mesh m=null; if (r is MeshRenderer) m=r.GetComponent<MeshFilter>()?.sharedMesh; else if (r is SkinnedMeshRenderer sk) m=sk.sharedMesh; if(!m||!vistos.Add(m)) continue;
      if(!m.isReadable){ s.AppendLine(Caminho(r.transform)+" | "+m.name+" | não legível"); continue; }
      var v=m.vertices; var t=m.triangles; int nt=t.Length/3; var sc=r.transform.lossyScale; float esc=Mathf.Abs(sc.x);
      // vértices soldados por posição
      var id=new Dictionary<Vector3Int,int>(); var w=new int[v.Length]; for(int i=0;i<v.Length;i++){ var k=new Vector3Int(Mathf.RoundToInt(v[i].x*1e4f),Mathf.RoundToInt(v[i].y*1e4f),Mathf.RoundToInt(v[i].z*1e4f)); if(!id.TryGetValue(k,out var q)){q=id.Count;id[k]=q;} w[i]=q; }
      var fn=new Vector3[nt]; var fa=new float[nt]; for(int f=0;f<nt;f++){ var c=Vector3.Cross(v[t[3*f+1]]-v[t[3*f]],v[t[3*f+2]]-v[t[3*f]]); fa[f]=c.magnitude*0.5f*esc*esc; fn[f]=c.normalized; }
      var ar=new Dictionary<long,List<int>>(); for(int f=0;f<nt;f++) for(int e=0;e<3;e++){ int a=w[t[3*f+e]], b=w[t[3*f+(e+1)%3]]; long k=a<b?((long)a<<32)|(uint)b:((long)b<<32)|(uint)a; if(!ar.TryGetValue(k,out var l)){l=new List<int>(2);ar[k]=l;} l.Add(f); }
      double tot=0,f12=0,f30=0,f60=0; int n12=0;
      var pos=new Vector3[id.Count]; for(int i=0;i<v.Length;i++) pos[w[i]]=v[i];
      foreach (var kv in ar) { if(kv.Value.Count!=2) continue; int A=kv.Value[0],B=kv.Value[1]; if(fa[A]<1e-4f||fa[B]<1e-4f) continue; // faces de pelo menos 1 cm²
        float ang=Vector3.Angle(fn[A],fn[B]); float L=(pos[(int)(kv.Key>>32)]-pos[(int)(kv.Key&0xffffffff)]).magnitude*esc; tot+=L;
        if(ang>=12&&ang<30){f12+=L;n12++;} else if(ang>=30&&ang<60) f30+=L; else if(ang>=60) f60+=L; }
      if(tot<=0) continue;
      s.AppendLine(Caminho(r.transform)+" | "+m.name+" | tris "+nt+" | aresta 12-30°: "+(100*f12/tot).ToString("F1")+"% ("+n12+") | 30-60°: "+(100*f30/tot).ToString("F1")+"% | >60°: "+(100*f60/tot).ToString("F1")+"%"); }
    return s.ToString(); }
  static string Caminho(Transform t){ var p=t.name; while(t.parent){t=t.parent;p=t.name+"/"+p;} return p.Replace("ReeloCityBairros/Bairro_Vila/Lojas_Reelo/PF_Shop_BarbeariaDaQuebrada/",""); } }
