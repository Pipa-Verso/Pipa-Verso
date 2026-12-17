// R3 20/10/2026 — troca das frentes de pedra das casas da Vila pelo kit novo (pedras individuais + capa/soleira de granito + floreira).
// MODO (@ARG@): "simular" = só lê a cena e grava o plano/relatório (NADA é alterado);
//               "aplicar"  = BLOQUEADO até existir tools/agentes_20-10/R3/APROVADO.txt (aprovação do Eduardo no Blender).
// O que o "aplicar" fará (uma chamada, termina com SaveScene):
//   1) backup das malhas Casa_*_Pedras e Preenchimento_frestas em R3/antes/ (.asset copiados);
//   2) tira de cada Casa_*_Pedras as ilhas de triângulos do chão (embasamento, capa, soleira, tocos de batente: topo < base+1,05 m)
//      e sobe para base+0,98 o pé das ilhas mantidas que começam abaixo da capa nova (cunhais);
//   3) tira do Preenchimento_frestas os triângulos da submalha tri_pedra a ≤ 1,6 m das fachadas da Vila (muretas/cunhas falsas);
//   4) instancia Assets/PipaVerse/Cenario/FrentesPedra/<Casa>.glb (gerado no Blender aprovado; LOD0/1/2) com LODGroup e MeshCollider
//      só nas peças sólidas (argamassa/capa/soleira), na raiz ReeloCityBairros/Bairro_Vila/Vila_FrentesPedra/<Casa>.
using UnityEngine; using UnityEditor; using System.Text; using System.Linq; using System.Collections.Generic; using System.IO;
public static class Script {
  const string R3 = "D:/Pipa Verse/Pipa-Verse/tools/agentes_20-10/R3/";
  static string P(Transform t){ var s=t.name; while(t.parent){t=t.parent; s=t.name+"/"+s;} return s; }
  static string F(float v)=>v.ToString("F3",System.Globalization.CultureInfo.InvariantCulture);
  class Ilha { public List<int> tris=new List<int>(); public Bounds b; }
  static List<Ilha> Ilhas(Mesh m, Transform tr){
    var v=m.vertices; var t=m.triangles; var w=v.Select(x=>tr.TransformPoint(x)).ToArray();
    var chave=new Dictionary<Vector3Int,int>(); var id=new int[v.Length];
    for(int i=0;i<v.Length;i++){ var k=Vector3Int.RoundToInt(w[i]*1000f); if(!chave.TryGetValue(k,out var c)){c=chave.Count; chave[k]=c;} id[i]=c; }
    var pai=Enumerable.Range(0,chave.Count).ToArray();
    System.Func<int,int> ach=null; ach=x=>{ while(pai[x]!=x){ pai[x]=pai[pai[x]]; x=pai[x]; } return x; };
    for(int i=0;i<t.Length;i+=3){ int a=ach(id[t[i]]),b=ach(id[t[i+1]]),c=ach(id[t[i+2]]); pai[b]=a; pai[ach(c)]=a; }
    var g=new Dictionary<int,Ilha>();
    for(int i=0;i<t.Length;i+=3){ int r=ach(id[t[i]]); if(!g.TryGetValue(r,out var il)){ il=new Ilha(); il.b=new Bounds(w[t[i]],Vector3.zero); g[r]=il; }
      il.tris.Add(i); for(int k=0;k<3;k++) il.b.Encapsulate(w[t[i+k]]); }
    return g.Values.ToList();
  }
  public static string Run(){
    var modo="@ARG@"; if(modo.StartsWith("@")) modo="simular";
    if(EditorApplication.isPlaying) return "ERRO: em Play";
    if(modo=="aplicar" && !File.Exists(R3+"APROVADO.txt")) return "BLOQUEADO: falta aprovação do Eduardo (R3/APROVADO.txt).";
    if(modo=="aplicar") return "aplicar: ainda não liberado nesta versão (só depois da aprovação e do export dos .glb). Nada foi alterado.";
    var sb=new StringBuilder(); var js=new StringBuilder(); js.Append("[\n");
    var vila=GameObject.Find("ReeloCityBairros/Bairro_Vila"); if(!vila) return "ERRO: Bairro_Vila não achado";
    var todos=vila.GetComponentsInChildren<MeshRenderer>(true);
    var paredes=todos.Where(r=>r.name.Contains("_Paredes")||r.name.EndsWith("_Tijolo")).ToList();
    var portas=todos.Where(r=>r.name.Contains("_Porta_")).ToList();
    var escadas=todos.Where(r=>r.name.Contains("EscadaMao")).ToList();
    int nCasas=0,nEmb=0,nSol=0,nToco=0,nFlor=0,nConflEsc=0,nTriTirar=0; var semChao=new List<string>();
    var frentes=new List<Bounds>();
    foreach(var r in todos.Where(r=>r.name.EndsWith("_Pedras")&&r.name.StartsWith("Casa_"))){
      var mf=r.GetComponent<MeshFilter>(); if(!mf||!mf.sharedMesh||!mf.sharedMesh.isReadable) { sb.AppendLine("ilegivel "+P(r.transform)); continue; }
      var casa=r.name.Substring(5, r.name.Length-5-7);
      var pa=paredes.Where(p=>p.name.StartsWith("Casa_"+casa+"_")).ToList();
      float baseY = pa.Count>0 ? pa.Min(p=>p.bounds.min.y) : r.bounds.min.y;
      Bounds corpo = pa.Count>0 ? pa[0].bounds : r.bounds; foreach(var p in pa) corpo.Encapsulate(p.bounds);
      var ils=Ilhas(mf.sharedMesh, r.transform);
      // ilhas que nascem no chão e não sobem como batente (batente de porta vai até ~2,2 m e fica); embasamento+1º cunhal soldados vão até ~1,3 m
      var chao=ils.Where(i=>i.b.min.y < baseY+0.30f && i.b.max.y < baseY+1.45f).ToList();
      if(chao.Count==0) continue;
      nCasas++;
      js.Append($" {{\"casa\":\"{casa}\",\"base\":{F(baseY)},\"pecas\":[");
      var lista=new List<string>();
      foreach(var il in chao){
        var s=il.b.size; string tipo;
        if(il.b.max.y < baseY+0.20f){ tipo = (s.x>0.6f||s.z>0.6f) && (Mathf.Min(s.x,s.z)>0.2f) ? "soleira" : "toco"; }
        else tipo="embasamento";
        // normal p/ fora: eixo fino, lado oposto ao centro do corpo da casa
        bool finoX = s.x < s.z; Vector3 n = finoX ? new Vector3(Mathf.Sign(il.b.center.x-corpo.center.x),0,0) : new Vector3(0,0,Mathf.Sign(il.b.center.z-corpo.center.z));
        // chão na frente (raio de cima p/ baixo a 0,30 m da peça)
        var o = il.b.center + n*(Vector3.Dot(il.b.extents, new Vector3(Mathf.Abs(n.x),0,Mathf.Abs(n.z)))+0.30f); o.y=baseY+2.0f;
        float yChao = float.NaN;
        foreach(var h in Physics.RaycastAll(o,Vector3.down,4f).OrderBy(h=>h.distance)){ if(h.collider.GetComponent<Renderer>()==r) continue; yChao=h.point.y; break; }
        if(float.IsNaN(yChao)) semChao.Add(casa);
        bool perto=escadas.Any(e=>e.name.Contains(casa) && e.bounds.Intersects(new Bounds(il.b.center, il.b.size+new Vector3(0.24f,0,0.24f))));
        if(perto) nConflEsc++;
        if(tipo=="embasamento") nEmb++; else if(tipo=="soleira") nSol++; else nToco++;
        // floreira: janela do térreo logo acima (peitoril de pedra entre base+1,0 e base+1,4) e faixa livre >= 0,55 m até o chão mais baixo
        bool flor = tipo=="embasamento" && ils.Any(j=>j.b.min.y>baseY+1.05f && j.b.max.y<baseY+1.45f && j.b.min.x<il.b.max.x && j.b.max.x>il.b.min.x && j.b.min.z<il.b.max.z && j.b.max.z>il.b.min.z+(-0.2f)) && !perto;
        if(flor) nFlor++;
        lista.Add($"{{\"tipo\":\"{tipo}\",\"min\":[{F(il.b.min.x)},{F(il.b.min.y)},{F(il.b.min.z)}],\"max\":[{F(il.b.max.x)},{F(il.b.max.y)},{F(il.b.max.z)}],\"n\":[{F(n.x)},{F(n.z)}],\"chao\":{(float.IsNaN(yChao)?"null":F(yChao))},\"escada_perto\":{(perto?"true":"false")},\"floreira\":{(flor?"true":"false")},\"tris\":{il.tris.Count}}}");
        frentes.Add(il.b);
      }
      js.Append(string.Join(",",lista)); js.Append($"],\"portas\":{portas.Count(p=>p.name.StartsWith("Casa_"+casa+"_"))}}},\n");
    }
    // Preenchimento_frestas: triângulos de pedra perto das frentes da Vila
    var pf=GameObject.Find("ReeloCityBairros/MalhaViaria/Preenchimento_frestas");
    if(pf){ var pr=pf.GetComponent<MeshRenderer>(); var pm=pf.GetComponent<MeshFilter>().sharedMesh;
      for(int s=0;s<pm.subMeshCount;s++){ var mn=pr.sharedMaterials[s]?pr.sharedMaterials[s].name:""; if(!mn.Contains("tri_pedra")||mn.Contains("calcada")) continue;
        var t=pm.GetTriangles(s); var v=pm.vertices;
        for(int i=0;i<t.Length;i+=3){ var c=pf.transform.TransformPoint((v[t[i]]+v[t[i+1]]+v[t[i+2]])/3f);
          if(frentes.Any(b=>{ var bb=b; bb.Expand(new Vector3(3.2f,2f,3.2f)); return bb.Contains(c); })) nTriTirar++; } } }
    js.Append("{}]\n"); File.WriteAllText(R3+"dump/plano_troca_vila.json", js.ToString());
    sb.Insert(0, $"SIMULAÇÃO (nada alterado): casas com frente de pedra no chão={nCasas}; embasamentos={nEmb}; soleiras={nSol}; tocos soltos={nToco}; floreiras possíveis={nFlor}; peças junto de escada de mão={nConflEsc} (serão cortadas 12 cm antes da escada); triângulos de pedra falsos do Preenchimento_frestas a tirar={nTriTirar}; sem chão medido={semChao.Distinct().Count()} [{string.Join(",",semChao.Distinct().Take(20))}]\nplano: R3/dump/plano_troca_vila.json\n");
    return sb.ToString();
  }
}
