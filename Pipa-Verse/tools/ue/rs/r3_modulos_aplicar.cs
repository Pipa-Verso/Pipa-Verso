// R3 20/10/2026 — OTIMIZAÇÃO das frentes de pedra (mesmo visual): troca as 110 malhas únicas por MÓDULOS reutilizados
// (painéis de mureta 1 m / 0,5 m / 0,25 m em 2 alturas e 3 variações, capas 1 m / 0,5 m, floreiras 1,6 / 1,9 m, soleiras),
// mesma Mesh/Material em todas as casas (GPU instancing), cortados no comprimento por escala (0,85–1,18).
// LODGroup por módulo: LOD0 até ~25 m, LOD1 até ~60 m, LOD2 até ~400 m (contando o lodBias e o FOV da câmera do jogo).
// Umidade no pé por material (fiadas de baixo "meio" e "úmida"), sem vertex color. Plantas afastadas do peitoril (bounds x peitoril).
// Confere cada casa contra a versão anterior (bounds) — se desviar > 12 cm, ABORTA sem salvar. Uma chamada; salva a cena no fim.
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.Linq; using System.Text; using System.Collections.Generic; using System.IO;
using Newtonsoft.Json.Linq;
public static class Script {
  const string R3="D:/Pipa Verse/Pipa-Verse/tools/agentes_20-10/R3/";
  const string A="Assets/PipaVerse/Cenario/FrentesPedra";
  static Dictionary<int,Material> MAT=new Dictionary<int,Material>();
  class Mod { public Mesh[] lod=new Mesh[3]; public int[][] mats=new int[3][]; public Bounds b; }
  static Material MatVar(string nome, string baseNome, Color tint){
    var p=A+"/R3_"+nome+".mat"; var m=AssetDatabase.LoadAssetAtPath<Material>(p); var b=AssetDatabase.LoadAssetAtPath<Material>(A+"/R3_"+baseNome+".mat");
    if(!m){ m=new Material(b); AssetDatabase.CreateAsset(m,p); } else m.CopyPropertiesFromMaterial(b);
    m.SetColor("_BaseColor",tint); m.enableInstancing=true; EditorUtility.SetDirty(m); return m;
  }
  static Mod LerMod(string nome){
    var md=new Mod(); var arq=A+"/Modulos/"+nome+".asset"; if(AssetDatabase.LoadMainAssetAtPath(arq)) AssetDatabase.DeleteAsset(arq);
    using(var br=new BinaryReader(File.OpenRead(R3+"modulos/"+nome+".bin"))){ br.ReadBytes(4);
      for(int lod=0;lod<3;lod++){ int ns=br.ReadInt32(); var V=new List<Vector3>(); var N=new List<Vector3>(); var U=new List<Vector2>(); var subs=new List<List<int>>(); var ids=new List<int>();
        for(int s=0;s<ns;s++){ int mid=br.ReadInt32(); int nv=br.ReadInt32(), nt=br.ReadInt32(); var mapa=new int[nv]; var solda=new Dictionary<(int,int,int,int,int,int,int,int),int>();
          for(int i=0;i<nv;i++){ var v=new Vector3(br.ReadSingle(),br.ReadSingle(),br.ReadSingle()); var n=new Vector3(br.ReadSingle(),br.ReadSingle(),br.ReadSingle()); var u=new Vector2(br.ReadSingle(),br.ReadSingle());
            var key=(Mathf.RoundToInt(v.x*5000),Mathf.RoundToInt(v.y*5000),Mathf.RoundToInt(v.z*5000),Mathf.RoundToInt(n.x*500),Mathf.RoundToInt(n.y*500),Mathf.RoundToInt(n.z*500),Mathf.RoundToInt(u.x*20000),Mathf.RoundToInt(u.y*20000));
            if(!solda.TryGetValue(key,out var id)){ id=V.Count; solda[key]=id; V.Add(v); N.Add(n); U.Add(u);} mapa[i]=id; }
          var t=new List<int>(nt*3); for(int i=0;i<nt*3;i++) t.Add(mapa[br.ReadInt32()]); subs.Add(t); ids.Add(mid); }
        var m=new Mesh{name=$"{nome}_LOD{lod}"}; if(V.Count>65000) m.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32;
        m.SetVertices(V); m.SetNormals(N); m.SetUVs(0,U); m.subMeshCount=subs.Count; for(int s=0;s<subs.Count;s++) m.SetTriangles(subs[s],s,false);
        m.RecalculateBounds(); m.RecalculateTangents(); m.UploadMeshData(true);
        if(lod==0) AssetDatabase.CreateAsset(m,arq); else AssetDatabase.AddObjectToAsset(m,arq);
        md.lod[lod]=m; md.mats[lod]=ids.ToArray(); } }
    md.b=md.lod[0].bounds; return md;
  }
  // quadro do segmento (igual ao Blender: X ao longo, Y para fora, Z para cima)
  static (Vector3 o, Vector3 u, Vector3 n, float yaw) Quadro(bool eixoZ, float sn, float f){
    if(eixoZ){ return sn>0 ? (new Vector3(0,0,f), Vector3.right, Vector3.forward, 0f) : (new Vector3(0,0,f), Vector3.left, Vector3.back, 180f); }
    return sn>0 ? (new Vector3(f,0,0), Vector3.back, Vector3.right, 90f) : (new Vector3(f,0,0), Vector3.forward, Vector3.left, -90f);
  }
  static (float a0,float a1) FaixaLocal(bool eixoZ,float sn,float a0,float a1){ if((eixoZ&&sn<0)||(!eixoZ&&sn>0)) return (-a1,-a0); return (a0,a1); }
  static List<(float nominal,string nome)> Encaixe(float L, (float,string)[] opc){
    // combinação de módulos cujo comprimento nominal T dá escala L/T entre 0,85 e 1,18 (prefere menos peças e escala perto de 1)
    List<(float,string)> melhor=null; float nota=1e9f;
    for(int k1=0;k1<=8;k1++) for(int k2=0;k2<=2;k2++) for(int k3=0;k3<=1;k3++){
      float T=k1*1f+k2*0.5f+k3*0.25f; if(T<=0) continue; float s=L/T; if(s<0.85f||s>1.18f) continue;
      float nt=Mathf.Abs(s-1)+0.04f*(k1+k2+k3); if(nt<nota){ nota=nt; melhor=new List<(float,string)>(); for(int i=0;i<k1;i++) melhor.Add((1f,"100")); for(int i=0;i<k2;i++) melhor.Add((0.5f,"50")); for(int i=0;i<k3;i++) melhor.Add((0.25f,"25")); } }
    if(melhor==null){ float T=0.25f; melhor=new List<(float,string)>{(T,"25")}; }
    return melhor;
  }
  static System.Random rnd=new System.Random(2010);
  static GameObject Inst(Transform pai, Mod md, string nome, Vector3 pos, float yaw, float esc, float d0, float d1, float d2, float fov, float bias){
    var go=new GameObject(nome); go.transform.SetParent(pai,false); go.transform.position=pos; go.transform.rotation=Quaternion.Euler(0,yaw,0); go.transform.localScale=new Vector3(esc,1,1);
    var rs=new Renderer[3];
    for(int l=0;l<3;l++){ var c=new GameObject("LOD"+l); c.transform.SetParent(go.transform,false); c.AddComponent<MeshFilter>().sharedMesh=md.lod[l];
      var mr=c.AddComponent<MeshRenderer>(); mr.sharedMaterials=md.mats[l].Select(i=>MAT[i]).ToArray(); if(l==2) mr.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
      GameObjectUtility.SetStaticEditorFlags(c,StaticEditorFlags.OccludeeStatic|StaticEditorFlags.ReflectionProbeStatic); rs[l]=mr; }
    var lg=go.AddComponent<LODGroup>(); float size=Mathf.Max(md.b.size.x*esc,md.b.size.y,md.b.size.z); float k=size*bias/(2f*Mathf.Tan(fov*0.5f*Mathf.Deg2Rad));
    lg.SetLODs(new[]{ new LOD(k/d0,new[]{rs[0]}), new LOD(k/d1,new[]{rs[1]}), new LOD(k/d2,new[]{rs[2]}) }); lg.RecalculateBounds();
    return go;
  }
  public static string Run(){
    if(EditorApplication.isPlaying||EditorApplication.isCompiling) return "ERRO: Play/compilando";
    if(!File.Exists(R3+"APROVADO.txt")) return "BLOQUEADO";
    var vila=GameObject.Find("ReeloCityBairros/Bairro_Vila"); var velho=vila.transform.Find("Vila_FrentesPedra"); if(!velho) return "ERRO: sem Vila_FrentesPedra antiga para comparar";
    // bounds da versão anterior (LOD0) por casa
    var antes=new Dictionary<string,Bounds>();
    foreach(Transform h in velho){ var l0=h.Find("LOD0"); if(!l0) continue; antes[h.name]=l0.GetComponent<Renderer>().bounds; }
    if(!AssetDatabase.IsValidFolder(A+"/Modulos")) AssetDatabase.CreateFolder(A,"Modulos");
    MAT[0]=AssetDatabase.LoadAssetAtPath<Material>(A+"/R3_Pedra.mat"); MAT[1]=MatVar("Pedra_meio","Pedra",new Color(0.84f,0.82f,0.80f)); MAT[2]=MatVar("Pedra_umida","Pedra",new Color(0.66f,0.64f,0.62f));
    MAT[3]=AssetDatabase.LoadAssetAtPath<Material>(A+"/R3_Argamassa.mat"); MAT[4]=MatVar("Argamassa_umida","Argamassa",new Color(0.30f,0.28f,0.25f));
    MAT[5]=AssetDatabase.LoadAssetAtPath<Material>(A+"/R3_Granito.mat"); MAT[6]=AssetDatabase.LoadAssetAtPath<Material>(A+"/R3_Terra.mat");
    foreach(var m in MAT.Values){ m.enableInstancing=true; EditorUtility.SetDirty(m); }
    var nomes=JObject.Parse(File.ReadAllText(R3+"modulos/modulos.json")).Properties().Select(p=>p.Name).ToList(); var MOD=nomes.ToDictionary(n=>n,n=>LerMod(n));
    float fov=Camera.main?Camera.main.fieldOfView:60f; float bias=QualitySettings.lodBias;
    var plano=JObject.Parse(File.ReadAllText(R3+"dump/plano_final.json"));
    var plantasIdx=new Dictionary<string,JArray>(); foreach(var f in Directory.GetFiles(R3+"export","indice_*.json")) foreach(JObject c in JArray.Parse(File.ReadAllText(f))) plantasIdx[(string)c["casa"]]=(JArray)c["plantas"];
    var malhaPl=new Dictionary<string,Mesh>{{"dypsis",AssetDatabase.LoadAssetAtPath<Mesh>(A+"/Malhas/R3_planta_dypsis.asset")},{"monstera",AssetDatabase.LoadAssetAtPath<Mesh>(A+"/Malhas/R3_planta_monstera.asset")},{"strelitzia",AssetDatabase.LoadAssetAtPath<Mesh>(A+"/Malhas/R3_planta_strelitzia.asset")}};
    var matPl=new Dictionary<string,Material[]>(); foreach(Transform h in velho) foreach(Transform c in h){ if(!c.name.StartsWith("Planta_")) continue; var k=c.name.Substring(7); if(!matPl.ContainsKey(k)) matPl[k]=c.GetComponent<MeshRenderer>().sharedMaterials; }
    var raiz=new GameObject("Vila_FrentesPedra_mod"); raiz.transform.SetParent(vila.transform,false);
    var sb=new StringBuilder(); int nInst=0,nPl=0,nPlTirada=0,nPlMexida=0; float pior=0; string piorCasa="";
    var rsVila=vila.GetComponentsInChildren<MeshRenderer>();
    try{
      foreach(JObject c in plano["casas"]){
        var casa=(string)c["casa"]; float baseY=(float)c["base"]; var go=new GameObject("FrentePedra_"+casa); go.transform.SetParent(raiz.transform,false);
        var col=new GameObject("Colisores"); col.transform.SetParent(go.transform,false); var flores=new List<(Vector3 o,Vector3 u,Vector3 n,float f0,float f1)>();
        void Caixa(Vector3 cen, Vector3 tam, float yaw){ var b=new GameObject("Box"); b.transform.SetParent(col.transform,false); b.transform.position=cen; b.transform.rotation=Quaternion.Euler(0,yaw,0); b.AddComponent<BoxCollider>().size=tam; }
        foreach(JObject s in c["segs"]){
          bool ez=(bool)s["eixoZ"]; float sn=(float)s["n"], f=(float)s["f"], piso=(float)s["piso"], topo=(float)s["topo"]; var (o,u,n,yaw)=Quadro(ez,sn,f); var (a0,a1)=FaixaLocal(ez,sn,(float)s["a0"],(float)s["a1"]);
          Vector3 W(float x,float y,float z)=> o+u*x+n*y+Vector3.up*z;
          var tre=new List<(float,float)>{(a0,a1)}; var fl=s["floreira"] as JObject; float f0=0,f1=0;
          if(fl!=null){ (f0,f1)=FaixaLocal(ez,sn,(float)fl["a0"],(float)fl["a1"]); tre=new List<(float,float)>(); if(f0-0.025f-a0>=0.15f) tre.Add((a0,f0-0.025f)); if(a1-(f1+0.025f)>=0.15f) tre.Add((f1+0.025f,a1)); }
          foreach(var (x0,x1) in tre){ float H=topo-piso; string hs=H<=0.825f?"82":"105"; float Hm=hs=="82"?0.82f:1.05f; float zb=topo-Hm;
            float L=x1-x0; var pecas=Encaixe(L,null); float T=pecas.Sum(p=>p.Item1); float esc=L/T; float x=x0; rnd=new System.Random(casa.GetHashCode()^(int)(x0*100));
            pecas=pecas.OrderBy(_=>rnd.Next()).ToList();
            foreach(var (nom,tag) in pecas){ string v=tag=="100"?"abc"[rnd.Next(3)].ToString():"a"; Inst(go.transform,MOD[$"painel_{tag}_{hs}_{v}"],$"painel_{tag}_{hs}_{v}",W(x,0,zb),yaw,esc,25,60,400,fov,bias); x+=nom*esc; nInst++; }
            var capas=Encaixe(L,null).Select(p=>p.Item1==0.25f?(0.5f,"50"):(p.Item1,p.Item2)).ToList(); float Tc=capas.Sum(p=>p.Item1); float ec=L/Tc; x=x0;
            foreach(var (nom,tag) in capas){ string v=tag=="100"?"ab"[rnd.Next(2)].ToString():"a"; Inst(go.transform,MOD[$"capa_{tag}_{v}"],$"capa_{tag}_{v}",W(x,0,topo),yaw,ec,25,60,400,fov,bias); x+=nom*ec; nInst++; }
            Caixa(W((x0+x1)/2,0.0475f,(piso+topo+0.03f)/2),new Vector3(L,topo+0.03f-piso,0.095f),yaw); }
          if(fl!=null){ float pf=(float)fl["piso"]; float H=topo-pf; string hs=H<=0.825f?"82":"105"; float Hm=hs=="82"?0.82f:1.05f; float Wd=f1-f0; string ws=Wd<1.75f?"160":"190"; float Wm=ws=="160"?1.6f:1.9f;
            Inst(go.transform,MOD[$"floreira_{ws}_{hs}"],$"floreira_{ws}_{hs}",W(f0,0,topo-Hm),yaw,Wd/Wm,25,60,400,fov,bias); nInst++;
            Caixa(W((f0+f1)/2,0.2125f,(pf+topo+0.03f)/2),new Vector3(Wd+0.09f,topo+0.03f-pf,0.425f),yaw); flores.Add((W(0,0,0),u,n,f0,f1)); }
        }
        foreach(JObject so in c["soleiras"]){ bool ez=(bool)so["eixoZ"]; float sn=(float)so["n"], f=(float)so["f"], p=(float)so["piso"]; var (o,u,n,yaw)=Quadro(ez,sn,f); var (a0,a1)=FaixaLocal(ez,sn,(float)so["a0"],(float)so["a1"]);
          var pos=o+u*a0+n*0.085f+Vector3.up*p; Inst(go.transform,MOD["soleira_151_"+"ab"[rnd.Next(2)]],"soleira",pos,yaw,(a1-a0)/1.51f,25,60,400,fov,bias); nInst++;
          var b=new GameObject("Box"); b.transform.SetParent(col.transform,false); b.transform.position=o+u*((a0+a1)/2)+n*0.2225f+Vector3.up*(p+0.015f); b.transform.rotation=Quaternion.Euler(0,yaw,0); b.AddComponent<BoxCollider>().size=new Vector3(a1-a0,0.03f,0.275f); }
        // peitoris da casa (para afastar as folhas)
        var peit=new List<Bounds>(); var pr=rsVila.FirstOrDefault(r=>r.name=="Casa_"+casa+"_Pedras");
        if(pr){ var m=pr.GetComponent<MeshFilter>().sharedMesh; if(m.isReadable){ var v=m.vertices.Select(x=>pr.transform.TransformPoint(x)).ToArray(); var t=m.triangles;
            for(int i=0;i<t.Length;i+=3){ var bb=new Bounds(v[t[i]],Vector3.zero); bb.Encapsulate(v[t[i+1]]); bb.Encapsulate(v[t[i+2]]); if(bb.min.y>baseY+1.0f&&bb.max.y<baseY+1.5f) peit.Add(bb); } } }
        if(plantasIdx.TryGetValue(casa,out var pls)) foreach(JObject pl in pls){ var k=(string)pl["tipo"]; if(!malhaPl.ContainsKey(k)||!matPl.ContainsKey(k)||!malhaPl[k]) continue;
          var pp=pl["p"].Select(xx=>(float)xx).ToArray(); var pg=new GameObject("Planta_"+k); pg.transform.SetParent(go.transform,false);
          pg.transform.position=new Vector3(pp[0],pp[1],pp[2]); pg.transform.rotation=Quaternion.Euler(0,(float)pl["yaw"],0); float e=(float)pl["esc"]; pg.transform.localScale=Vector3.one*e;
          pg.AddComponent<MeshFilter>().sharedMesh=malhaPl[k]; var r=pg.AddComponent<MeshRenderer>(); r.sharedMaterials=matPl[k];
          var nOut=flores.Count>0? flores.OrderBy(fx=>Vector3.Distance(fx.o,pg.transform.position)).First().n : Vector3.zero;
          bool bate(){ var bb=r.bounds; bb.Expand(-0.06f); return peit.Any(pb=>{ var q=pb; q.Expand(0.02f); return q.Intersects(bb);}); }
          int passos=0; while(bate() && passos<8){ e*=0.92f; pg.transform.localScale=Vector3.one*e; if(passos<5) pg.transform.position+=nOut*0.015f; passos++; }
          if(bate()){ Object.DestroyImmediate(pg); nPlTirada++; continue; } if(passos>0) nPlMexida++;
          var lgp=pg.AddComponent<LODGroup>(); float sz=r.bounds.size.magnitude; float kk=sz*bias/(2f*Mathf.Tan(fov*0.5f*Mathf.Deg2Rad)); lgp.SetLODs(new[]{ new LOD(kk/60f,new Renderer[]{r}) }); nPl++; }
        // confere contra a versão anterior
        var nb=new Bounds(); bool tem=false; foreach(var rr in go.GetComponentsInChildren<Renderer>()){ if(rr.name!="LOD0") continue; if(!tem){ nb=rr.bounds; tem=true;} else nb.Encapsulate(rr.bounds); }
        if(antes.TryGetValue(go.name,out var ab) && tem){ float dmax=Mathf.Max(Mathf.Max(Mathf.Abs(nb.min.x-ab.min.x),Mathf.Abs(nb.min.z-ab.min.z)),Mathf.Max(Mathf.Max(Mathf.Abs(nb.max.x-ab.max.x),Mathf.Abs(nb.max.z-ab.max.z)),Mathf.Abs(nb.max.y-ab.max.y)));  /* pé dos painéis enterrado de propósito: só x, z e topo */ if(dmax>pior){pior=dmax;piorCasa=casa;} if(dmax>0.12f) sb.AppendLine($"  {casa}: desvio {dmax:F3} m antes {ab.min:F2}..{ab.max:F2} agora {nb.min:F2}..{nb.max:F2}"); }
      }
      if(pior>0.12f){ Object.DestroyImmediate(raiz); return $"ABORTADO (nada salvo): desvio máx {pior:F3} m em {piorCasa}\n"+sb; }
      // troca: apaga a versão de malhas únicas e os assets dela
      Object.DestroyImmediate(velho.gameObject); raiz.name="Vila_FrentesPedra";
      int apag=0; foreach(var g in AssetDatabase.FindAssets("R3_frente_ t:Mesh",new[]{A+"/Malhas"})){ var p=AssetDatabase.GUIDToAssetPath(g); if(Path.GetFileName(p).StartsWith("R3_frente_")){ AssetDatabase.DeleteAsset(p); apag++; } }
      sb.Insert(0,$"assets antigos apagados={apag}\n");
    } catch(System.Exception ex){ Object.DestroyImmediate(raiz); return "ERRO (nada salvo): "+ex; }
    AssetDatabase.SaveAssets(); var sc=EditorSceneManager.GetActiveScene(); EditorSceneManager.MarkSceneDirty(sc); EditorSceneManager.SaveScene(sc);
    return $"OK: instâncias de módulo={nInst} (malhas distintas={MOD.Count}) plantas={nPl} (afastadas={nPlMexida}, tiradas por não caber={nPlTirada}) desvio máx vs anterior={pior:F3} m ({piorCasa}) fov={fov} lodBias={bias}\n"+sb;
  }
}
