// R3 20/10/2026 — ordem do Eduardo: apagar TODAS as peças planas/finas de pedra da cidade ("shape 2D de pedra").
// ARG: "listar" (só lê, grava relatório) | "aplicar" (faz tudo e salva a cena numa chamada só).
// Regras:
//  A) Casa_*_Pedras: tira as ilhas de chão (embasamento-placa + capa, soleiras, tocos de batente: nascem a < base+0,30 m e não passam de base+1,45 m)
//     e os cunhais planos (blocos de 0,28–0,36 m de altura, ≤ 0,08 m de espessura, junto às quinas do corpo da casa). Molduras de janela/porta ficam.
//  B) Preenchimento_frestas: some a submalha tri_pedra (não a de calçada); triângulos horizontais rentes ao chão (≤ 0,25 m acima do que há embaixo)
//     passam para a submalha de calçada (tampa, sem buraco); o resto (paredes, cunhas, topos de bloco) é apagado.
//  C) Qualquer outro renderer com material de pedra: ilha plana (espessura < 3 cm) ou quad isolado (≤ 2 triângulos) que NÃO seja piso
//     (normal com |y| > 0,9 = piso, fica). Inclinada = apaga. Vertical: apaga se encostada em outra superfície (revestimento) ou se pequena (< 3 m²);
//     vertical grande sem nada atrás (é a própria parede) fica e vai para o relatório.
// Malhas novas em Assets/PipaVerse/Cenario/ReeloCity/SemPlacasPedra/ (as originais continuam no projeto = backup); MeshCollider religado.
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.Text; using System.Linq; using System.Collections.Generic; using System.IO;
public static class Script {
  const string R3 = "D:/Pipa Verse/Pipa-Verse/tools/agentes_20-10/R3/";
  const string PASTA = "Assets/PipaVerse/Cenario/ReeloCity/SemPlacasPedra";
  static string P(Transform t){ var s=t.name; while(t.parent){t=t.parent; s=t.name+"/"+s;} return s; }
  static string V3(Vector3 v)=>v.ToString("F2");
  class Ilha { public List<int> tris=new List<int>(); public Bounds b; public Vector3 n; public float esp, area; public bool plana; }
  static List<Ilha> Ilhas(Vector3[] w, int[] t){
    var chave=new Dictionary<Vector3Int,int>(); var id=new int[w.Length];
    for(int i=0;i<w.Length;i++){ var k=Vector3Int.RoundToInt(w[i]*1000f); if(!chave.TryGetValue(k,out var c)){c=chave.Count; chave[k]=c;} id[i]=c; }
    var pai=Enumerable.Range(0,chave.Count).ToArray();
    int Ach(int x){ while(pai[x]!=x){ pai[x]=pai[pai[x]]; x=pai[x]; } return x; }
    for(int i=0;i<t.Length;i+=3){ int a=Ach(id[t[i]]),b=Ach(id[t[i+1]]); pai[b]=a; int c=Ach(id[t[i+2]]); pai[c]=Ach(a); }
    var g=new Dictionary<int,Ilha>();
    for(int i=0;i<t.Length;i+=3){ int r=Ach(id[t[i]]); if(!g.TryGetValue(r,out var il)){ il=new Ilha(); il.b=new Bounds(w[t[i]],Vector3.zero); g[r]=il; }
      il.tris.Add(i); for(int k=0;k<3;k++) il.b.Encapsulate(w[t[i+k]]); }
    foreach(var il in g.Values){
      Vector3 ns=Vector3.zero; float ar=0; var cen=Vector3.zero;
      foreach(var i in il.tris){ var c=Vector3.Cross(w[t[i+1]]-w[t[i]], w[t[i+2]]-w[t[i]]); var a=c.magnitude*0.5f; ar+=a;
        if(c.sqrMagnitude>1e-12f){ var nn=c.normalized; if(ns.sqrMagnitude>0 && Vector3.Dot(nn,ns)<0) nn=-nn; ns+=nn*a; } cen+=(w[t[i]]+w[t[i+1]]+w[t[i+2]])*a/3f; }
      il.area=ar; il.n=ns.sqrMagnitude>0?ns.normalized:Vector3.up; if(ar>0) cen/=ar;
      float mn=1e9f,mx=-1e9f; foreach(var i in il.tris) for(int k=0;k<3;k++){ float d=Vector3.Dot(w[t[i+k]]-cen,il.n); mn=Mathf.Min(mn,d); mx=Mathf.Max(mx,d); }
      il.esp=mx-mn; il.plana = il.esp<0.03f || il.tris.Count<=2;
    }
    return g.Values.ToList();
  }
  static bool Encostada(Vector3 c, Vector3 n, GameObject eu, float dist=0.35f){
    foreach(var d in new[]{n,-n}){ foreach(var h in Physics.RaycastAll(c-d*0.01f,d,dist)){ if(h.collider.gameObject==eu) continue; return true; } }
    return false;
  }
  static bool EhPedra(Material m){ if(!m) return false; var s=m.name.ToLower(); return (s.Contains("pedra")||s.Contains("stone")||s.Contains("rock")) && !s.Contains("calcada"); }
  public static string Run(){
    var modo="@ARG@"; if(modo.StartsWith("@")) modo="listar";
    if(EditorApplication.isPlaying||EditorApplication.isCompiling) return "ERRO: em Play/compilando";
    bool aplicar = modo=="aplicar";
    var rel=new StringBuilder(); var resumo=new StringBuilder(); Physics.SyncTransforms();
    if(aplicar && !AssetDatabase.IsValidFolder(PASTA)) AssetDatabase.CreateFolder("Assets/PipaVerse/Cenario/ReeloCity","SemPlacasPedra");
    var paredes = Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude,FindObjectsSortMode.None).Where(r=>r.name.StartsWith("Casa_")&&(r.name.Contains("_Paredes")||r.name.EndsWith("_Tijolo"))).ToList();
    int nObj=0,nTriTot=0,nCasaEmb=0,nCasaCunhal=0,nOutros=0,nFrestaTampa=0,nFrestaApaga=0,nSemParede=0; var mantidas=new List<string>();
    var feitos=new List<string>();
    foreach(var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude,FindObjectsSortMode.None)){
      var mf=r.GetComponent<MeshFilter>(); if(!mf||!mf.sharedMesh) continue; var m=mf.sharedMesh;
      bool frestas = r.name=="Preenchimento_frestas";
      bool casaPedras = r.name.StartsWith("Casa_") && r.name.EndsWith("_Pedras");
      var mats=r.sharedMaterials; if(!frestas && !casaPedras && !mats.Any(EhPedra)) continue;
      if(!m.isReadable){ rel.AppendLine("ILEGIVEL "+P(r.transform)); continue; }
      { var ap=AssetDatabase.GetAssetPath(m).ToLower(); if(ap.EndsWith(".glb")||ap.EndsWith(".fbx")||ap.EndsWith(".gltf")){ if(!frestas&&!casaPedras){ mantidas.Add("MODELO IMPORTADO aprovado (não mexido): "+P(r.transform)+" "+ap); continue; } } }
      var tr=r.transform; var vl=m.vertices; var w=new Vector3[vl.Length]; for(int i=0;i<vl.Length;i++) w[i]=tr.TransformPoint(vl[i]);
      var novas=new List<int>[m.subMeshCount]; bool mudou=false; int tirados=0;
      int subCalc=-1; if(frestas){ for(int s=0;s<mats.Length&&s<m.subMeshCount;s++) if(mats[s]&&mats[s].name=="Rua_Calcada"){subCalc=s;break;}
        if(subCalc<0) for(int s=0;s<mats.Length&&s<m.subMeshCount;s++) if(mats[s]&&mats[s].name.ToLower().Contains("calcada")){subCalc=s;break;} }
      var extraCalc=new List<int>();
      float baseY=0; Bounds corpo=r.bounds;
      if(casaPedras){ var casa=r.name.Substring(5,r.name.Length-12); var pa=paredes.Where(p=>p.name.StartsWith("Casa_"+casa+"_")).ToList();
        if(pa.Count>0){ baseY=pa.Min(p=>p.bounds.min.y); corpo=pa[0].bounds; foreach(var p in pa) corpo.Encapsulate(p.bounds);} else baseY=r.bounds.min.y; }
      for(int s=0;s<m.subMeshCount;s++){
        var t=m.GetTriangles(s); var mat=s<mats.Length?mats[s]:null; var tirar=new HashSet<int>();
        if(frestas){
          if(mat && mat.name.Contains("tri_pedra") && !mat.name.Contains("calcada")){
            for(int i=0;i<t.Length;i+=3){ var a=w[t[i]];var b=w[t[i+1]];var c=w[t[i+2]]; var nn=Vector3.Cross(b-a,c-a); var cen=(a+b+c)/3f;
              bool horiz = nn.sqrMagnitude>1e-12f && Mathf.Abs(nn.normalized.y)>0.9f; float d=99;
              if(horiz) foreach(var h in Physics.RaycastAll(cen+Vector3.up*0.005f,Vector3.down,1.5f).OrderBy(h=>h.distance)){ if(h.collider.gameObject==r.gameObject) continue; d=h.distance; break; }
              if(horiz && d<=0.25f && subCalc>=0){ extraCalc.Add(t[i]); extraCalc.Add(nn.y>0?t[i+1]:t[i+2]); extraCalc.Add(nn.y>0?t[i+2]:t[i+1]); nFrestaTampa++; } else nFrestaApaga++;
              tirar.Add(i); }
            rel.AppendLine($"FRESTAS sub{s} {mat.name}: {t.Length/3} tris (tampa calçada acumulada={nFrestaTampa}, apagados={nFrestaApaga})");
          }
        } else if(casaPedras || EhPedra(mat)){
          foreach(var il in Ilhas(w,t)){
            string motivo=null; var sz=il.b.size;
            if(casaPedras && il.b.min.y<baseY+0.30f && il.b.max.y<baseY+1.45f && (Mathf.Min(sz.x,sz.z)<=0.12f || sz.y<=0.13f)) {   // placa fina ou soleira/toco baixo; guias (0,26x0,20) e pilares 3D ficam
              bool semParede = il.b.max.y>baseY+0.4f && !Encostada(il.b.center,new Vector3(Mathf.Abs(il.n.x)>Mathf.Abs(il.n.z)?1:0,0,Mathf.Abs(il.n.x)>Mathf.Abs(il.n.z)?0:1),r.gameObject,0.25f);
              if(semParede){ nSemParede++; mantidas.Add("GUARDA-CORPO/PARAPEITO de pedra sem parede atrás (não apagado: abriria beirada) "+P(r.transform)+" "+V3(il.b.min)+".."+V3(il.b.max)); }
              else { motivo="chao(embasamento/soleira/toco)"; nCasaEmb++; } }
            else if(casaPedras && sz.y>0.28f && sz.y<0.36f && Mathf.Min(sz.x,sz.z)<=0.085f && Mathf.Max(sz.x,sz.z)>=0.25f && Mathf.Max(sz.x,sz.z)<=0.75f) { motivo="cunhal"; nCasaCunhal++; }
            else if(casaPedras && il.b.min.y>baseY+0.85f && il.b.max.y<baseY+1.06f && sz.y<0.1f && Mathf.Max(sz.x,sz.z)>0.3f) { motivo="capa do embasamento"; nCasaEmb++; }
            else if(il.plana && Mathf.Abs(il.n.y)<=0.9f){
              bool incl = Mathf.Abs(il.n.y)>0.15f; bool enc = Encostada(il.b.center,il.n,r.gameObject);
              if(incl || enc || il.area<3f){ motivo=(incl?"placa inclinada":enc?"placa encostada":"placa solta")+$" esp={il.esp*100:F1}cm area={il.area:F2}m2"; nOutros++; }
              else mantidas.Add($"{P(r.transform)} [{(mat?mat.name:"-")}] vertical {il.area:F1} m2 sem nada atrás (é a parede) {V3(il.b.min)}..{V3(il.b.max)}");
            }
            if(motivo!=null){ foreach(var i in il.tris) tirar.Add(i); if(!casaPedras || motivo!="cunhal" && motivo.StartsWith("chao")==false) rel.AppendLine($"  {P(r.transform)} [{(mat?mat.name:"-")}] {motivo} {V3(il.b.min)}..{V3(il.b.max)} tris={il.tris.Count}"); }
          }
        }
        if(tirar.Count>0){ mudou=true; tirados+=tirar.Count; var nl=new List<int>(); for(int i=0;i<t.Length;i+=3) if(!tirar.Contains(i)){ nl.Add(t[i]); nl.Add(t[i+1]); nl.Add(t[i+2]); } novas[s]=nl; }
      }
      if(extraCalc.Count>0){ mudou=true; if(novas[subCalc]==null) novas[subCalc]=m.GetTriangles(subCalc).ToList(); novas[subCalc].AddRange(extraCalc); }
      if(!mudou) continue;
      nObj++; nTriTot+=tirados; feitos.Add($"{P(r.transform)} | malha {m.name} ({AssetDatabase.GetAssetPath(m)}) | -{tirados} tris");
      if(aplicar){
        var nm=Object.Instantiate(m); nm.name=m.name.EndsWith("_semPlacas")?m.name:m.name+"_semPlacas";
        for(int s=0;s<m.subMeshCount;s++) if(novas[s]!=null) nm.SetTriangles(novas[s],s,false);
        nm.RecalculateBounds();
        var arq=AssetDatabase.GenerateUniqueAssetPath($"{PASTA}/{r.name}_semPlacas.asset"); AssetDatabase.CreateAsset(nm,arq);
        Undo.RecordObject(mf,"r3"); mf.sharedMesh=nm; var mc=r.GetComponent<MeshCollider>(); if(mc && mc.sharedMesh==m) mc.sharedMesh=nm;
      }
    }
    resumo.AppendLine($"MODO {modo}: objetos alterados={nObj}; triângulos tirados={nTriTot}; Casa_*_Pedras: ilhas de chão={nCasaEmb} (sem parede atrás={nSemParede}), cunhais planos={nCasaCunhal}; outras placas de pedra={nOutros}; Preenchimento_frestas: tris de pedra que viraram calçada (tampa)={nFrestaTampa}, apagados={nFrestaApaga}; verticais mantidas (são a própria parede)={mantidas.Count}");
    var txt=resumo+"\n--- OBJETOS\n"+string.Join("\n",feitos)+"\n--- DETALHE\n"+rel+"\n--- MANTIDAS\n"+string.Join("\n",mantidas);
    File.WriteAllText(R3+"placas_"+modo+".txt", txt);
    if(aplicar){ AssetDatabase.SaveAssets(); var cena=EditorSceneManager.GetActiveScene(); EditorSceneManager.MarkSceneDirty(cena); EditorSceneManager.SaveScene(cena); resumo.AppendLine("cena salva: "+cena.path); }
    return resumo.ToString();
  }
}
