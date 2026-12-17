// R3 20/10/2026 — JUNTAS EM DENTE + PONTAS DE ARREMATE + CANTOS EXTERNOS: troca os painéis retos de 1 m por painéis com borda em dente
// (fiadas alternam +10/-10 cm e intertravam com o vizinho; a divisa segue a argamassa), pontas com pedra de arremate e capa própria,
// canto externo com amarração alternada onde o embasamento chega na quina da casa e a lateral está livre. Uma chamada, salva a cena.
// [base de r3_modulos_aplicar.cs] R3 20/10/2026 — OTIMIZAÇÃO das frentes de pedra (mesmo visual): troca as 110 malhas únicas por MÓDULOS reutilizados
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
  static Transform RAIZ;
  static List<(float,string)> EncaixeMeio(float L){
    // ponta (0,5) + meio em dente (1 m / 0,5 m) + ponta (0,5): escala única L/T entre 0,85 e 1,18
    List<(float,string)> melhor=null; float nota=1e9f;
    for(int k1=0;k1<=8;k1++) for(int k2=0;k2<=2;k2++){ float T=1f+k1+0.5f*k2; float s=L/T; if(s<0.85f||s>1.18f) continue; float nt=Mathf.Abs(s-1)+0.04f*(k1+k2);
      if(nt<nota){ nota=nt; melhor=new List<(float,string)>(); for(int i=0;i<k1;i++) melhor.Add((1f,"100")); for(int i=0;i<k2;i++) melhor.Add((0.5f,"50")); } }
    return melhor;
  }
  static bool Livre(Vector3 c, Vector3 meia, Quaternion r, string casa){
    return !Physics.OverlapBox(c,meia,r).Any(k=>!(k.name.StartsWith("Casa_"+casa+"_")||k.name.Contains("Chao")||k.name.Contains("Calcada")||k.name.Contains("Preench")||k.name.Contains("Terreno")||k.transform.IsChildOf(RAIZ)));
  }
  public static string Run(){
    if(EditorApplication.isPlaying||EditorApplication.isCompiling) return "ERRO: Play/compilando";
    var vila=GameObject.Find("ReeloCityBairros/Bairro_Vila"); var raiz=vila.transform.Find("Vila_FrentesPedra"); if(!raiz) return "sem raiz"; RAIZ=raiz;
    MAT[0]=AssetDatabase.LoadAssetAtPath<Material>(A+"/R3_Pedra.mat"); MAT[1]=AssetDatabase.LoadAssetAtPath<Material>(A+"/R3_Pedra_meio.mat"); MAT[2]=AssetDatabase.LoadAssetAtPath<Material>(A+"/R3_Pedra_umida.mat");
    MAT[3]=AssetDatabase.LoadAssetAtPath<Material>(A+"/R3_Argamassa.mat"); MAT[4]=AssetDatabase.LoadAssetAtPath<Material>(A+"/R3_Argamassa_umida.mat"); MAT[5]=AssetDatabase.LoadAssetAtPath<Material>(A+"/R3_Granito.mat"); MAT[6]=AssetDatabase.LoadAssetAtPath<Material>(A+"/R3_Terra.mat");
    if(MAT.Values.Any(m=>m==null)) return "ERRO: material faltando";
    float fov=Camera.main?Camera.main.fieldOfView:60f, bias=QualitySettings.lodBias;
    var plano=JObject.Parse(File.ReadAllText(R3+"dump/plano_final.json")); var sb=new StringBuilder();
    int nApag=0,nInst=0,nCanto=0,nPonta=0,nReto=0; float pior=0; string piorCasa="";
    var paredes=vila.GetComponentsInChildren<MeshRenderer>().Where(r=>r.name.StartsWith("Casa_")&&(r.name.Contains("_Paredes")||r.name.EndsWith("_Tijolo"))).ToList();
    // 1) envelope atual e remoção dos painéis/capas retos
    var antes=new Dictionary<string,Bounds>();
    foreach(Transform h in raiz){ var ps=h.Cast<Transform>().Where(t=>t.name.StartsWith("painel_")||t.name.StartsWith("capa_")).ToList(); if(ps.Count==0) continue;
      var b=ps[0].Find("LOD0").GetComponent<Renderer>().bounds; foreach(var p in ps) b.Encapsulate(p.Find("LOD0").GetComponent<Renderer>().bounds); antes[h.name]=b;
      foreach(var p in ps){ Object.DestroyImmediate(p.gameObject); nApag++; } }
    // 2) módulos (os novos em dente/ponta/canto + os retos/capas recriados do mesmo gerador)
    var nomes=JObject.Parse(File.ReadAllText(R3+"modulos/modulos.json")).Properties().Select(p=>p.Name).Where(n=>n.StartsWith("dente_")||n.StartsWith("ponta_")||n.StartsWith("canto_")||n.StartsWith("painel_")||n.StartsWith("capa_")).ToList();
    var MOD=new Dictionary<string,Mod>(); foreach(var n in nomes) MOD[n]=LerMod(n);
    Physics.SyncTransforms();
    try{
      foreach(JObject c in plano["casas"]){
        var casa=(string)c["casa"]; var go=raiz.Find("FrentePedra_"+casa); if(!go) continue; bool temCanto=false;
        var corpoL=paredes.Where(p=>p.name.StartsWith("Casa_"+casa+"_")).ToList(); Bounds corpo=corpoL.Count>0?corpoL[0].bounds:new Bounds(); foreach(var p in corpoL) corpo.Encapsulate(p.bounds);
        var novosGO=new List<GameObject>();
        foreach(JObject s in c["segs"]){
          bool ez=(bool)s["eixoZ"]; float sn=(float)s["n"], f=(float)s["f"], piso=(float)s["piso"], topo=(float)s["topo"]; var (o,u,n,yaw)=Quadro(ez,sn,f); var (a0,a1)=FaixaLocal(ez,sn,(float)s["a0"],(float)s["a1"]);
          Vector3 W(float x,float y,float z)=> o+u*x+n*y+Vector3.up*z;
          var tre=new List<(float,float)>{(a0,a1)}; var fl=s["floreira"] as JObject;
          if(fl!=null){ var (f0,f1)=FaixaLocal(ez,sn,(float)fl["a0"],(float)fl["a1"]); tre=new List<(float,float)>(); if(f0-0.025f-a0>=0.15f) tre.Add((a0,f0-0.025f)); if(a1-(f1+0.025f)>=0.15f) tre.Add((f1+0.025f,a1)); }
          foreach(var (x0,x1) in tre){
            float H=topo-piso; string hs=H<=0.825f?"82":"105"; float Hm=hs=="82"?0.82f:1.05f; float zb=topo-Hm; float L=x1-x0;
            var rnd2=new System.Random(casa.GetHashCode()^(int)(x0*100));
            var meio=L>=0.85f? EncaixeMeio(L):null;
            if(meio==null){ // trecho curto: painel reto inteiro (arremate nas duas pontas) + capa
              var pecas=Encaixe(L,null); float T=pecas.Sum(p=>p.Item1); float e=L/T; float x=x0;
              foreach(var (nom,tag) in pecas){ var nm=tag=="100"?$"painel_100_{hs}_"+"abc"[rnd2.Next(3)]:$"painel_{tag}_{hs}_a"; novosGO.Add(Inst(go,MOD[nm],nm,W(x,0,zb),yaw,e,25,60,400,fov,bias)); x+=nom*e; nInst++; nReto++; }
              var cps=Encaixe(L,null).Select(p=>p.Item1==0.25f?(0.5f,"50"):(p.Item1,p.Item2)).ToList(); float Tc=cps.Sum(p=>p.Item1); float ec=L/Tc; x=x0;
              foreach(var (nom,tag) in cps){ var nm=tag=="100"?"capa_100_"+"ab"[rnd2.Next(2)]:"capa_50_a"; novosGO.Add(Inst(go,MOD[nm],nm,W(x,0,topo),yaw,ec,25,60,400,fov,bias)); x+=nom*ec; nInst++; }
              continue; }
            float Tm=1f+meio.Sum(p=>p.Item1); float esc=L/Tm; meio=meio.OrderBy(_=>rnd2.Next()).ToList();
            bool Quina(float xl, bool dir){
              var P=W(xl,0,0); float al=Vector3.Dot(P,u);
              float d1=Vector3.Dot(new Vector3(corpo.min.x,0,corpo.min.z),u), d2=Vector3.Dot(new Vector3(corpo.max.x,0,corpo.max.z),u);
              float ext=dir?Mathf.Max(d1,d2):Mathf.Min(d1,d2); if(Mathf.Abs(al-ext)>0.06f) return false;
              float sx=dir?1:-1; var cen=W(xl+sx*0.055f,-0.17f,(piso+topo)/2+0.03f);
              return Livre(cen,new Vector3(0.045f,(topo-piso)/2-0.04f,0.19f),Quaternion.Euler(0,yaw,0),casa); }
            bool cE=Quina(x0,false), cD=Quina(x1,true);
            float xx=x0;
            if(cE){ novosGO.Add(Inst(go,MOD[$"canto_esq_{hs}"],"canto_esq",W(xx,0,zb),yaw,esc,25,60,400,fov,bias)); nCanto++; temCanto=true; }
            else { novosGO.Add(Inst(go,MOD[$"ponta_esq_{hs}"],"ponta_esq",W(xx,0,zb),yaw,esc,25,60,400,fov,bias)); nPonta++; }
            xx+=0.5f*esc; nInst++; float xm0=xx;
            foreach(var (nom,tag) in meio){ var v=tag=="100"?"abc"[rnd2.Next(3)].ToString():"ab"[rnd2.Next(2)].ToString(); var nm=$"dente_{tag}_{hs}_{v}"; novosGO.Add(Inst(go,MOD[nm],nm,W(xx,0,zb),yaw,esc,25,60,400,fov,bias)); xx+=nom*esc; nInst++; }
            float xm1=xx;
            if(cD){ novosGO.Add(Inst(go,MOD[$"canto_dir_{hs}"],"canto_dir",W(xx,0,zb),yaw,esc,25,60,400,fov,bias)); nCanto++; temCanto=true; }
            else { novosGO.Add(Inst(go,MOD[$"ponta_dir_{hs}"],"ponta_dir",W(xx,0,zb),yaw,esc,25,60,400,fov,bias)); nPonta++; }
            nInst++;
            float Lm=xm1-xm0; if(Lm>0.05f){ var cps=Encaixe(Lm,null).Select(p=>p.Item1==0.25f?(0.5f,"50"):(p.Item1,p.Item2)).ToList(); float Tc=cps.Sum(p=>p.Item1); float ec=Lm/Tc; float x=xm0;
              foreach(var (nom,tag) in cps){ var nm=tag=="100"?"capa_100_"+"ab"[rnd2.Next(2)]:"capa_50_a"; novosGO.Add(Inst(go,MOD[nm],nm,W(x,0,topo),yaw,ec,25,60,400,fov,bias)); x+=nom*ec; nInst++; } }
          }
        }
        if(!temCanto && antes.TryGetValue(go.name,out var ab) && novosGO.Count>0){
          var nb=novosGO[0].transform.Find("LOD0").GetComponent<Renderer>().bounds; foreach(var g in novosGO) nb.Encapsulate(g.transform.Find("LOD0").GetComponent<Renderer>().bounds);
          float d=Mathf.Max(Mathf.Max(Mathf.Abs(nb.min.x-ab.min.x),Mathf.Abs(nb.min.z-ab.min.z)),Mathf.Max(Mathf.Max(Mathf.Abs(nb.max.x-ab.max.x),Mathf.Abs(nb.max.z-ab.max.z)),Mathf.Abs(nb.max.y-ab.max.y)));
          if(d>pior){pior=d;piorCasa=casa;} if(d>0.12f) sb.AppendLine($"  {casa}: desvio {d:F3}"); }
      }
    } catch(System.Exception ex){ var sc0=EditorSceneManager.GetActiveScene(); EditorSceneManager.OpenScene(sc0.path,OpenSceneMode.Single); return "ERRO (cena recarregada do disco, nada salvo): "+ex; }
    if(pior>0.12f){ var sc1=EditorSceneManager.GetActiveScene(); EditorSceneManager.OpenScene(sc1.path,OpenSceneMode.Single); return $"ABORTADO (cena recarregada do disco, nada salvo): desvio {pior:F3} em {piorCasa}\n"+sb; }
    AssetDatabase.SaveAssets(); var sc=EditorSceneManager.GetActiveScene(); EditorSceneManager.MarkSceneDirty(sc); EditorSceneManager.SaveScene(sc);
    var cantos=raiz.GetComponentsInChildren<Transform>().Where(t=>t.name.StartsWith("canto_")).Take(3).Select(t=>t.position.ToString("F2")).ToArray();
    return $"cantos em {string.Join(" ",cantos)}\nOK: apagados {nApag} painéis/capas retos; criados {nInst} (pontas com arremate={nPonta}, cantos externos={nCanto}, peças de trechos curtos={nReto}); desvio máx (casas sem canto)={pior:F3} m ({piorCasa}); malhas distintas agora={MOD.Count}+6 (floreiras/soleiras)\n"+sb;
  }
}
