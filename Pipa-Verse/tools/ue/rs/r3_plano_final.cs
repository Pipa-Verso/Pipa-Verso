// R3 20/10/2026 — SÓ LEITURA. Plano final das frentes de pedra 3D (kit aprovado) para todas as casas da Vila.
// Entrada: R3/dump/plano_troca_vila.json (peças antigas medidas antes da remoção). Saída: R3/dump/plano_final.json
// Mede na cena: chão por raio (vários pontos), escadas de mão (corta 12 cm antes), portas (soleira só onde há porta),
// peitoris das janelas do térreo (floreira), colisão da floreira/embasamento com qualquer coisa (OverlapBox), vasos instanciados no caminho.
using UnityEngine; using UnityEditor; using System.Linq; using System.Text; using System.Collections.Generic; using System.IO;
using Newtonsoft.Json.Linq;
public static class Script {
  const string R3="D:/Pipa Verse/Pipa-Verse/tools/agentes_20-10/R3/";
  static float Chao(Vector3 p, float topo, out bool achou){
    achou=false; float y=float.NaN;
    foreach(var h in Physics.RaycastAll(new Vector3(p.x,topo,p.z),Vector3.down,topo-p.y+3f).OrderBy(h=>h.distance)){
      var n=h.collider.name; if(n.Contains("EscadaMao")||n.StartsWith("Ramal")||n.Contains("Toldo")||n.Contains("Poste")) continue;
      if(h.normal.y<0.6f) continue; y=h.point.y; achou=true; break; }
    return y;
  }
  public static string Run(){
    if(EditorApplication.isPlaying) return "ERRO Play"; Physics.SyncTransforms();
    var plano=JArray.Parse(File.ReadAllText(R3+"dump/plano_troca_vila.json"));
    var vila=GameObject.Find("ReeloCityBairros/Bairro_Vila"); var rs=vila.GetComponentsInChildren<MeshRenderer>();
    var escadas=Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude,FindObjectsSortMode.None).Where(r=>r.name.Contains("EscadaMao")||r.name.Contains("Escada")).Select(r=>r.bounds).ToList();
    var portas=Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude,FindObjectsSortMode.None).Where(r=>r.name.Contains("Porta")).Select(r=>r.bounds).ToList();
    // vasos instanciados (AberturasInstanciadas)
    var vasos=new List<(int peca,int idx,Vector3 p)>();
    foreach(var comp in Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include,FindObjectsSortMode.None).Where(c=>c.GetType().Name=="AberturasInstanciadas")){
      var so=new SerializedObject(comp); var pp=so.FindProperty("Pecas"); var dados=so.FindProperty("Dados").objectReferenceValue as TextAsset; if(!dados) continue;
      var b=dados.bytes; int p=0;
      for(int q=0;q<pp.arraySize&&p<b.Length;q++){ var m=pp.GetArrayElementAtIndex(q).FindPropertyRelative("Perto").objectReferenceValue as Mesh; int n=System.BitConverter.ToInt32(b,p); p+=4;
        for(int i=0;i<n;i++){ var pos=new Vector3(System.BitConverter.ToSingle(b,p+12),System.BitConverter.ToSingle(b,p+28),System.BitConverter.ToSingle(b,p+44)); p+=64;
          if(m && m.name.StartsWith("PlantaGLB")) vasos.Add((q,i,pos)); } } }
    var sb=new StringBuilder(); var saida=new JArray(); int nSeg=0,nSol=0,nFlor=0,nCort=0,nSemChao=0,nPulo=0,nVaso=0; var vasosTirar=new HashSet<string>();
    foreach(JObject c in plano){
      if(c["casa"]==null) continue; var casa=(string)c["casa"]; float baseY=(float)c["base"];
      var pedras=rs.FirstOrDefault(r=>r.name=="Casa_"+casa+"_Pedras");
      // peitoris (ilhas da malha atual da casa)
      var peit=new List<Bounds>();
      if(pedras){ var mf=pedras.GetComponent<MeshFilter>(); var m=mf.sharedMesh; if(m.isReadable){ var v=m.vertices.Select(x=>pedras.transform.TransformPoint(x)).ToArray(); var t=m.triangles;
          // ilhas por solda de posição
          var key=new Dictionary<Vector3Int,int>(); var id=new int[v.Length]; for(int i=0;i<v.Length;i++){ var k=Vector3Int.RoundToInt(v[i]*1000); if(!key.TryGetValue(k,out var q)){q=key.Count;key[k]=q;} id[i]=q; }
          var pai=Enumerable.Range(0,key.Count).ToArray(); int A(int x){ while(pai[x]!=x){pai[x]=pai[pai[x]];x=pai[x];} return x; }
          for(int i=0;i<t.Length;i+=3){ int a=A(id[t[i]]); pai[A(id[t[i+1]])]=a; pai[A(id[t[i+2]])]=A(a); }
          var g=new Dictionary<int,Bounds>(); for(int i=0;i<t.Length;i++){ int r0=A(id[t[i]]); if(g.TryGetValue(r0,out var bb)){ bb.Encapsulate(v[t[i]]); g[r0]=bb; } else g[r0]=new Bounds(v[t[i]],Vector3.zero); }
          foreach(var bb in g.Values) if(bb.min.y>baseY+1.05f && bb.min.y<baseY+1.35f && bb.size.y<=0.13f && Mathf.Max(bb.size.x,bb.size.z)>0.7f && Mathf.Max(bb.size.x,bb.size.z)<3.6f) peit.Add(bb); } }
      var segs=new JArray(); var sols=new JArray();
      foreach(JObject pc in c["pecas"]){
        var mn=pc["min"].Select(x=>(float)x).ToArray(); var mx=pc["max"].Select(x=>(float)x).ToArray(); var n=pc["n"].Select(x=>(float)x).ToArray();
        float sx=mx[0]-mn[0], sz=mx[2]-mn[2], sy=mx[1]-mn[1]; bool eixoZ=Mathf.Abs(n[1])>0.5f; // normal em z => ao longo de x
        float f = eixoZ ? (n[1]>0?mn[2]:mx[2]) : (n[0]>0?mn[0]:mx[0]);
        float a0 = eixoZ?mn[0]:mn[2], a1 = eixoZ?mx[0]:mx[2];
        Vector3 N=eixoZ?new Vector3(0,0,Mathf.Sign(n[1])):new Vector3(Mathf.Sign(n[0]),0,0);
        System.Func<float,float,Vector3> PT=(a,d)=> eixoZ? new Vector3(a,0,f+N.z*d) : new Vector3(f+N.x*d,0,a);
        string tipo=(string)pc["tipo"];
        if(tipo=="embasamento"){
          if(Mathf.Min(sx,sz)>0.12f || sy<0.5f) continue;  // guias/pilares/L: não é embasamento de fachada
          // cortes por escada de mão (12 cm de folga)
          var faixas=new List<(float,float)>{(a0,a1)};
          foreach(var e in escadas){ var eb=e; eb.Expand(0.24f); var cen=PT((a0+a1)/2,0.05f); cen.y=baseY+0.5f;
            var segB=new Bounds(cen, eixoZ?new Vector3(a1-a0,1f,0.12f):new Vector3(0.12f,1f,a1-a0)); if(!segB.Intersects(eb)) continue;
            float e0=eixoZ?eb.min.x:eb.min.z, e1=eixoZ?eb.max.x:eb.max.z; var nv=new List<(float,float)>();
            foreach(var (u0,u1) in faixas){ if(e1<=u0||e0>=u1){ nv.Add((u0,u1)); continue; } if(e0-u0>0.2f) nv.Add((u0,e0)); if(u1-e1>0.2f) nv.Add((e1,u1)); nCort++; }
            faixas=nv; }
          foreach(var (u0,u1) in faixas){
            // chão: pontos a cada 0,4 m, 0,15 m para fora
            float yMin=1e9f,yMax=-1e9f; int achou=0;
            for(float a=u0+0.05f;a<=u1-0.05f+1e-3f;a+=Mathf.Max(0.1f,Mathf.Min(0.4f,(u1-u0-0.1f)))){ var p=PT(a,0.15f); p.y=baseY-1f; var y=Chao(p,baseY+0.8f,out bool ok); if(ok){ achou++; yMin=Mathf.Min(yMin,y); yMax=Mathf.Max(yMax,y);} }
            float piso = achou>0 ? yMin : baseY; if(achou==0){ nSemChao++; sb.AppendLine($"  {casa}: sem chão medido no trecho {u0:F2}..{u1:F2} -> usa base {baseY:F2}"); }
            if(piso>baseY+0.6f||piso<baseY-0.8f){ sb.AppendLine($"  {casa}: chão estranho {piso:F2} (base {baseY:F2}) -> usa base"); piso=baseY; }
            // colisão do volume do embasamento (0,005..0,10 m da fachada) com algo que não é chão/casa
            var cc=PT((u0+u1)/2,0.055f); cc.y=(piso+baseY+0.95f)/2+0.02f; var he=eixoZ?new Vector3((u1-u0)/2-0.02f,(baseY+0.95f-piso)/2-0.03f,0.04f):new Vector3(0.04f,(baseY+0.95f-piso)/2-0.03f,(u1-u0)/2-0.02f);
            var bat=Physics.OverlapBox(cc,he).Where(k=>!k.name.Contains("Chao")&&!k.name.Contains("Calcada")&&!k.name.Contains("Preench")&&!k.name.Contains("Terreno")&&k.bounds.max.y>piso+0.05f && !k.name.EndsWith("_Marcas") && k.name!="Casa_"+casa+"_Pedras" && !(k.name.StartsWith("Casa_"+casa+"_Paredes")||k.name.StartsWith("Casa_"+casa+"_Tijolo"))).Select(k=>k.name).Distinct().ToList();
            // floreira sob peitoril do térreo
            JObject flor=null;
            foreach(var pb in peit){ float p0=eixoZ?pb.min.x:pb.min.z, p1=eixoZ?pb.max.x:pb.max.z; float pf=eixoZ?(N.z>0?pb.min.z:pb.max.z):(N.x>0?pb.min.x:pb.max.x);
              if(Mathf.Abs(pf-f)>0.2f) continue; float x0=Mathf.Max(u0,p0-0.05f), x1=Mathf.Min(u1,p1+0.05f); if(x1-x0<0.8f) continue;
              float prof=0.40f; var fc=PT((x0+x1)/2,prof/2+0.005f); fc.y=(piso+baseY+0.98f)/2;
              var fh=eixoZ?new Vector3((x1-x0)/2+0.03f,(baseY+0.98f-piso)/2-0.03f,prof/2):new Vector3(prof/2,(baseY+0.98f-piso)/2-0.03f,(x1-x0)/2+0.03f);
              var hit=Physics.OverlapBox(fc,fh).Where(k=>k.bounds.max.y>piso+0.06f && !k.name.Contains("Chao")&&!k.name.Contains("Calcada")&&!k.name.Contains("Preench")&&!k.name.Contains("Terreno")&&!k.name.EndsWith("_Marcas")&&!(k.name.StartsWith("Casa_"+casa+"_Paredes")||k.name.StartsWith("Casa_"+casa+"_Tijolo"))).Select(k=>k.name).Distinct().ToList();
              var fb=new Bounds(fc,fh*2); fb.Expand(new Vector3(0.05f,0,0.05f)); bool porta=portas.Any(pt=>pt.Intersects(fb));
              float cmin=1e9f,cmax=-1e9f; foreach(var a in new[]{x0+0.1f,(x0+x1)/2,x1-0.1f}) foreach(var d in new[]{0.05f,0.35f}){ var p=PT(a,d); p.y=baseY-1; var y=Chao(p,baseY+0.8f,out bool ok); if(ok){cmin=Mathf.Min(cmin,y);cmax=Mathf.Max(cmax,y);} }
              bool plano_ok = cmax>-1e8f && cmax-cmin<0.30f;
              if(hit.Count==0 && plano_ok && !porta){
                var vs=vasos.Where(vv=>{ var q=fb; q.Expand(0.35f); q.center=new Vector3(q.center.x,vv.p.y,q.center.z); return q.Contains(vv.p); }).ToList();
                foreach(var vv in vs){ vasosTirar.Add(vv.peca+":"+vv.idx); nVaso++; }
                flor=new JObject{["a0"]=x0,["a1"]=x1,["prof"]=prof,["piso"]=cmin,["vasos"]=vs.Count}; nFlor++; break; }
              else sb.AppendLine($"  {casa}: floreira {x0:F2}..{x1:F2} pulada ({(hit.Count>0?"bate em "+string.Join(",",hit):"")}{(!plano_ok?" chão desnivelado":"")}{(porta?" porta perto":"")})");
            }
            if(bat.Count>0){ sb.AppendLine($"  {casa}: embasamento {u0:F2}..{u1:F2} bate em {string.Join(",",bat)} -> pulado"); nPulo++; continue; }
            segs.Add(new JObject{["eixoZ"]=eixoZ,["n"]=eixoZ?N.z:N.x,["f"]=f,["a0"]=u0,["a1"]=u1,["piso"]=piso,["topo"]=baseY+0.95f,["floreira"]=flor}); nSeg++;
          }
        } else if(tipo=="soleira"){
          var cen=PT((a0+a1)/2,0.2f); cen.y=baseY+1f; var sb2=new Bounds(cen,eixoZ?new Vector3(a1-a0,2.2f,0.6f):new Vector3(0.6f,2.2f,a1-a0));
          if(!portas.Any(pt=>pt.Intersects(sb2))) { sb.AppendLine($"  {casa}: soleira {a0:F2}..{a1:F2} sem porta -> não recolocada"); continue; }
          var p=PT((a0+a1)/2,0.22f); p.y=baseY-1; float y=Chao(p,baseY+0.6f,out bool ok); if(!ok) y=baseY;
          sols.Add(new JObject{["eixoZ"]=eixoZ,["n"]=eixoZ?N.z:N.x,["f"]=f,["a0"]=a0-0.03f,["a1"]=a1+0.03f,["piso"]=y}); nSol++;
        }
      }
      if(segs.Count+sols.Count>0) saida.Add(new JObject{["casa"]=casa,["base"]=baseY,["segs"]=segs,["soleiras"]=sols});
    }
    File.WriteAllText(R3+"dump/plano_final.json", new JObject{["casas"]=saida,["vasos_tirar"]=new JArray(vasosTirar.ToArray())}.ToString());
    return $"casas={saida.Count} embasamentos={nSeg} soleiras={nSol} floreiras={nFlor} cortes por escada={nCort} trechos sem chão={nSemChao} pulados por colisão={nPulo} vasos a tirar={nVaso}\n"+sb;
  }
}
