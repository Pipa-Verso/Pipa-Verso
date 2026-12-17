// R3 20/10/2026 — SÓ LEITURA. Plano das guarnições de MADEIRA (troca das molduras de pedra em volta de portas e janelas das casas da Vila).
// Aberturas: portas da cena (Casa_*_Porta_*) + janelas/portas instanciadas (AberturasInstanciadas). Molduras de pedra = ilhas de Casa_*_Pedras
// que encostam numa abertura (até 0,35 m). Mede: retângulo da abertura, plano da parede (raio na parede da casa), normal, cor dos materiais.
// Saída: R3/dump/molduras_plano.json
using UnityEngine; using UnityEditor; using System.Linq; using System.Text; using System.Collections.Generic; using System.IO; using Newtonsoft.Json.Linq;
public static class Script {
  const string R3="D:/Pipa Verse/Pipa-Verse/tools/agentes_20-10/R3/";
  class Ab { public string tipo, mat, texPath; public Color cor; public Vector3 c; public Vector3 u, n; public float w, h, y0; }
  static List<Bounds> Ilhas(MeshRenderer r){
    var m=r.GetComponent<MeshFilter>().sharedMesh; var v=m.vertices.Select(x=>r.transform.TransformPoint(x)).ToArray(); var t=m.triangles;
    var key=new Dictionary<Vector3Int,int>(); var id=new int[v.Length]; for(int i=0;i<v.Length;i++){ var k=Vector3Int.RoundToInt(v[i]*1000); if(!key.TryGetValue(k,out var q)){q=key.Count;key[k]=q;} id[i]=q; }
    var pai=Enumerable.Range(0,key.Count).ToArray(); int A(int x){ while(pai[x]!=x){pai[x]=pai[pai[x]];x=pai[x];} return x; }
    for(int i=0;i<t.Length;i+=3){ int a=A(id[t[i]]); pai[A(id[t[i+1]])]=a; pai[A(id[t[i+2]])]=A(a); }
    var g=new Dictionary<int,Bounds>(); for(int i=0;i<t.Length;i++){ int r0=A(id[t[i]]); if(g.TryGetValue(r0,out var bb)){ bb.Encapsulate(v[t[i]]); g[r0]=bb; } else g[r0]=new Bounds(v[t[i]],Vector3.zero); }
    return g.Values.ToList();
  }
  public static string Run(){
    if(EditorApplication.isPlaying) return "ERRO Play"; Physics.SyncTransforms();
    var vila=GameObject.Find("ReeloCityBairros/Bairro_Vila"); var rs=vila.GetComponentsInChildren<MeshRenderer>();
    var pedras=rs.Where(r=>r.name.StartsWith("Casa_")&&r.name.EndsWith("_Pedras")&&r.GetComponent<MeshFilter>().sharedMesh.isReadable).ToList();
    var paredes=rs.Where(r=>r.name.StartsWith("Casa_")&&(r.name.Contains("_Paredes")||r.name.EndsWith("_Tijolo"))).ToList();
    var abs=new List<Ab>();
    Color CorMat(Material m, out string tp){ tp=""; if(!m) return Color.gray; var c=m.HasProperty("_BaseColor")?m.GetColor("_BaseColor"):(m.HasProperty("_Color")?m.color:Color.white); var tx=m.HasProperty("_BaseMap")?m.GetTexture("_BaseMap"):(m.HasProperty("_MainTex")?m.mainTexture:null); if(tx) tp=AssetDatabase.GetAssetPath(tx)+"|"+tx.name; return c; }
    // portas da cena
    foreach(var r in rs.Where(r=>r.name.StartsWith("Casa_")&&r.name.Contains("_Porta_"))){
      var b=r.bounds; var mats=r.sharedMaterials; var mat=mats.FirstOrDefault(m=>m&&m.name.ToLower().Contains("wood"))??mats[0];
      var ab=new Ab{tipo="porta",mat=mat?mat.name:"-"}; ab.cor=CorMat(mat,out ab.texPath); ab.c=b.center; ab.y0=b.min.y; ab.h=b.size.y;
      bool finoX=b.size.x<b.size.z; ab.w=finoX?b.size.z:b.size.x; abs.Add(ab); ab.u=finoX?Vector3.forward:Vector3.right; }
    // janelas/portas instanciadas
    foreach(var comp in Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include,FindObjectsSortMode.None).Where(c=>c.GetType().Name=="AberturasInstanciadas")){
      var so=new SerializedObject(comp); var pp=so.FindProperty("Pecas"); var dados=so.FindProperty("Dados").objectReferenceValue as TextAsset; if(!dados) continue; var bt=dados.bytes; int p=0;
      for(int q=0;q<pp.arraySize&&p<bt.Length;q++){ var e=pp.GetArrayElementAtIndex(q); var m=e.FindPropertyRelative("Perto").objectReferenceValue as Mesh; int n=System.BitConverter.ToInt32(bt,p); p+=4;
        var mm=e.FindPropertyRelative("Materiais"); Material mat=null; for(int k=0;k<mm.arraySize;k++){ var mk=mm.GetArrayElementAtIndex(k).objectReferenceValue as Material; if(mk){ mat=mk; if(mk.name.ToLower().Contains("wood")) break; } }
        for(int i=0;i<n;i++){ var M=new Matrix4x4(); for(int k=0;k<16;k++){ M[k/4,k%4]=System.BitConverter.ToSingle(bt,p); p+=4; }
          if(!m||!(m.name.StartsWith("AbGLB_janela")||m.name.StartsWith("AbGLB_porta"))) continue;
          var bb=m.bounds; var c=M.MultiplyPoint3x4(bb.center); var ax=M.MultiplyVector(Vector3.right); var ay=M.MultiplyVector(Vector3.up);
          var ab=new Ab{tipo=m.name.StartsWith("AbGLB_janela")?"janela":"porta",mat=mat?mat.name:"-"}; ab.cor=CorMat(mat,out ab.texPath);
          ab.c=c; ab.w=bb.size.x*ax.magnitude; ab.h=bb.size.y*ay.magnitude; ab.y0=c.y-ab.h/2; ab.u=new Vector3(ax.x,0,ax.z).normalized; abs.Add(ab); } } }
    // casa dona, normal p/ fora, plano da parede e molduras de pedra encostadas
    var saida=new JArray(); var tirar=new Dictionary<string,List<Bounds>>(); int nAb=0, nIlhas=0; var cores=new Dictionary<string,string>();
    var ilhasCasa=pedras.ToDictionary(r=>r,r=>Ilhas(r));
    foreach(var ab in abs){
      var area=new Bounds(ab.c,new Vector3(ab.w+0.7f,ab.h+0.7f,ab.w+0.7f));
      var pr=pedras.FirstOrDefault(r=>r.bounds.Intersects(area)); if(!pr) continue;   // só casas com moldura de pedra (Vila)
      var casa=pr.name.Substring(5,pr.name.Length-12); var corpoL=paredes.Where(x=>x.name.StartsWith("Casa_"+casa+"_")).ToList(); if(corpoL.Count==0) continue;
      var corpo=corpoL[0].bounds; foreach(var x in corpoL) corpo.Encapsulate(x.bounds);
      var nrm=Vector3.Cross(ab.u,Vector3.up).normalized; if(Vector3.Dot(nrm,ab.c-corpo.center)<0) nrm=-nrm; var u=Vector3.Cross(Vector3.up,nrm).normalized;
      // plano da parede: raio de fora para dentro ao lado da abertura (ignora pedra, porta, janela, marcas)
      float plano=float.NaN; foreach(var lado in new[]{-1f,1f}) foreach(var dy in new[]{0.3f,0.6f}){
        var o=ab.c+u*lado*(ab.w/2+0.14f)+Vector3.up*(dy-ab.h/2+ab.h*0.3f)+nrm*0.8f;
        foreach(var hh in Physics.RaycastAll(o,-nrm,1.6f).OrderBy(x=>x.distance)){ var nn=hh.collider.name; if(nn.StartsWith("Casa_"+casa+"_Paredes")||nn.StartsWith("Casa_"+casa+"_Tijolo")){ float d=Vector3.Dot(hh.point,nrm); if(float.IsNaN(plano)||d>plano) plano=d; break; } } }
      if(float.IsNaN(plano)) plano=Vector3.Dot(ab.c,nrm);
      // molduras de pedra encostadas na abertura
      var rect=new Bounds(ab.c, new Vector3(0,0,0)); rect.Encapsulate(ab.c+u*(ab.w/2+0.35f)+Vector3.up*(ab.h/2+0.35f)); rect.Encapsulate(ab.c-u*(ab.w/2+0.35f)-Vector3.up*(ab.h/2+0.35f)); rect.Expand(new Vector3(0.25f,0,0.25f));
      var minhas=ilhasCasa[pr].Where(b=>rect.Intersects(b) && Mathf.Abs(Vector3.Dot(b.center,nrm)-plano)<0.25f && b.size.y<ab.h+0.8f).ToList();
      if(!tirar.ContainsKey(casa)) tirar[casa]=new List<Bounds>(); foreach(var b in minhas) if(!tirar[casa].Any(x=>x.center==b.center)) { tirar[casa].Add(b); nIlhas++; }
      var chave=ab.mat; if(!cores.ContainsKey(chave)) cores[chave]=$"{ab.cor.r:F3},{ab.cor.g:F3},{ab.cor.b:F3}|{ab.texPath}";
      saida.Add(new JObject{["casa"]=casa,["tipo"]=ab.tipo,["mat"]=ab.mat,["c"]=new JArray(ab.c.x,ab.c.y,ab.c.z),["w"]=ab.w,["h"]=ab.h,["u"]=new JArray(u.x,u.z),["n"]=new JArray(nrm.x,nrm.z),["plano"]=plano,["molduras"]=minhas.Count}); nAb++;
    }
    var js=new JObject{["aberturas"]=saida,["tirar"]=new JObject(tirar.Select(kv=>new JProperty(kv.Key,new JArray(kv.Value.Select(b=>new JArray(b.min.x,b.min.y,b.min.z,b.max.x,b.max.y,b.max.z)))))),["cores"]=new JObject(cores.Select(kv=>new JProperty(kv.Key,kv.Value)))};
    File.WriteAllText(R3+"dump/molduras_plano.json",js.ToString());
    var tam=saida.GroupBy(a=>(string)a["tipo"]+" "+((float)a["w"]).ToString("F2")+"x"+((float)a["h"]).ToString("F2")).Select(g=>g.Key+"="+g.Count());
    return $"aberturas com moldura de pedra={nAb} (portas {saida.Count(a=>(string)a["tipo"]=="porta")}, janelas {saida.Count(a=>(string)a["tipo"]=="janela")}), ilhas de pedra a tirar={nIlhas} em {tirar.Count} casas\ncores: {string.Join(" ; ",cores.Select(kv=>kv.Key+"="+kv.Value))}\ntamanhos: {string.Join(", ",tam.Take(40))}";
  }
}
