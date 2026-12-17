using UnityEngine;
using UnityEngine.SceneManagement;
using PipaVerse;
using System.Reflection;
using System.Collections.Generic;
public static class Script {
 const BindingFlags F=BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance;
 static T Campo<T>(object p,string n)=>(T)p.GetType().GetField(n,F).GetValue(p);
 static readonly List<Pipa> criadas=new List<Pipa>();
 static Pipa Criar(string nome,Vector3 centro,Vector3 raio){
   var p=new Pipa(new Vento{rajadas=0},Color.white);
   criadas.Add(p);
   p.state=EstadoPipa.Voando; p.position=centro+raio; p.owner=nome; p.leve=true;
   p.canCutLines=p.canBeCut=true; p.requiresActivePull=false; p.slack=false; p.taut=1;
   p.nivelLinha=1; p.lineLength=2*raio.magnitude;
   typeof(Pipa).GetField("anchor",F).SetValue(p,centro-raio);
   var pts=Campo<Vector3[]>(p,"linePts");
   for(int i=0;i<pts.Length;i++) pts[i]=centro+raio*(2f*i/(pts.Length-1)-1);
   p.Linha.enabled=true; p.Linha.SetPositions(pts);
   return p;
 }
 static void Limpar(){
   foreach(var p in criadas){
     p.TrechoMao?.Destruir();
     foreach(var t in Campo<List<TrechoLinha>>(p,"largados")) t.Destruir();
     p.Destruir();
   }
   criadas.Clear();
 }
 public static string Run(){
   var j=Object.FindFirstObjectByType<Jogo>();
   if(!Application.isPlaying || SceneManager.GetActiveScene().name!="ReeloCity" || SceneManager.GetSceneByName("Quarto").isLoaded ||
      j==null || (bool)typeof(Jogo).GetProperty("NoQuarto",F).GetValue(j) ||
      !PipaVerse.Demo.EstadoDemo.SemGravarTeste || !PipaVerse.Demo.EstadoDemo.SemGravar) return "ABORT";
   j.StartCoroutine(Medir());
   return "iniciado";
 }
 static System.Collections.IEnumerator Medir(){
   var log=new System.Text.StringBuilder();
   log.AppendLine("Play ReeloCity, pares controlados, assembly "+typeof(Pipa).Module.ModuleVersionId);
   var centro=new Vector3(0,40,0);
   var r=new Vector3(20,15,0);
   var usados=new HashSet<int>();int pico=0,falha=0;
   try{
     for(int k=0;k<20;k++){
       var a=Criar("A",centro,r);a.linhaNaMaoAoCortar=true;a.Cortar(0.5f);
       var b=Criar("B",centro,r);b.linhaNaMaoAoCortar=true;b.Cortar(0.5f);
       var ids=new HashSet<int>();
       foreach(var p in new[]{a,b}){
         for(int j=0;j<3;j++)if(!p.FatearSobra(0.5f,1f/60))falha++;
         var lista=new List<TrechoLinha>(Campo<List<TrechoLinha>>(p,"largados")){p.TrechoMao};
         foreach(var t in lista){
           var go=Campo<GameObject>(t,"go");
           if(!go.activeSelf||t.Acabou||!ids.Add(go.GetInstanceID())||t.Presa!=(t==p.TrechoMao))falha++;
           usados.Add(go.GetInstanceID());
         }
       }
       pico=Mathf.Max(pico,ids.Count);
       var ma=Campo<GameObject>(a.TrechoMao,"go");var mb=Campo<GameObject>(b.TrechoMao,"go");
       a.Destruir();if(ma.activeSelf||!mb.activeSelf)falha++;
       b.Destruir();if(mb.activeSelf)falha++;
       criadas.Clear();
       yield return null;
     }
     log.AppendLine($"ciclos=20 trechos=160 distintos={usados.Count} simultaneos={pico} falhas={falha}");
   }finally{Limpar();}
   System.IO.File.WriteAllText(System.IO.Path.GetFullPath("../tools/pedidos_2026-12-12b/t1_linha_fatear/reuso_"+System.DateTime.Now.ToString("yyyyMMdd_HHmmss")+".txt"),log.ToString());
 }
}
