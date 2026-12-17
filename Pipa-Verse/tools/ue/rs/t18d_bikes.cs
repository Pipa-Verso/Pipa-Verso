using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.Text; using System.Linq; using System.Collections.Generic;
// T18 (rodada 3): bikes expostas na calçada das lojas Reelo Bikes (Vila, Laje, Centro) — OBJETOS SÓLIDOS.
// Cada bike (grupo de peças que se tocam) fica com o pneu ENCOSTADO na calçada (0,5 mm, nem enterrada nem flutuando)
// e afastada do rack o necessário para nenhuma peça ficar dentro do tubo do rack (folga 1 mm). Racks/placa: base encostada (0,5 mm).
// ARG: simular | aplicar
public static class Script {
  const string PASTA = "Assets/PipaVerse/Environment/Shops/Shared/MalhasCortadas";
  const string D = "D:/Pipa Verse/Pipa-Verse/tools/agentes_21-10/T18_piso_lojas/";
  static string P(Transform t){ var s=t.name; while(t.parent){t=t.parent; s=t.name+"/"+s;} return s; }
  static bool NaoLod0(Renderer r){ var lg=r.GetComponentInParent<LODGroup>(true); if(!lg) return false; var ls=lg.GetLODs(); for(int i=1;i<ls.Length;i++) if (ls[i].renderers.Contains(r) && !ls[0].renderers.Contains(r)) return true; return false; }
  static bool Bary(Vector3 a, Vector3 b, Vector3 c, float x, float z, out float y){ y=0;
    float d=(b.z-c.z)*(a.x-c.x)+(c.x-b.x)*(a.z-c.z); if(Mathf.Abs(d)<1e-10f) return false;
    float l1=((b.z-c.z)*(x-c.x)+(c.x-b.x)*(z-c.z))/d, l2=((c.z-a.z)*(x-c.x)+(a.x-c.x)*(z-c.z))/d, l3=1-l1-l2;
    if(l1<-1e-4f||l2<-1e-4f||l3<-1e-4f) return false; y=l1*a.y+l2*b.y+l3*c.y; return true; }
  static Vector3 Fechado(Vector3 p, Vector3 a, Vector3 b, Vector3 c){ var ab=b-a; var ac=c-a; var ap=p-a; float d1=Vector3.Dot(ab,ap), d2=Vector3.Dot(ac,ap); if(d1<=0&&d2<=0) return a;
    var bp=p-b; float d3=Vector3.Dot(ab,bp), d4=Vector3.Dot(ac,bp); if(d3>=0&&d4<=d3) return b; float vc=d1*d4-d3*d2; if(vc<=0&&d1>=0&&d3<=0) return a+ab*(d1/(d1-d3));
    var cp=p-c; float d5=Vector3.Dot(ab,cp), d6=Vector3.Dot(ac,cp); if(d6>=0&&d5<=d6) return c; float vb=d5*d2-d1*d6; if(vb<=0&&d2>=0&&d6<=0) return a+ac*(d2/(d2-d6));
    float va=d3*d6-d5*d4; if(va<=0&&(d4-d3)>=0&&(d5-d6)>=0) return b+(c-b)*((d4-d3)/((d4-d3)+(d5-d6))); float den=1/(va+vb+vc); return a+ab*(vb*den)+ac*(vc*den); }
  public static string Run() {
    bool aplicar="@ARG@"=="aplicar"; var sb=new StringBuilder(); var est=new StringBuilder();
    var todos=Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None).Where(r=>r.enabled&&r.gameObject.activeInHierarchy).ToArray();
    foreach (var loja in new[]{"bikes_vila","bikes_laje","bikes_centro"}) {
      var raiz=GameObject.Find("Lojas_Rodas/PF_loja_"+loja); if(!raiz){ sb.AppendLine("NAO ACHEI "+loja); continue; }
      foreach (var cr in raiz.GetComponentsInChildren<MeshRenderer>().Where(r=>r.enabled && r.name.StartsWith("SM_Calcada") && !NaoLod0(r))) {
        var mf=cr.GetComponent<MeshFilter>(); var m=mf.sharedMesh; var M=cr.localToWorldMatrix; var bv=m.vertices; var W=bv.Select(x=>M.MultiplyPoint3x4(x)).ToArray(); int nv=bv.Length;
        var par=Enumerable.Range(0,nv).ToArray(); int F(int x){ while(par[x]!=x){ par[x]=par[par[x]]; x=par[x]; } return x; } void U(int a,int b){ a=F(a); b=F(b); if(a!=b) par[a]=b; }
        var fix=new bool[nv]; var usado=new bool[nv];
        for(int s=0;s<m.subMeshCount;s++){ bool f=s<cr.sharedMaterials.Length&&cr.sharedMaterials[s]&&cr.sharedMaterials[s].name.Contains("_acm"); var id=m.GetTriangles(s); for(int i=0;i<id.Length;i+=3){ U(id[i],id[i+1]); U(id[i],id[i+2]); usado[id[i]]=usado[id[i+1]]=usado[id[i+2]]=true; if(f){fix[id[i]]=fix[id[i+1]]=fix[id[i+2]]=true;} } }
        var mapa=new Dictionary<Vector3Int,int>(); for(int i=0;i<nv;i++){ var k=Vector3Int.RoundToInt(W[i]*2000); if(mapa.TryGetValue(k,out var o)) U(i,o); else mapa[k]=i; }
        var comps=Enumerable.Range(0,nv).Where(i=>usado[i]).GroupBy(F).Select(g=>g.ToArray()).ToList();
        var cb=comps.Select(c=>{ var b=new Bounds(W[c[0]],Vector3.zero); foreach(var i in c) b.Encapsulate(W[i]); b.Expand(0.006f); return b; }).ToList();
        var cf=comps.Select(c=>c.Count(i=>fix[i])*2>c.Length).ToList();
        var gp=Enumerable.Range(0,comps.Count).ToArray(); int G(int x){ while(gp[x]!=x){ gp[x]=gp[gp[x]]; x=gp[x]; } return x; }
        for(int i=0;i<comps.Count;i++) for(int j=i+1;j<comps.Count;j++) if (cf[i]==cf[j] && cb[i].Intersects(cb[j])) { int a=G(i), b=G(j); if(a!=b) gp[a]=b; }
        var grupos=Enumerable.Range(0,comps.Count).GroupBy(G).Select(g=>(g.SelectMany(ci=>comps[ci]).ToArray(), cf[g.First()])).ToList();
        var bb=cr.bounds; bb.Expand(new Vector3(0.2f,0.3f,0.2f));
        var tris=new List<(Vector3,Vector3,Vector3)>();
        foreach (var r in todos.Where(r=>r!=cr && r.bounds.Intersects(bb) && !NaoLod0(r))){ var mm=r.GetComponent<MeshFilter>()?.sharedMesh; if(!mm) continue; var MM=r.localToWorldMatrix; var w=mm.vertices.Select(x=>MM.MultiplyPoint3x4(x)).ToArray(); var id=mm.triangles;
          for(int i=0;i<id.Length;i+=3){ var a=w[id[i]]; var b=w[id[i+1]]; var c=w[id[i+2]]; if (Vector3.Cross(b-a,c-a).normalized.y<0.7f) continue; if (Mathf.Max(a.y,Mathf.Max(b.y,c.y))<bb.min.y||Mathf.Min(a.y,Mathf.Min(b.y,c.y))>bb.min.y+0.4f) continue;
            if (Mathf.Max(a.x,Mathf.Max(b.x,c.x))<bb.min.x||Mathf.Min(a.x,Mathf.Min(b.x,c.x))>bb.max.x||Mathf.Max(a.z,Mathf.Max(b.z,c.z))<bb.min.z||Mathf.Min(a.z,Mathf.Min(b.z,c.z))>bb.max.z) continue; tris.Add((a,b,c)); } }
        float Chao(Vector3 p){ float best=-99; foreach (var t in tris){ float y; if (Bary(t.Item1,t.Item2,t.Item3,p.x,p.z,out y) && y<p.y+0.12f) best=Mathf.Max(best,y);} return best; }
        var N=new Vector3[nv]; System.Array.Copy(W,N,nv); bool mudou=false; int gi=0;
        // 1) racks/placa: base encostada
        foreach (var (g,ehFix) in grupos.Where(x=>x.Item2)) { gi++; float ymin=g.Min(i=>N[i].y); float folga=9; foreach (var i in g){ if (N[i].y>ymin+0.03f) continue; float h=Chao(N[i]); if(h<-50) continue; folga=Mathf.Min(folga,N[i].y-h); }
          if (folga>8) continue; float dy=0.0005f-folga; if (Mathf.Abs(dy)<0.0002f) dy=0; if (dy!=0){ foreach (var i in g) N[i].y+=dy; mudou=true; }
          sb.AppendLine($"  {loja} rack/placa {gi}: folga antes {folga*1000:F1} mm -> move {dy*1000:F1} mm"); }
        var rt=new List<(Vector3,Vector3,Vector3)>(); for(int s=0;s<m.subMeshCount;s++){ if(!(s<cr.sharedMaterials.Length&&cr.sharedMaterials[s]&&cr.sharedMaterials[s].name.Contains("_acm"))) continue; var id=m.GetTriangles(s); for(int i=0;i<id.Length;i+=3) rt.Add((N[id[i]],N[id[i+1]],N[id[i+2]])); }
        // 2) bikes: encostar no chão e sair de dentro do rack
        foreach (var (g,ehFix) in grupos.Where(x=>!x.Item2)) { gi++; float ymin=g.Min(i=>N[i].y); float folga=9; foreach (var i in g){ if (N[i].y>ymin+0.03f) continue; float h=Chao(N[i]); if(h<-50) continue; folga=Mathf.Min(folga,N[i].y-h); }
          float dy= folga<8 ? 0.0005f-folga : 0; if (Mathf.Abs(dy)<0.0002f) dy=0; foreach (var i in g) N[i].y+=dy;
          var desl=Vector3.zero; int it=0; int dentro=0; float fundo=0;
          for (it=0; it<6; it++) { dentro=0; fundo=0; Vector3 nfundo=Vector3.zero;
            foreach (var i in g){ var p=N[i]+desl; float bd=9; Vector3 bn=Vector3.up, bq=p; foreach (var q in rt){ var cp=Fechado(p,q.Item1,q.Item2,q.Item3); float dd=(p-cp).sqrMagnitude; if (dd<bd){bd=dd; bq=cp; bn=Vector3.Cross(q.Item2-q.Item1,q.Item3-q.Item1).normalized;} }
              bd=Mathf.Sqrt(bd); if (bd<0.03f && Vector3.Dot(p-bq,bn)<-1e-4f){ dentro++; if (bd>fundo){fundo=bd; nfundo=bn;} } }
            if (dentro==0) break; var h=new Vector3(nfundo.x,0,nfundo.z); if (h.sqrMagnitude<1e-6f) h=Vector3.forward; h.Normalize(); desl+=h*(fundo+0.001f); }
          foreach (var i in g) N[i]+=desl; if (dy!=0||desl!=Vector3.zero) mudou=true;
          sb.AppendLine($"  {loja} bike {gi} ({g.Length} vért): folga no chão antes {folga*1000:F1} mm -> sobe/desce {dy*1000:F1} mm; afastada do rack {desl.magnitude*1000:F1} mm ({desl.x*1000:F1},{desl.z*1000:F1}) em {it} passos; peças dentro do rack no fim: {dentro}"); }
        if (!mudou) continue;
        est.AppendLine($"{P(cr.transform)}\tmalha={m.name}\tasset={AssetDatabase.GetAssetPath(m)}\tgid={GlobalObjectId.GetGlobalObjectIdSlow(m)}");
        if (!aplicar) continue;
        var nm=Object.Instantiate(m); nm.name=cr.name+"_"+loja+"_t18c"; var inv=cr.worldToLocalMatrix; var nvv=new Vector3[nv]; for(int i=0;i<nv;i++) nvv[i]=inv.MultiplyPoint3x4(N[i]);
        nm.vertices=nvv; nm.RecalculateBounds();
        string arq=AssetDatabase.GenerateUniqueAssetPath(PASTA+"/"+nm.name+".asset"); AssetDatabase.CreateAsset(nm,arq);
        var velho=AssetDatabase.GetAssetPath(m);
        Undo.RecordObject(mf,"t18d"); mf.sharedMesh=nm; PrefabUtility.RecordPrefabInstancePropertyModifications(mf); EditorUtility.SetDirty(mf);
        if (velho.StartsWith(PASTA) && velho.EndsWith("_t18c.asset")) { AssetDatabase.DeleteAsset(velho); sb.AppendLine("  apagada a malha substituída "+velho); }
        sb.AppendLine("  nova malha "+arq);
      } }
    if (aplicar) {
      var arqE=D+"antes2/estado_antes2.tsv"; var ja=System.IO.File.Exists(arqE)? System.IO.File.ReadAllLines(arqE).ToList() : new List<string>();
      foreach (var l in est.ToString().Split(new[]{'\n','\r'}, System.StringSplitOptions.RemoveEmptyEntries)) if (!ja.Any(j=>j.Split('\t')[0]==l.Split('\t')[0])) ja.Add(l);
      System.IO.File.WriteAllLines(arqE, ja);
      AssetDatabase.SaveAssets(); var cena=EditorSceneManager.GetActiveScene(); EditorSceneManager.MarkSceneDirty(cena); sb.AppendLine("cena salva="+EditorSceneManager.SaveScene(cena));
      System.IO.File.AppendAllText(D+"aplicacao.txt", "\n\nT18 rodada 3 — saída de tools/ue/rs/t18d_bikes.cs (aplicar), "+System.DateTime.Now.ToString("dd/MM/yyyy HH:mm:ss")+"\n"+sb.ToString());
    }
    return sb.ToString(); } }
