using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.Text; using System.Linq; using System.Collections.Generic; using System.Globalization;
// T18 (21/10, rodada 3): ZERO superfície coplanar no piso de TODAS as lojas (menos a barbearia, T20).
// A) Recorta, só na malha VISUAL dos objetos de FORA, toda face horizontal que fica embaixo de uma face para cima (opaca) do piso/fachada/estrutura
//    da loja a até 20 mm abaixo (ou 3 mm acima). Corte exato pelo triângulo da loja (sem recuo), atributos interpolados. Colisores não mudam.
// B) Mancha de óleo transparente da Mecânica: sobe o objeto até ficar 15 mm acima de tudo que está embaixo.
// C) Bikes/racks expostos na calçada (SM_Calcada_* das lojas de rodas): cada bike e cada rack sobe o necessário para encostar (0,5 mm) na calçada.
// ARG: simular | aplicar
public static class Script {
  const string PASTA = "Assets/PipaVerse/Environment/Shops/Shared/MalhasCortadas";
  const string D = "D:/Pipa Verse/Pipa-Verse/tools/agentes_21-10/T18_piso_lojas/";
  static CultureInfo CI = CultureInfo.InvariantCulture;
  static string P(Transform t){ var s=t.name; while(t.parent){t=t.parent; s=t.name+"/"+s;} return s; }
  static bool Opaco(Material m){ if(!m) return false; if (m.HasProperty("_Surface") && m.GetFloat("_Surface")>0.5f) return false; return m.renderQueue < 2450; }
  static bool NaoLod0(Renderer r){ var lg=r.GetComponentInParent<LODGroup>(true); if(!lg) return false; var ls=lg.GetLODs(); for(int i=1;i<ls.Length;i++) if (ls[i].renderers.Contains(r) && !ls[0].renderers.Contains(r)) return true; return false; }
  static float Cross(Vector2 a, Vector2 b, Vector2 p){ return (b.x-a.x)*(p.y-a.y)-(b.y-a.y)*(p.x-a.x); }
  static float Area(List<Vector2> p){ float s=0; for(int i=0;i<p.Count;i++){ var a=p[i]; var b=p[(i+1)%p.Count]; s+=a.x*b.y-b.x*a.y; } return s/2; }
  static List<Vector2> Clip(List<Vector2> Pl, Vector2 a, Vector2 b, float sinal){ var R=new List<Vector2>(); if(Pl.Count==0) return R;
    for(int i=0;i<Pl.Count;i++){ var p=Pl[i]; var q=Pl[(i+1)%Pl.Count]; float dp=sinal*Cross(a,b,p), dq=sinal*Cross(a,b,q);
      if (dp>=0) R.Add(p); if ((dp>=0)!=(dq>=0)) { float t=dp/(dp-dq); R.Add(p+(q-p)*t); } } return R; }
  static List<List<Vector2>> Subtrair(List<Vector2> T, List<Vector2> C){ var res=new List<List<Vector2>>(); var resto=T;
    for(int i=0;i<C.Count && resto.Count>=3;i++){ var a=C[i]; var b=C[(i+1)%C.Count];
      var fora=Clip(resto,a,b,-1); if (fora.Count>=3 && Mathf.Abs(Area(fora))>1e-7f) res.Add(fora); resto=Clip(resto,a,b,1); }
    return res; }
  static bool Bary(Vector3 a, Vector3 b, Vector3 c, float x, float z, out float y){ y=0;
    float d=(b.z-c.z)*(a.x-c.x)+(c.x-b.x)*(a.z-c.z); if(Mathf.Abs(d)<1e-9f) return false;
    float l1=((b.z-c.z)*(x-c.x)+(c.x-b.x)*(z-c.z))/d, l2=((c.z-a.z)*(x-c.x)+(a.x-c.x)*(z-c.z))/d, l3=1-l1-l2;
    if(l1<-1e-4f||l2<-1e-4f||l3<-1e-4f) return false; y=l1*a.y+l2*b.y+l3*c.y; return true; }
  class Src { public float acima=0.003f; public List<Vector2> poly; public float y; public Vector2 mn, mx; public string loja; }
  class Lojas { public string nome; public Transform raiz; }
  public static List<(string,Transform)> ListaLojas(StringBuilder sb){
    var l=new List<(string,Transform)>(); void Add(string n, string c){ var g=GameObject.Find(c); if(g) l.Add((n,g.transform)); else sb.AppendLine("NAO ACHEI "+c); }
    Add("Reelo Pipas (Vila)","ReeloCityBairros/Bairro_Vila/Lojas_Reelo/PF_Shop_ReeloPipas");
    Add("Reelo Wear (Vila)","ReeloCityBairros/Bairro_Vila/Lojas_Reelo/PF_Shop_ReeloWear");
    Add("Reelo Mecanica (Vila)","ReeloCityBairros/Bairro_Vila/Lojas_Reelo/PF_Shop_ReeloMecanica");
    foreach (var n in new[]{"bikes_vila","skate_vila","bikes_laje","skate_laje","bikes_centro","skate_centro"}) Add("Reelo "+n,"Lojas_Rodas/PF_loja_"+n);
    return l; }
  public static string Run() {
    bool aplicar = "@ARG@"=="aplicar"; var sb=new StringBuilder(); var est=new StringBuilder();

    // [T03 26/11] Este script refaz as malhas _t18 a partir das ORIGINAIS (antes do T18): isso traria de volta as tampas
    // duplicadas que o T03 tirou (Casa_G121_Paredes_fec350_t18, Casa_G124_Paredes_fada75_cortada_semFundo). Só aplica se o
    // T03 for rodado logo depois: python tools/pedidos_2026-11-26/t03_faces_predios/plano_mundo.py e aplicar.py --aplicar.
    if (aplicar && !System.IO.File.Exists("D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-26/t03_faces_predios/REAPLICAR_T03_DEPOIS.ok"))
      return "ABORTADO (T03): crie REAPLICAR_T03_DEPOIS.ok na pasta do T03 e rode o T03 em seguida, senão as tampas duplicadas voltam";
    var lojas = ListaLojas(sb);
    var excluir = lojas.Select(x=>x.Item2).ToList();
    var barb=GameObject.Find("ReeloCityBairros/Bairro_Vila/Lojas_Reelo/PF_Shop_BarbeariaDaQuebrada"); if(barb) excluir.Add(barb.transform);
    var todos = Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None).Where(r=>r.enabled&&r.gameObject.activeInHierarchy).ToArray();
    var cand = todos.Where(r=>!excluir.Any(t=>r.transform.IsChildOf(t)) && !P(r.transform).Contains("Casa_G124") && !P(r.transform).StartsWith("Moradores")).ToArray();
    // ---------- A) fontes: faces para cima opacas do piso/fachada/estrutura de cada loja ----------
    var srcs=new List<Src>();
    foreach (var (nome, raiz) in lojas) {
      var rl = raiz.GetComponentsInChildren<MeshRenderer>().Where(r=>r.enabled && !NaoLod0(r) && !r.name.StartsWith("SM_Calcada")).ToArray();
      var BL=rl[0].bounds; foreach(var r in rl) BL.Encapsulate(r.bounds); float y0=BL.min.y; int n0=srcs.Count;
      foreach (var r in rl) { var mf=r.GetComponent<MeshFilter>(); if(!mf||!mf.sharedMesh) continue; var m=mf.sharedMesh; var v=m.vertices; var M=r.localToWorldMatrix;
        for(int s=0;s<m.subMeshCount;s++){ if (s>=r.sharedMaterials.Length||!Opaco(r.sharedMaterials[s])) continue; var id=m.GetTriangles(s);
          for(int i=0;i<id.Length;i+=3){ var a=M.MultiplyPoint3x4(v[id[i]]); var b=M.MultiplyPoint3x4(v[id[i+1]]); var c=M.MultiplyPoint3x4(v[id[i+2]]);
            var nn=Vector3.Cross(b-a,c-a); if(nn.magnitude<2e-6f) continue; nn.Normalize(); if(nn.y<0.95f) continue;
            if (Mathf.Abs(a.y-b.y)>0.003f||Mathf.Abs(a.y-c.y)>0.003f) continue; if (a.y>y0+0.6f && !r.name.Contains("Facade")) continue;
            var pl=new List<Vector2>{ new Vector2(a.x,a.z), new Vector2(b.x,b.z), new Vector2(c.x,c.z) }; if (Area(pl)<0) pl.Reverse();
            srcs.Add(new Src{poly=pl,y=(a.y+b.y+c.y)/3,mn=new Vector2(pl.Min(q=>q.x),pl.Min(q=>q.y)),mx=new Vector2(pl.Max(q=>q.x),pl.Max(q=>q.y)),loja=nome, acima=(a.y>y0+0.6f? 0.020f : 0.003f)}); } } }
      sb.AppendLine($"== {nome}: faces-fonte (para cima, opacas, até 60 cm da base y={y0:F3}) = {srcs.Count-n0}");
    }
    // grade espacial 1 m
    var grade=new Dictionary<(int,int),List<Src>>(); foreach (var s in srcs) for(int gx=Mathf.FloorToInt(s.mn.x); gx<=Mathf.FloorToInt(s.mx.x); gx++) for(int gz=Mathf.FloorToInt(s.mn.y); gz<=Mathf.FloorToInt(s.mx.y); gz++){ if(!grade.TryGetValue((gx,gz),out var L)) grade[(gx,gz)]=L=new List<Src>(); L.Add(s); }
    var Bsrc=new Bounds(); bool bi=false; foreach (var s in srcs){ var b=new Bounds(new Vector3((s.mn.x+s.mx.x)/2,s.y,(s.mn.y+s.mx.y)/2), new Vector3(s.mx.x-s.mn.x+0.05f,0.06f,s.mx.y-s.mn.y+0.05f)); if(!bi){Bsrc=b;bi=true;} else Bsrc.Encapsulate(b); }
    int nMal=0, totRem=0, totNov=0;
    foreach (var r in cand) { var mf=r.GetComponent<MeshFilter>(); if(!mf||!mf.sharedMesh) continue; var bo=r.bounds; if (!bo.Intersects(Bsrc)) continue;
      var m=mf.sharedMesh; var v=m.vertices; var M=r.localToWorldMatrix; var W=v.Select(x=>M.MultiplyPoint3x4(x)).ToArray();
      var novos=new List<(int a,int b,int c,List<Vector2> poly,int sub,bool ccw)>(); var tirar=new HashSet<(int,int)>(); var lojasR=new HashSet<string>();
      for(int s=0;s<m.subMeshCount;s++){ var id=m.GetTriangles(s);
        for(int i=0;i<id.Length;i+=3){ var a=W[id[i]]; var b=W[id[i+1]]; var c=W[id[i+2]];
          var n=Vector3.Cross(b-a,c-a); if(n.sqrMagnitude<1e-14f) continue; n.Normalize(); if(Mathf.Abs(n.y)<0.95f) continue;
          float tmnx=Mathf.Min(a.x,Mathf.Min(b.x,c.x)), tmxx=Mathf.Max(a.x,Mathf.Max(b.x,c.x)), tmnz=Mathf.Min(a.z,Mathf.Min(b.z,c.z)), tmxz=Mathf.Max(a.z,Mathf.Max(b.z,c.z));
          var cs=new HashSet<Src>(); for(int gx=Mathf.FloorToInt(tmnx); gx<=Mathf.FloorToInt(tmxx); gx++) for(int gz=Mathf.FloorToInt(tmnz); gz<=Mathf.FloorToInt(tmxz); gz++) if (grade.TryGetValue((gx,gz),out var L)) foreach (var q in L) cs.Add(q);
          if (cs.Count==0) continue;
          List<List<Vector2>> pecas=null; bool ccw=true; bool mexeu=false;
          foreach (var g in cs) { float dA=a.y-g.y, dB=b.y-g.y, dC=c.y-g.y;
            float dMax=Mathf.Max(dA,Mathf.Max(dB,dC)), dMin=Mathf.Min(dA,Mathf.Min(dB,dC)); if (dMax>g.acima||dMax<-0.020f||dMin<-0.25f) continue; // fora não fica acima; algum vértice a <=20 mm abaixo (inclui face inclinada); o resto fica escondido sob a loja
            if (tmxx<=g.mn.x||tmnx>=g.mx.x||tmxz<=g.mn.y||tmnz>=g.mx.y) continue;
            if (pecas==null){ pecas=new List<List<Vector2>>{ new List<Vector2>{new Vector2(a.x,a.z),new Vector2(b.x,b.z),new Vector2(c.x,c.z)} }; ccw=Area(pecas[0])>0; if(!ccw) pecas[0].Reverse(); }
            var np=new List<List<Vector2>>(); foreach (var p in pecas) { var pb=new Vector2(p.Min(q=>q.x),p.Min(q=>q.y)); var px=new Vector2(p.Max(q=>q.x),p.Max(q=>q.y));
              if (px.x<=g.mn.x||pb.x>=g.mx.x||px.y<=g.mn.y||pb.y>=g.mx.y) { np.Add(p); continue; } np.AddRange(Subtrair(p,g.poly)); }
            float aAntes=pecas.Sum(p=>Mathf.Abs(Area(p))), aDep=np.Sum(p=>Mathf.Abs(Area(p)));
            if (aAntes-aDep>1e-7f) { mexeu=true; lojasR.Add(g.loja); pecas=np; } }
          if (!mexeu) continue; tirar.Add((s,i)); foreach (var p in pecas) if (Mathf.Abs(Area(p))>1e-7f) novos.Add((id[i],id[i+1],id[i+2],p,s,ccw)); } }
      if (tirar.Count==0) continue;
      nMal++; totRem+=tirar.Count;
      sb.AppendLine($"   RECORTE {P(r.transform)} [{m.name}] tris tirados {tirar.Count} -> pedaços {novos.Count} (lojas: {string.Join(", ",lojasR)})");
      est.AppendLine($"{P(r.transform)}\tmalha={m.name}\tasset={AssetDatabase.GetAssetPath(m)}\tgid={GlobalObjectId.GetGlobalObjectIdSlow(m)}");
      if (!aplicar) continue;
      var nm = Object.Instantiate(m); nm.name = m.name.Replace("_t18c","").Replace("_t18","")+"_t18c";
      var pos=new List<Vector3>(v); var nor=new List<Vector3>(); m.GetNormals(nor); var tan=new List<Vector4>(); m.GetTangents(tan); var col=new List<Color>(); m.GetColors(col);
      var uvs=new List<Vector4>[8]; for(int u=0;u<8;u++){ uvs[u]=new List<Vector4>(); m.GetUVs(u,uvs[u]); }
      var subs=new List<List<int>>(); for(int s=0;s<m.subMeshCount;s++){ var id=m.GetTriangles(s); var L=new List<int>(); for(int i=0;i<id.Length;i+=3){ if(tirar.Contains((s,i))) continue; L.Add(id[i]);L.Add(id[i+1]);L.Add(id[i+2]); } subs.Add(L); }
      foreach (var nv in novos) { var A=W[nv.a]; var B=W[nv.b]; var C=W[nv.c]; var A2=new Vector2(A.x,A.z); var B2=new Vector2(B.x,B.z); var C2=new Vector2(C.x,C.z);
        float d=Cross(A2,B2,C2); var idx=new List<int>();
        foreach (var p in nv.poly) { float wa=Cross(B2,C2,p)/d, wb=Cross(C2,A2,p)/d, wc=1-wa-wb; idx.Add(pos.Count);
          pos.Add(v[nv.a]*wa+v[nv.b]*wb+v[nv.c]*wc);
          if (nor.Count>0) nor.Add((nor[nv.a]*wa+nor[nv.b]*wb+nor[nv.c]*wc).normalized);
          if (tan.Count>0) tan.Add(tan[nv.a]*wa+tan[nv.b]*wb+tan[nv.c]*wc);
          if (col.Count>0) col.Add(col[nv.a]*wa+col[nv.b]*wb+col[nv.c]*wc);
          for(int u=0;u<8;u++) if (uvs[u].Count>0) uvs[u].Add(uvs[u][nv.a]*wa+uvs[u][nv.b]*wb+uvs[u][nv.c]*wc); }
        for(int k=1;k+1<idx.Count;k++){ if (nv.ccw){ subs[nv.sub].Add(idx[0]); subs[nv.sub].Add(idx[k]); subs[nv.sub].Add(idx[k+1]); } else { subs[nv.sub].Add(idx[0]); subs[nv.sub].Add(idx[k+1]); subs[nv.sub].Add(idx[k]); } totNov++; } }
      nm.Clear(); nm.indexFormat = pos.Count>65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : m.indexFormat; nm.SetVertices(pos);
      if (nor.Count==pos.Count) nm.SetNormals(nor); if (tan.Count==pos.Count) nm.SetTangents(tan); if (col.Count==pos.Count) nm.SetColors(col);
      for(int u=0;u<8;u++) if (uvs[u].Count==pos.Count) nm.SetUVs(u,uvs[u]);
      nm.subMeshCount=subs.Count; for(int s=0;s<subs.Count;s++) nm.SetTriangles(subs[s],s,false); nm.RecalculateBounds();
      string arq = AssetDatabase.GenerateUniqueAssetPath(PASTA+"/"+r.name.Replace("/","_")+"_t18c.asset"); AssetDatabase.CreateAsset(nm, arq);
      var velho=AssetDatabase.GetAssetPath(m);
      Undo.RecordObject(mf,"t18c"); mf.sharedMesh = nm; PrefabUtility.RecordPrefabInstancePropertyModifications(mf); EditorUtility.SetDirty(mf);
      if (velho.StartsWith(PASTA) && velho.EndsWith("_t18c.asset")) { AssetDatabase.DeleteAsset(velho); sb.AppendLine("      apagada a malha substituída "+velho); }
    }
    sb.AppendLine($"A) malhas recortadas={nMal} tris tirados={totRem} tris novos={totNov}");
    // ---------- B) óleo da Mecânica ----------
    var oleo=GameObject.Find("ReeloCityBairros/Bairro_Vila/Lojas_Reelo/PF_Shop_ReeloMecanica/SM_Shop_ReeloMecanica/SM_Rampa_ReeloMecanica");
    if (oleo) { var orr=oleo.GetComponent<MeshRenderer>(); var om=oleo.GetComponent<MeshFilter>().sharedMesh; var OM=orr.localToWorldMatrix; var ov=om.vertices.Select(x=>OM.MultiplyPoint3x4(x)).ToArray();
      var ob=orr.bounds; ob.Expand(new Vector3(0.1f,0.2f,0.1f));
      var chao=cand.Concat(lojas.First(x=>x.Item1.Contains("Mecanica")).Item2.GetComponentsInChildren<MeshRenderer>().Where(r=>r.gameObject!=oleo && r.enabled)).Where(r=>r.bounds.Intersects(ob)).ToArray();
      var tris=new List<(Vector3,Vector3,Vector3,string)>();
      foreach (var r in chao){ var m=r.GetComponent<MeshFilter>()?.sharedMesh; if(!m) continue; var M=r.localToWorldMatrix; var w=m.vertices.Select(x=>M.MultiplyPoint3x4(x)).ToArray(); var id=m.triangles;
        for(int i=0;i<id.Length;i+=3){ var a=w[id[i]]; var b=w[id[i+1]]; var c=w[id[i+2]]; if (Mathf.Abs(Vector3.Cross(b-a,c-a).normalized.y)<0.95f) continue; if (Mathf.Max(a.y,Mathf.Max(b.y,c.y))<ob.min.y||Mathf.Min(a.y,Mathf.Min(b.y,c.y))>ob.max.y) continue; tris.Add((a,b,c,r.name)); } }
      float gap=9; string sob=""; var oid=om.triangles; var amostras=oid.Distinct().Select(i=>ov[i]).ToList(); for(int i=0;i<oid.Length;i+=3) amostras.Add((ov[oid[i]]+ov[oid[i+1]]+ov[oid[i+2]])/3);
      foreach (var p in amostras){ foreach (var t in tris){ float y; if(!Bary(t.Item1,t.Item2,t.Item3,p.x,p.z,out y)) continue; if (y>p.y+0.05f) continue; if (p.y-y<gap){gap=p.y-y; sob=t.Item4;} } }
      float sobe = gap<0.015f ? 0.015f-gap : 0f;
      sb.AppendLine($"B) óleo: menor folga atual {gap*1000:F1} mm (sobre {sob}); sobe {sobe*1000:F1} mm -> folga 15 mm");
      if (sobe>0) { est.AppendLine($"{P(oleo.transform)}\tlp={oleo.transform.localPosition.x.ToString("R",CI)},{oleo.transform.localPosition.y.ToString("R",CI)},{oleo.transform.localPosition.z.ToString("R",CI)}\t-\t-");
        if (aplicar) { Undo.RecordObject(oleo.transform,"t18c"); oleo.transform.localPosition += new Vector3(0,sobe/oleo.transform.parent.lossyScale.y,0); PrefabUtility.RecordPrefabInstancePropertyModifications(oleo.transform); EditorUtility.SetDirty(oleo.transform); } } }
    // ---------- C) bikes/racks da calçada ----------
    foreach (var (nome, raiz) in lojas.Where(x=>x.Item2.name.StartsWith("PF_loja_"))) {
      foreach (var cr in raiz.GetComponentsInChildren<MeshRenderer>().Where(r=>r.enabled && r.name.StartsWith("SM_Calcada") && !NaoLod0(r))) {
        var mf=cr.GetComponent<MeshFilter>(); var m=mf.sharedMesh; var M=cr.localToWorldMatrix; var bv=m.vertices; var W=bv.Select(x=>M.MultiplyPoint3x4(x)).ToArray(); int nv=bv.Length;
        var par=Enumerable.Range(0,nv).ToArray(); int F(int x){ while(par[x]!=x){ par[x]=par[par[x]]; x=par[x]; } return x; } void U(int a,int b){ a=F(a); b=F(b); if(a!=b) par[a]=b; }
        var fix=new bool[nv]; for(int s=0;s<m.subMeshCount;s++){ bool ehFix = s<cr.sharedMaterials.Length && cr.sharedMaterials[s] && cr.sharedMaterials[s].name.Contains("_acm"); var id=m.GetTriangles(s); for(int i=0;i<id.Length;i+=3){ U(id[i],id[i+1]); U(id[i],id[i+2]); if(ehFix){fix[id[i]]=fix[id[i+1]]=fix[id[i+2]]=true;} } }
        var mapa=new Dictionary<Vector3Int,int>(); for(int i=0;i<nv;i++){ var k=Vector3Int.RoundToInt(W[i]*2000); if(mapa.TryGetValue(k,out var o)) U(i,o); else mapa[k]=i; }
        var comps=Enumerable.Range(0,nv).GroupBy(F).Select(g=>g.ToArray()).ToList();
        // agrupa componentes (bike = peças de bike que se tocam; rack/placa = peças _acm que se tocam)
        var cb=comps.Select(c=>{ var b=new Bounds(W[c[0]],Vector3.zero); foreach(var i in c) b.Encapsulate(W[i]); b.Expand(0.006f); return b; }).ToList();
        var cf=comps.Select(c=>c.Count(i=>fix[i])*2>c.Length).ToList();
        var gp=Enumerable.Range(0,comps.Count).ToArray(); int G(int x){ while(gp[x]!=x){ gp[x]=gp[gp[x]]; x=gp[x]; } return x; }
        for(int i=0;i<comps.Count;i++) for(int j=i+1;j<comps.Count;j++) if (cf[i]==cf[j] && cb[i].Intersects(cb[j])) { int a=G(i), b=G(j); if(a!=b) gp[a]=b; }
        var grupos=Enumerable.Range(0,comps.Count).GroupBy(G).Select(g=>g.SelectMany(ci=>comps[ci]).ToArray()).ToList();
        // chão: faces para cima de tudo menos este objeto
        var bb=cr.bounds; bb.Expand(new Vector3(0.2f,0.3f,0.2f));
        var tris=new List<(Vector3,Vector3,Vector3)>();
        foreach (var r in todos.Where(r=>r!=cr && r.bounds.Intersects(bb) && !NaoLod0(r))){ var mm=r.GetComponent<MeshFilter>()?.sharedMesh; if(!mm) continue; var MM=r.localToWorldMatrix; var w=mm.vertices.Select(x=>MM.MultiplyPoint3x4(x)).ToArray(); var id=mm.triangles;
          for(int i=0;i<id.Length;i+=3){ var a=w[id[i]]; var b=w[id[i+1]]; var c=w[id[i+2]]; if (Vector3.Cross(b-a,c-a).normalized.y<0.7f) continue; if (Mathf.Max(a.y,Mathf.Max(b.y,c.y))<bb.min.y||Mathf.Min(a.y,Mathf.Min(b.y,c.y))>bb.min.y+0.4f) continue;
            if (Mathf.Max(a.x,Mathf.Max(b.x,c.x))<bb.min.x||Mathf.Min(a.x,Mathf.Min(b.x,c.x))>bb.max.x||Mathf.Max(a.z,Mathf.Max(b.z,c.z))<bb.min.z||Mathf.Min(a.z,Mathf.Min(b.z,c.z))>bb.max.z) continue; tris.Add((a,b,c)); } }
        float Chao(Vector3 p){ float best=-99; foreach (var t in tris){ float y; if (Bary(t.Item1,t.Item2,t.Item3,p.x,p.z,out y) && y<p.y+0.12f) best=Mathf.Max(best,y);} return best; }
        var delta=new float[nv]; bool algum=false; int gi=0;
        foreach (var g in grupos) { gi++; float ymin=g.Min(i=>W[i].y); float pen=-9, folgaMin=9; foreach (var i in g){ if (W[i].y>ymin+0.06f) continue; float h=Chao(W[i]); if(h<-50) continue; pen=Mathf.Max(pen,h-W[i].y); folgaMin=Mathf.Min(folgaMin,W[i].y-h); }
          bool ehFix=g.Count(i=>fix[i])*2>g.Length; var gb=new Bounds(W[g[0]],Vector3.zero); foreach(var i in g) gb.Encapsulate(W[i]);
          if (pen<-1) { sb.AppendLine($"   C) {nome} {cr.name} grupo{gi} ({(ehFix?"rack/placa":"bike")}) sem chão embaixo"); continue; }
          float sobe = pen>0.0005f ? pen+0.0005f : 0f;
          sb.AppendLine($"   C) {nome} {cr.name} grupo{gi} ({(ehFix?"rack/placa":"bike")}, x {gb.min.x:F2}..{gb.max.x:F2}, base y {ymin:F3}, {g.Length} vért): entra {Mathf.Max(0,pen)*1000:F1} mm -> sobe {sobe*1000:F1} mm");
          if (sobe>0){ algum=true; foreach (var i in g) delta[i]=sobe; } }
        if (!algum) continue;
        est.AppendLine($"{P(cr.transform)}\tmalha={m.name}\tasset={AssetDatabase.GetAssetPath(m)}\tgid={GlobalObjectId.GetGlobalObjectIdSlow(m)}");
        if (!aplicar) continue;
        var nm=Object.Instantiate(m); nm.name=m.name.Replace("_t18c","")+"_"+raiz.name.Replace("PF_loja_","")+"_t18c";
        var inv=cr.worldToLocalMatrix; var nvv=new Vector3[nv]; for(int i=0;i<nv;i++) nvv[i]= delta[i]>0 ? inv.MultiplyPoint3x4(W[i]+new Vector3(0,delta[i],0)) : bv[i];
        nm.vertices=nvv; nm.RecalculateBounds();
        string arq=AssetDatabase.GenerateUniqueAssetPath(PASTA+"/"+nm.name+".asset"); AssetDatabase.CreateAsset(nm,arq);
        Undo.RecordObject(mf,"t18c"); mf.sharedMesh=nm; PrefabUtility.RecordPrefabInstancePropertyModifications(mf); EditorUtility.SetDirty(mf);
      } }
    System.IO.Directory.CreateDirectory(D+"antes2");
    if (aplicar) {
      var arqE=D+"antes2/estado_antes2.tsv"; var ja=System.IO.File.Exists(arqE)? System.IO.File.ReadAllLines(arqE).ToList() : new List<string>();
      foreach (var l in est.ToString().Split(new[]{'\n','\r'}, System.StringSplitOptions.RemoveEmptyEntries)) if (!ja.Any(j=>j.Split('\t')[0]==l.Split('\t')[0])) ja.Add(l);
      System.IO.File.WriteAllLines(arqE, ja); // mantém o estado de ANTES da 1ª aplicação desta rodada
      AssetDatabase.SaveAssets();
      var cena = EditorSceneManager.GetActiveScene(); EditorSceneManager.MarkSceneDirty(cena); bool ok=EditorSceneManager.SaveScene(cena);
      sb.AppendLine("cena salva="+ok);
      System.IO.File.AppendAllText(D+"aplicacao.txt", "\n\nT18 rodada 3 — saída de tools/ue/rs/t18c_corrigir.cs (aplicar), "+System.DateTime.Now.ToString("dd/MM/yyyy HH:mm:ss")+"\n"+sb.ToString());
    } else System.IO.File.WriteAllText(D+"antes2/simulacao_antes2.tsv", est.ToString());
    return sb.ToString();
  }
}
