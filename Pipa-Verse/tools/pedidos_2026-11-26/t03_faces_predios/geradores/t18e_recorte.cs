using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.Text; using System.Linq; using System.Collections.Generic;
// T18 (rodada 3, versão final do recorte): refaz o recorte A partir das malhas ORIGINAIS (antes de qualquer T18), em PRECISÃO DUPLA
// (os triângulos de calçada têm até 38 m; em float o recorte deixava fitas de 5 mm e erros de 1–2 cm²). Para cada objeto de FORA,
// tira só a parte das faces horizontais que fica embaixo de uma face para cima opaca do piso/fachada da loja (fora até 20 mm abaixo ou 3 mm acima;
// fachada no alto: até 20 mm acima). Colisores não mudam. Substitui as malhas _t18/_t18c anteriores (apagadas). ARG: simular | aplicar
public static class Script {
  const string PASTA = "Assets/PipaVerse/Environment/Shops/Shared/MalhasCortadas";
  const string D = "D:/Pipa Verse/Pipa-Verse/tools/agentes_21-10/T18_piso_lojas/";
  struct V2 { public double x,y; public V2(double a,double b){x=a;y=b;} public static V2 operator+(V2 a,V2 b)=>new V2(a.x+b.x,a.y+b.y); public static V2 operator-(V2 a,V2 b)=>new V2(a.x-b.x,a.y-b.y); public static V2 operator*(V2 a,double k)=>new V2(a.x*k,a.y*k); }
  static string P(Transform t){ var s=t.name; while(t.parent){t=t.parent; s=t.name+"/"+s;} return s; }
  static bool Opaco(Material m){ if(!m) return false; if (m.HasProperty("_Surface") && m.GetFloat("_Surface")>0.5f) return false; return m.renderQueue < 2450; }
  static bool NaoLod0(Renderer r){ var lg=r.GetComponentInParent<LODGroup>(true); if(!lg) return false; var ls=lg.GetLODs(); for(int i=1;i<ls.Length;i++) if (ls[i].renderers.Contains(r) && !ls[0].renderers.Contains(r)) return true; return false; }
  static double Cross(V2 a, V2 b, V2 p){ return (b.x-a.x)*(p.y-a.y)-(b.y-a.y)*(p.x-a.x); }
  static double Area(List<V2> p){ double s=0; for(int i=0;i<p.Count;i++){ var a=p[i]; var b=p[(i+1)%p.Count]; s+=a.x*b.y-b.x*a.y; } return s/2; }
  static List<V2> Clip(List<V2> Pl, V2 a, V2 b, double sinal){ var R=new List<V2>(); if(Pl.Count==0) return R;
    for(int i=0;i<Pl.Count;i++){ var p=Pl[i]; var q=Pl[(i+1)%Pl.Count]; double dp=sinal*Cross(a,b,p), dq=sinal*Cross(a,b,q);
      if (dp>=0) R.Add(p); if ((dp>=0)!=(dq>=0)) { double t=dp/(dp-dq); R.Add(p+(q-p)*t); } } return R; }
  static List<List<V2>> Subtrair(List<V2> T, List<V2> C){ var res=new List<List<V2>>(); var resto=T;
    for(int i=0;i<C.Count && resto.Count>=3;i++){ var a=C[i]; var b=C[(i+1)%C.Count];
      var fora=Clip(resto,a,b,-1); if (fora.Count>=3 && System.Math.Abs(Area(fora))>1e-9) res.Add(fora); resto=Clip(resto,a,b,1); }
    return res; }
  class Src { public double acima; public List<V2> poly; public double y; public V2 mn, mx; public string loja; }
  public static string Run() {
    bool aplicar = "@ARG@"=="aplicar"; var sb=new StringBuilder();

    // [T03 26/11] Este script refaz as malhas _t18 a partir das ORIGINAIS (antes do T18): isso traria de volta as tampas
    // duplicadas que o T03 tirou (Casa_G121_Paredes_fec350_t18, Casa_G124_Paredes_fada75_cortada_semFundo). Só aplica se o
    // T03 for rodado logo depois: python tools/pedidos_2026-11-26/t03_faces_predios/plano_mundo.py e aplicar.py --aplicar.
    if (aplicar && !System.IO.File.Exists("D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-26/t03_faces_predios/REAPLICAR_T03_DEPOIS.ok"))
      return "ABORTADO (T03): crie REAPLICAR_T03_DEPOIS.ok na pasta do T03 e rode o T03 em seguida, senão as tampas duplicadas voltam";
    var lojas=new List<(string,Transform)>(); void Add(string n, string c){ var g=GameObject.Find(c); if(g) lojas.Add((n,g.transform)); else sb.AppendLine("NAO ACHEI "+c); }
    Add("Reelo Pipas (Vila)","ReeloCityBairros/Bairro_Vila/Lojas_Reelo/PF_Shop_ReeloPipas"); Add("Reelo Wear (Vila)","ReeloCityBairros/Bairro_Vila/Lojas_Reelo/PF_Shop_ReeloWear"); Add("Reelo Mecanica (Vila)","ReeloCityBairros/Bairro_Vila/Lojas_Reelo/PF_Shop_ReeloMecanica");
    foreach (var n in new[]{"bikes_vila","skate_vila","bikes_laje","skate_laje","bikes_centro","skate_centro"}) Add("Reelo "+n,"Lojas_Rodas/PF_loja_"+n);
    var excluir = lojas.Select(x=>x.Item2).ToList(); var barb=GameObject.Find("ReeloCityBairros/Bairro_Vila/Lojas_Reelo/PF_Shop_BarbeariaDaQuebrada"); if(barb) excluir.Add(barb.transform);
    var todos = Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None).Where(r=>r.enabled&&r.gameObject.activeInHierarchy).ToArray();
    var cand = todos.Where(r=>!excluir.Any(t=>r.transform.IsChildOf(t)) && !P(r.transform).Contains("Casa_G124") && !P(r.transform).StartsWith("Moradores")).ToArray();
    // malhas originais (antes de qualquer T18)
    var orig=new Dictionary<string,Mesh>();
    foreach (var l in System.IO.File.ReadAllLines(D+"antes/estado_malhas_antes.tsv")) { var c=l.Split('\t'); if (c.Length<4) continue; GlobalObjectId id; if(!GlobalObjectId.TryParse(c[3].Substring(4),out id)) continue; var m=GlobalObjectId.GlobalObjectIdentifierToObjectSlow(id) as Mesh; if(m) orig[c[0]]=m; }
    var srcs=new List<Src>();
    foreach (var (nome, raiz) in lojas) {
      var rl = raiz.GetComponentsInChildren<MeshRenderer>().Where(r=>r.enabled && !NaoLod0(r) && !r.name.StartsWith("SM_Calcada")).ToArray();
      var BL=rl[0].bounds; foreach(var r in rl) BL.Encapsulate(r.bounds); double y0=BL.min.y; int n0=srcs.Count;
      foreach (var r in rl) { var mf=r.GetComponent<MeshFilter>(); if(!mf||!mf.sharedMesh) continue; var m=mf.sharedMesh; var v=m.vertices; var M=r.localToWorldMatrix;
        for(int s=0;s<m.subMeshCount;s++){ if (s>=r.sharedMaterials.Length||!Opaco(r.sharedMaterials[s])) continue; var id=m.GetTriangles(s);
          for(int i=0;i<id.Length;i+=3){ var a=M.MultiplyPoint3x4(v[id[i]]); var b=M.MultiplyPoint3x4(v[id[i+1]]); var c=M.MultiplyPoint3x4(v[id[i+2]]);
            var nn=Vector3.Cross(b-a,c-a); if(nn.magnitude<2e-6f) continue; nn.Normalize(); if(nn.y<0.95f) continue;
            if (Mathf.Abs(a.y-b.y)>0.003f||Mathf.Abs(a.y-c.y)>0.003f) continue; bool alto=a.y>y0+0.6; if (alto && !r.name.Contains("Facade")) continue;
            var pl=new List<V2>{ new V2(a.x,a.z), new V2(b.x,b.z), new V2(c.x,c.z) }; if (Area(pl)<0) pl.Reverse();
            srcs.Add(new Src{poly=pl,y=((double)a.y+b.y+c.y)/3,mn=new V2(pl.Min(q=>q.x),pl.Min(q=>q.y)),mx=new V2(pl.Max(q=>q.x),pl.Max(q=>q.y)),loja=nome,acima=alto?0.020:0.003}); } } }
      sb.AppendLine($"== {nome}: faces-fonte = {srcs.Count-n0}"); }
    var grade=new Dictionary<(int,int),List<Src>>(); foreach (var s in srcs) for(int gx=(int)System.Math.Floor(s.mn.x); gx<=(int)System.Math.Floor(s.mx.x); gx++) for(int gz=(int)System.Math.Floor(s.mn.y); gz<=(int)System.Math.Floor(s.mx.y); gz++){ if(!grade.TryGetValue((gx,gz),out var L)) grade[(gx,gz)]=L=new List<Src>(); L.Add(s); }
    var Bsrc=new Bounds(); bool bi=false; foreach (var s in srcs){ var b=new Bounds(new Vector3((float)((s.mn.x+s.mx.x)/2),(float)s.y,(float)((s.mn.y+s.mx.y)/2)), new Vector3((float)(s.mx.x-s.mn.x)+0.05f,0.06f,(float)(s.mx.y-s.mn.y)+0.05f)); if(!bi){Bsrc=b;bi=true;} else Bsrc.Encapsulate(b); }
    int nMal=0, totRem=0, totNov=0; double totArea=0;
    foreach (var r in cand) { var mf=r.GetComponent<MeshFilter>(); if(!mf||!mf.sharedMesh) continue; if (!r.bounds.Intersects(Bsrc)) continue;
      string cam=P(r.transform); var atual=mf.sharedMesh; var m = orig.TryGetValue(cam,out var mo) ? mo : atual;
      var v=m.vertices; var M=r.localToWorldMatrix; var W=v.Select(x=>M.MultiplyPoint3x4(x)).ToArray();
      var novos=new List<(int a,int b,int c,List<V2> poly,int sub,bool ccw)>(); var tirar=new HashSet<(int,int)>(); var lojasR=new HashSet<string>(); double areaR=0;
      for(int s=0;s<m.subMeshCount;s++){ var id=m.GetTriangles(s);
        for(int i=0;i<id.Length;i+=3){ var a=W[id[i]]; var b=W[id[i+1]]; var c=W[id[i+2]];
          var n=Vector3.Cross(b-a,c-a); if(n.sqrMagnitude<1e-14f) continue; n.Normalize(); if(Mathf.Abs(n.y)<0.95f) continue;
          double tmnx=Mathf.Min(a.x,Mathf.Min(b.x,c.x)), tmxx=Mathf.Max(a.x,Mathf.Max(b.x,c.x)), tmnz=Mathf.Min(a.z,Mathf.Min(b.z,c.z)), tmxz=Mathf.Max(a.z,Mathf.Max(b.z,c.z));
          var cs=new HashSet<Src>(); for(int gx=(int)System.Math.Floor(tmnx); gx<=(int)System.Math.Floor(tmxx); gx++) for(int gz=(int)System.Math.Floor(tmnz); gz<=(int)System.Math.Floor(tmxz); gz++) if (grade.TryGetValue((gx,gz),out var L)) foreach (var q in L) cs.Add(q);
          if (cs.Count==0) continue;
          List<List<V2>> pecas=null; bool ccw=true; bool mexeu=false; double a0=0;
          foreach (var g in cs) { double dA=a.y-g.y, dB=b.y-g.y, dC=c.y-g.y; double dMax=System.Math.Max(dA,System.Math.Max(dB,dC)), dMin=System.Math.Min(dA,System.Math.Min(dB,dC));
            if (dMax>g.acima||dMax<-0.020||dMin<-0.25) continue;
            if (tmxx<=g.mn.x||tmnx>=g.mx.x||tmxz<=g.mn.y||tmnz>=g.mx.y) continue;
            if (pecas==null){ pecas=new List<List<V2>>{ new List<V2>{new V2(a.x,a.z),new V2(b.x,b.z),new V2(c.x,c.z)} }; ccw=Area(pecas[0])>0; if(!ccw) pecas[0].Reverse(); a0=System.Math.Abs(Area(pecas[0])); }
            var np=new List<List<V2>>(); foreach (var p in pecas) { double pbx=p.Min(q=>q.x), pby=p.Min(q=>q.y), pxx=p.Max(q=>q.x), pxy=p.Max(q=>q.y);
              if (pxx<=g.mn.x||pbx>=g.mx.x||pxy<=g.mn.y||pby>=g.mx.y) { np.Add(p); continue; } np.AddRange(Subtrair(p,g.poly)); }
            double aAntes=pecas.Sum(p=>System.Math.Abs(Area(p))), aDep=np.Sum(p=>System.Math.Abs(Area(p)));
            if (aAntes-aDep>1e-9) { mexeu=true; lojasR.Add(g.loja); pecas=np; } }
          if (!mexeu) continue; tirar.Add((s,i)); areaR+=a0-pecas.Sum(p=>System.Math.Abs(Area(p))); foreach (var p in pecas) novos.Add((id[i],id[i+1],id[i+2],p,s,ccw)); } }
      if (tirar.Count==0) { if (atual!=m) sb.AppendLine($"   !! {cam}: nada a recortar na original, mas a malha atual é {atual.name}"); continue; }
      nMal++; totRem+=tirar.Count; totArea+=areaR;
      sb.AppendLine($"   RECORTE {cam} [{m.name}] tris tirados {tirar.Count} -> pedaços {novos.Count}, área tirada {areaR:F3} m² (lojas: {string.Join(", ",lojasR)})");
      if (!aplicar) continue;
      var nm = Object.Instantiate(m); nm.name = r.name+"_t18";
      var inv=r.worldToLocalMatrix; var pos=new List<Vector3>(v); var nor=new List<Vector3>(); m.GetNormals(nor); var tan=new List<Vector4>(); m.GetTangents(tan); var col=new List<Color>(); m.GetColors(col);
      var uvs=new List<Vector4>[8]; for(int u=0;u<8;u++){ uvs[u]=new List<Vector4>(); m.GetUVs(u,uvs[u]); }
      var subs=new List<List<int>>(); for(int s=0;s<m.subMeshCount;s++){ var id=m.GetTriangles(s); var L=new List<int>(); for(int i=0;i<id.Length;i+=3){ if(tirar.Contains((s,i))) continue; L.Add(id[i]);L.Add(id[i+1]);L.Add(id[i+2]); } subs.Add(L); }
      foreach (var nv in novos) { var A=W[nv.a]; var B=W[nv.b]; var C=W[nv.c]; var A2=new V2(A.x,A.z); var B2=new V2(B.x,B.z); var C2=new V2(C.x,C.z);
        double d=Cross(A2,B2,C2); var idx=new List<int>();
        foreach (var p in nv.poly) { double wa=Cross(B2,C2,p)/d, wb=Cross(C2,A2,p)/d, wc=1-wa-wb; idx.Add(pos.Count);
          double wy=wa*A.y+wb*B.y+wc*C.y; pos.Add(inv.MultiplyPoint3x4(new Vector3((float)p.x,(float)wy,(float)p.y)));
          float fa=(float)wa, fb=(float)wb, fc=(float)wc;
          if (nor.Count>0) nor.Add((nor[nv.a]*fa+nor[nv.b]*fb+nor[nv.c]*fc).normalized);
          if (tan.Count>0) tan.Add(tan[nv.a]*fa+tan[nv.b]*fb+tan[nv.c]*fc);
          if (col.Count>0) col.Add(col[nv.a]*fa+col[nv.b]*fb+col[nv.c]*fc);
          for(int u=0;u<8;u++) if (uvs[u].Count>0) uvs[u].Add(uvs[u][nv.a]*fa+uvs[u][nv.b]*fb+uvs[u][nv.c]*fc); }
        for(int k=1;k+1<idx.Count;k++){ if (nv.ccw){ subs[nv.sub].Add(idx[0]); subs[nv.sub].Add(idx[k]); subs[nv.sub].Add(idx[k+1]); } else { subs[nv.sub].Add(idx[0]); subs[nv.sub].Add(idx[k+1]); subs[nv.sub].Add(idx[k]); } totNov++; } }
      nm.Clear(); nm.indexFormat = pos.Count>65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : m.indexFormat; nm.SetVertices(pos);
      if (nor.Count==pos.Count) nm.SetNormals(nor); if (tan.Count==pos.Count) nm.SetTangents(tan); if (col.Count==pos.Count) nm.SetColors(col);
      for(int u=0;u<8;u++) if (uvs[u].Count==pos.Count) nm.SetUVs(u,uvs[u]);
      nm.subMeshCount=subs.Count; for(int s=0;s<subs.Count;s++) nm.SetTriangles(subs[s],s,false); nm.RecalculateBounds();
      string arqTmp = AssetDatabase.GenerateUniqueAssetPath(PASTA+"/"+nm.name+"_novo.asset"); AssetDatabase.CreateAsset(nm, arqTmp);
      var velho=AssetDatabase.GetAssetPath(atual);
      Undo.RecordObject(mf,"t18e"); mf.sharedMesh = nm; PrefabUtility.RecordPrefabInstancePropertyModifications(mf); EditorUtility.SetDirty(mf);
      if (velho.StartsWith(PASTA) && (velho.Contains("_t18"))) { AssetDatabase.DeleteAsset(velho); sb.AppendLine("      apagada a malha substituída "+velho); }
      // nome final limpo
      string final=PASTA+"/"+r.name+"_t18.asset"; if (AssetDatabase.LoadAssetAtPath<Object>(final)!=null) { AssetDatabase.DeleteAsset(final); sb.AppendLine("      apagada a malha antiga da 1ª rodada "+final); }
      if (AssetDatabase.LoadAssetAtPath<Object>(final)==null) { var e=AssetDatabase.MoveAsset(arqTmp, final); sb.AppendLine("      malha nova "+(string.IsNullOrEmpty(e)?final:arqTmp+" ("+e+")")); } else sb.AppendLine("      malha nova "+arqTmp);
    }
    sb.AppendLine($"malhas recortadas={nMal} tris tirados={totRem} tris novos={totNov} área tirada={totArea:F3} m²");
    if (aplicar) { AssetDatabase.SaveAssets(); var cena = EditorSceneManager.GetActiveScene(); EditorSceneManager.MarkSceneDirty(cena); sb.AppendLine("cena salva="+EditorSceneManager.SaveScene(cena));
      System.IO.File.AppendAllText(D+"aplicacao.txt", "\n\nT18 rodada 3 — saída de tools/ue/rs/t18e_recorte.cs (aplicar, recorte final em precisão dupla a partir das originais), "+System.DateTime.Now.ToString("dd/MM/yyyy HH:mm:ss")+"\n"+sb.ToString()); }
    return sb.ToString();
  }
}
