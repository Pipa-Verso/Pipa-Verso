using UnityEngine; using UnityEditor; using System.Text; using System.Linq; using System.Collections.Generic; using System.Globalization;
// T18 rodada 3: MEDIÇÃO (só leitura). Mede o estado ANTES (troca temporária das malhas originais, sem salvar) e o ATUAL.
// 1) pontos (grade 5 cm) das faces para cima opacas da loja com face horizontal de FORA (todos os LODs) a <=20 mm, a >=1 mm da borda do triângulo de fora
// 2) óleo transparente: folga até o chão
// 3) bikes/racks da calçada: quanto entra no chão / folga
// 4) soleira: ponto a ponto (grade 5 cm, loja +60 cm em volta) a superfície de cima que se vê — conta buraco/grama/rebaixo criados
public static class Script {
  const string D="D:/Pipa Verse/Pipa-Verse/tools/agentes_21-10/T18_piso_lojas/";
  static CultureInfo CI=CultureInfo.InvariantCulture;
  static string P(Transform t){ var s=t.name; while(t.parent){t=t.parent; s=t.name+"/"+s;} return s; }
  static bool Opaco(Material m){ if(!m) return false; if (m.HasProperty("_Surface") && m.GetFloat("_Surface")>0.5f) return false; return m.renderQueue < 2450; }
  static bool NaoLod0(Renderer r){ var lg=r.GetComponentInParent<LODGroup>(true); if(!lg) return false; var ls=lg.GetLODs(); for(int i=1;i<ls.Length;i++) if (ls[i].renderers.Contains(r) && !ls[0].renderers.Contains(r)) return true; return false; }
  class T { public Vector3 a,b,c; public string nome, mat; public bool opaco; public float ny; public Vector2 mn,mx; }
  static bool Bary(T t, float x, float z, float margem, out float y){ y=0; var a=t.a; var b=t.b; var c=t.c;
    float d=(b.z-c.z)*(a.x-c.x)+(c.x-b.x)*(a.z-c.z); if(Mathf.Abs(d)<1e-10f) return false;
    float l1=((b.z-c.z)*(x-c.x)+(c.x-b.x)*(z-c.z))/d, l2=((c.z-a.z)*(x-c.x)+(a.x-c.x)*(z-c.z))/d, l3=1-l1-l2;
    if (margem==0) margem=-0.0003f; // tolerância em METROS (não baricêntrica: triângulos de 38 m davam 4 mm de folga)
    { // distância à borda >= margem
      float e1=Vector2.Distance(new Vector2(b.x,b.z),new Vector2(c.x,c.z)), e2=Vector2.Distance(new Vector2(c.x,c.z),new Vector2(a.x,a.z)), e3=Vector2.Distance(new Vector2(a.x,a.z),new Vector2(b.x,b.z));
      float ar2=Mathf.Abs(d); if (l1*ar2/Mathf.Max(e1,1e-6f)<margem||l2*ar2/Mathf.Max(e2,1e-6f)<margem||l3*ar2/Mathf.Max(e3,1e-6f)<margem) return false; }
    y=l1*a.y+l2*b.y+l3*c.y; return true; }
  static List<T> Tris(Renderer r, Bounds B, float minAbsNy){ var L=new List<T>(); var mf=r.GetComponent<MeshFilter>(); var m=mf?mf.sharedMesh:null; if(!m) return L; var M=r.localToWorldMatrix; var v=m.vertices.Select(x=>M.MultiplyPoint3x4(x)).ToArray();
    for(int s=0;s<m.subMeshCount;s++){ var mat=s<r.sharedMaterials.Length?r.sharedMaterials[s]:null; var id=m.GetTriangles(s);
      for(int i=0;i<id.Length;i+=3){ var a=v[id[i]]; var b=v[id[i+1]]; var c=v[id[i+2]]; var n=Vector3.Cross(b-a,c-a); if(n.sqrMagnitude<1e-14f) continue; n.Normalize(); if (Mathf.Abs(n.y)<minAbsNy) continue;
        var mn=new Vector2(Mathf.Min(a.x,Mathf.Min(b.x,c.x)),Mathf.Min(a.z,Mathf.Min(b.z,c.z))); var mx=new Vector2(Mathf.Max(a.x,Mathf.Max(b.x,c.x)),Mathf.Max(a.z,Mathf.Max(b.z,c.z)));
        if (mx.x<B.min.x||mn.x>B.max.x||mx.y<B.min.z||mn.y>B.max.z) continue; float my=Mathf.Min(a.y,Mathf.Min(b.y,c.y)), My=Mathf.Max(a.y,Mathf.Max(b.y,c.y)); if (My<B.min.y||my>B.max.y) continue;
        L.Add(new T{a=a,b=b,c=c,nome=r.name,mat=mat?mat.name:"-",opaco=Opaco(mat),ny=n.y,mn=mn,mx=mx}); } } return L; }
  class Grade { Dictionary<(int,int),List<T>> g=new Dictionary<(int,int),List<T>>(); const float C=0.5f;
    public Grade(IEnumerable<T> ts){ foreach (var t in ts) for(int x=Mathf.FloorToInt(t.mn.x/C); x<=Mathf.FloorToInt(t.mx.x/C); x++) for(int z=Mathf.FloorToInt(t.mn.y/C); z<=Mathf.FloorToInt(t.mx.y/C); z++){ if(!g.TryGetValue((x,z),out var L)) g[(x,z)]=L=new List<T>(); L.Add(t);} }
    static readonly List<T> V=new List<T>(); public List<T> Em(float x,float z){ return g.TryGetValue((Mathf.FloorToInt(x/C),Mathf.FloorToInt(z/C)),out var L)?L:V; } }
  public static string Run() {
    var sb=new StringBuilder();
    var lojas=new List<(string,Transform)>(); void Add(string n,string c){ var g=GameObject.Find(c); if(g) lojas.Add((n,g.transform)); else sb.AppendLine("NAO ACHEI "+c); }
    Add("Reelo Pipas (Vila)","ReeloCityBairros/Bairro_Vila/Lojas_Reelo/PF_Shop_ReeloPipas");
    Add("Reelo Wear (Vila)","ReeloCityBairros/Bairro_Vila/Lojas_Reelo/PF_Shop_ReeloWear");
    Add("Reelo Mecanica (Vila)","ReeloCityBairros/Bairro_Vila/Lojas_Reelo/PF_Shop_ReeloMecanica");
    foreach (var n in new[]{"bikes_vila","skate_vila","bikes_laje","skate_laje","bikes_centro","skate_centro"}) Add("Reelo "+n,"Lojas_Rodas/PF_loja_"+n);
    var barb=GameObject.Find("ReeloCityBairros/Bairro_Vila/Lojas_Reelo/PF_Shop_BarbeariaDaQuebrada");
    // troca ANTES
    var trocas=new List<(MeshFilter,Mesh)>(); var movs=new List<(Transform,Vector3)>();
    void Antes(){ foreach (var arq in new[]{D+"antes/estado_malhas_antes.tsv", D+"antes2/estado_antes2.tsv"}) { if(!System.IO.File.Exists(arq)) continue;
      foreach (var l in System.IO.File.ReadAllLines(arq)) { var c=l.Split('\t'); if (c.Length<4) continue; var go=GameObject.Find(c[0]); if(!go) continue;
        if (c[1].StartsWith("lp=")) { var v=c[1].Substring(3).Split(','); movs.Add((go.transform,go.transform.localPosition)); go.transform.localPosition=new Vector3(float.Parse(v[0],CI),float.Parse(v[1],CI),float.Parse(v[2],CI)); continue; }
        var g=c[3].StartsWith("gid=")?c[3].Substring(4):c[3]; GlobalObjectId id; if(!GlobalObjectId.TryParse(g,out id)) continue; var m=GlobalObjectId.GlobalObjectIdentifierToObjectSlow(id) as Mesh; if(!m) continue;
        var mf=go.GetComponent<MeshFilter>(); if (trocas.Any(t=>t.Item1==mf)) continue; trocas.Add((mf,mf.sharedMesh)); mf.sharedMesh=m; } } }
    void Volta(){ foreach (var (mf,m) in trocas) mf.sharedMesh=m; foreach (var (t,v) in movs) t.localPosition=v; trocas.Clear(); movs.Clear(); }
    var res=new Dictionary<string,string>[2]; var topo=new Dictionary<(string,int,int),(float y,string n,string mat)>[2];
    try {
    for (int fase=0; fase<2; fase++) {
      if (fase==0) Antes(); else Volta();
      var R=new Dictionary<string,string>(); res[fase]=R; var TP=new Dictionary<(string,int,int),(float,string,string)>(); topo[fase]=TP;
      var todos=Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None).Where(r=>r.enabled&&r.gameObject.activeInHierarchy).ToArray();
      foreach (var (nome,raiz) in lojas) {
        var rl=raiz.GetComponentsInChildren<MeshRenderer>().Where(r=>r.enabled&&!NaoLod0(r)).ToArray();
        var BL=rl[0].bounds; foreach(var r in rl) BL.Encapsulate(r.bounds); float y0=BL.min.y; var Bz=BL; Bz.Expand(new Vector3(1.2f,0.1f,1.2f));
        var fora=todos.Where(r=>!r.transform.IsChildOf(raiz) && !(barb&&r.transform.IsChildOf(barb.transform)) && r.bounds.Intersects(Bz) && !P(r.transform).StartsWith("Moradores")).ToArray();
        var tf=fora.SelectMany(r=>Tris(r,Bz,0.95f)).ToList(); var gf=new Grade(tf);
        // 1) coplanaridade
        var cont=new Dictionary<string,(int n,float mn,float mx)>();
        foreach (var r in rl.Where(r=>!r.name.StartsWith("SM_Calcada"))) foreach (var t in Tris(r,Bz,0.95f)) { if (t.ny<0.95f||!t.opaco) continue; if (t.a.y>y0+0.6f && !r.name.Contains("Facade")) continue;
          var u=t.b-t.a; var w=t.c-t.a; float L1=u.magnitude, L2=w.magnitude; int k=Mathf.Clamp(Mathf.CeilToInt(Mathf.Max(L1,L2)/0.05f),1,400);
          for(int i=0;i<=k;i++) for(int j=0;j<=k-i;j++){ float fi=(i+0.33f)/(k+1), fj=(j+0.33f)/(k+1); if(fi+fj>1) continue; var p=t.a+u*fi+w*fj;
            foreach (var o in gf.Em(p.x,p.z)) { if (p.x<o.mn.x||p.x>o.mx.x||p.z<o.mn.y||p.z>o.mx.y) continue; float y; if(!Bary(o,p.x,p.z,0.001f,out y)) continue; float dy=y-p.y; if (Mathf.Abs(dy)>0.020f) continue;
              var key=$"{t.nome}[{t.mat}] x {o.nome}[{o.mat}]"; cont.TryGetValue(key,out var c0); if(c0.n==0){c0.mn=dy;c0.mx=dy;} c0.n++; c0.mn=Mathf.Min(c0.mn,dy); c0.mx=Mathf.Max(c0.mx,dy); cont[key]=c0; } } }
        int tot=cont.Values.Sum(x=>x.n); var s1=new StringBuilder(); s1.Append($"{tot} pts"); foreach (var kv in cont.OrderByDescending(x=>x.Value.n).Take(8)) s1.Append($"\n      {kv.Value.n} pts dy {kv.Value.mn*1000:F1}..{kv.Value.mx*1000:F1} mm  {kv.Key}"); R[nome+" | 1 coplanar (<=20 mm)"]=s1.ToString();
        // 2) transparentes da loja x chão
        var s2=new StringBuilder();
        foreach (var r in rl) { var ts=Tris(r,Bz,0.95f).Where(t=>!t.opaco && t.ny>0.95f && t.a.y<y0+0.6f).ToList(); if (ts.Count==0) continue; float gap=9; int n=0;
          foreach (var t in ts){ foreach (var p in new[]{t.a,t.b,t.c,(t.a+t.b+t.c)/3}) foreach (var o in gf.Em(p.x,p.z)) { float y; if(!Bary(o,p.x,p.z,0,out y)) continue; if (y>p.y+0.003f) continue; if (p.y-y<0.05f){ gap=Mathf.Min(gap,p.y-y); n++; } } }
          if (n>0) s2.Append($"{r.name}: folga mínima {gap*1000:F1} mm ({n} amostras); "); }
        R[nome+" | 2 transparente x chão"]=s2.Length>0?s2.ToString():"nenhum transparente baixo";
        // 3) bikes/racks da calçada
        var s3=new StringBuilder();
        foreach (var cr in rl.Where(r=>r.name.StartsWith("SM_Calcada"))) { var m=cr.GetComponent<MeshFilter>().sharedMesh; var M=cr.localToWorldMatrix; var W=m.vertices.Select(x=>M.MultiplyPoint3x4(x)).ToArray();
          var chao=todos.Where(r=>r!=cr && r.bounds.Intersects(cr.bounds) && !NaoLod0(r)).SelectMany(r=>Tris(r,cr.bounds,0.7f)).Where(t=>t.ny>0.7f).ToList(); var gc=new Grade(chao);
          float ent=-9; float folga=9; string onde=""; var usados=Enumerable.Range(0,m.subMeshCount).SelectMany(s=>m.GetTriangles(s)).Distinct();
          foreach (var i in usados){ var p=W[i]; float best=-99; foreach (var o in gc.Em(p.x,p.z)){ float y; if (Bary(o,p.x,p.z,0,out y) && y<p.y+0.12f) best=Mathf.Max(best,y);} if(best<-50) continue; if (best-p.y>ent){ent=best-p.y; onde=$"({p.x:F2},{p.y:F3},{p.z:F2})";} }
          s3.Append($"{cr.name}: entra no chão no máx {Mathf.Max(0,ent)*1000:F1} mm (pior {onde}); ");
          // bike x rack: vértices de bike dentro do tubo do rack
          var fix=new bool[W.Length]; for(int s=0;s<m.subMeshCount;s++){ bool f=s<cr.sharedMaterials.Length&&cr.sharedMaterials[s]&&cr.sharedMaterials[s].name.Contains("_acm"); if(f) foreach (var i in m.GetTriangles(s)) fix[i]=true; }
          var rt=new List<(Vector3,Vector3,Vector3)>(); for(int s=0;s<m.subMeshCount;s++){ if(!(s<cr.sharedMaterials.Length&&cr.sharedMaterials[s]&&cr.sharedMaterials[s].name.Contains("_acm"))) continue; var id=m.GetTriangles(s); for(int i=0;i<id.Length;i+=3) rt.Add((W[id[i]],W[id[i+1]],W[id[i+2]])); }
          int dentro=0; float dmin=9;
          if (rt.Count>0) { var rb=new Bounds(rt[0].Item1,Vector3.zero); foreach (var q in rt){ rb.Encapsulate(q.Item1); rb.Encapsulate(q.Item2); rb.Encapsulate(q.Item3);} rb.Expand(0.02f);
            for(int s=0;s<m.subMeshCount;s++){ if (s<cr.sharedMaterials.Length&&cr.sharedMaterials[s]&&cr.sharedMaterials[s].name.Contains("_acm")) continue; foreach (var i in m.GetTriangles(s).Distinct()){ var p=W[i]; if(!rb.Contains(p)) continue;
              float bd=9; Vector3 bn=Vector3.up, bq=p; foreach (var q in rt){ var cp=Fechado(p,q.Item1,q.Item2,q.Item3); float dd=(p-cp).sqrMagnitude; if (dd<bd){bd=dd; bq=cp; bn=Vector3.Cross(q.Item2-q.Item1,q.Item3-q.Item1).normalized;} }
              bd=Mathf.Sqrt(bd); if (bd<0.03f && Vector3.Dot(p-bq,bn)<-1e-4f) dentro++; dmin=Mathf.Min(dmin,bd); } } }
          s3.Append($"peças de bike dentro do rack: {dentro} vért (menor distância bike-rack {dmin*1000:F1} mm); "); }
        R[nome+" | 3 bikes/racks"]=s3.Length>0?s3.ToString():"sem peças na calçada";
        // 4) superfície de cima visível em volta e dentro (grade 5 cm)
        var tv=todos.Where(r=>r.bounds.Intersects(Bz) && !P(r.transform).StartsWith("Moradores") && !r.name.StartsWith("SM_Calcada")).SelectMany(r=>Tris(r,Bz,0.7f)).Where(t=>t.ny>0.7f&&t.opaco).ToList(); var gv=new Grade(tv);
        var Bt=BL; Bt.Expand(new Vector3(1.2f,0,1.2f));
        int NX=Mathf.CeilToInt(Bt.size.x/0.05f), NZ=Mathf.CeilToInt(Bt.size.z/0.05f); for(int ix=0;ix<=NX;ix++) for(int iz=0;iz<=NZ;iz++){ float x=Mathf.Floor(Bt.min.x*20f)/20f+0.0123f+ix*0.05f, z=Mathf.Floor(Bt.min.z*20f)/20f+0.0137f+iz*0.05f; float best=-99; T bt=null;
          foreach (var o in gv.Em(x,z)){ float y; if(!Bary(o,x,z,0,out y)) continue; if (y>y0+0.45f) continue; if (y>best){best=y; bt=o;} }
          TP[(nome,Mathf.FloorToInt(x*20),Mathf.FloorToInt(z*20))]=(best, bt!=null?bt.nome:"NADA", bt!=null?bt.mat:"-"); }
      }
    }
    } finally { Volta(); }
    foreach (var k in res[1].Keys) sb.AppendLine($"{k}\n   ANTES : {(res[0].TryGetValue(k,out var a0)?a0:"-")}\n   DEPOIS: {res[1][k]}");
    // 4) comparação da superfície de cima
    foreach (var (nome,raiz) in lojas) { int n=0, buraco=0, grama=0, desce=0, mudou=0; var ex=new List<string>();
      foreach (var kv in topo[1].Where(k=>k.Key.Item1==nome)) { n++; if(!topo[0].TryGetValue(kv.Key,out var a)) continue; var d=kv.Value;
        if (Mathf.Abs(a.y-d.y)<0.0005f && a.n==d.n) continue; mudou++;
        bool g=(d.mat.ToLower().Contains("grama")||d.mat.ToLower().Contains("grass")) && !(a.mat.ToLower().Contains("grama")||a.mat.ToLower().Contains("grass"));
        if (d.n=="NADA" && a.n!="NADA") { buraco++; if(ex.Count<6) ex.Add($"buraco ({kv.Key.Item2/20f:F2},{kv.Key.Item3/20f:F2}) antes={a.n}[{a.mat}] y={a.y:F3}"); }
        else if (g) { grama++; if(ex.Count<6) ex.Add($"grama ({kv.Key.Item2/20f:F2},{kv.Key.Item3/20f:F2}) {d.n}"); }
        else if (a.y-d.y>0.003f) { desce++; if(ex.Count<6) ex.Add($"desce {(a.y-d.y)*1000:F1}mm ({kv.Key.Item2/20f:F2},{kv.Key.Item3/20f:F2}) {a.n}[{a.mat}]->{d.n}[{d.mat}]"); } }
      sb.AppendLine($"{nome} | 4 superfície visível (grade 5 cm, loja + 1,2 m em volta): {n} pts; mudou {mudou}; BURACO {buraco}; GRAMA nova {grama}; REBAIXO>3mm {desce} {string.Join("; ",ex)}"); }
    var cena=UnityEditor.SceneManagement.EditorSceneManager.GetActiveScene(); sb.AppendLine("cena suja depois da medição="+cena.isDirty);
    return sb.ToString(); }
  static Vector3 Fechado(Vector3 p, Vector3 a, Vector3 b, Vector3 c){ var ab=b-a; var ac=c-a; var ap=p-a; float d1=Vector3.Dot(ab,ap), d2=Vector3.Dot(ac,ap); if(d1<=0&&d2<=0) return a;
    var bp=p-b; float d3=Vector3.Dot(ab,bp), d4=Vector3.Dot(ac,bp); if(d3>=0&&d4<=d3) return b; float vc=d1*d4-d3*d2; if(vc<=0&&d1>=0&&d3<=0) return a+ab*(d1/(d1-d3));
    var cp=p-c; float d5=Vector3.Dot(ab,cp), d6=Vector3.Dot(ac,cp); if(d6>=0&&d5<=d6) return c; float vb=d5*d2-d1*d6; if(vb<=0&&d2>=0&&d6<=0) return a+ac*(d2/(d2-d6));
    float va=d3*d6-d5*d4; if(va<=0&&(d4-d3)>=0&&(d5-d6)>=0) return b+(c-b)*((d4-d3)/((d4-d3)+(d5-d6))); float den=1/(va+vb+vc); return a+ab*(vb*den)+ac*(vc*den); }
}
