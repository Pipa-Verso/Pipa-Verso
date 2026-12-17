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
   var dados=new List<string>();
   try{
     var centro=new Vector3(0,40,0); var r=new Vector3(20,15,0);
     var v=Criar("Dono",centro,r); v.leve=false;
     var s=Criar("Avoada",centro-r-Vector3.up*5,r);
     s.ComprimentoRabiola(20);
     const float dt=1f/60;
     var ctrl=new ControlesPipa();
     void Evento(string nome){
       int linha=Mathf.RoundToInt(1000*(s.Active?s.lineLength:Campo<float>(s,"sobraComp")));
       int cauda=Campo<Rabiola>(s,"rabiola").Lacos*300;
       dados.Add(nome+" "+linha+" "+cauda);
     }
     Evento("inicio");
     s.Cortar(.5f); Evento("corte");
     for(int i=0;i<3;i++){if(!s.FatearSobra(.5f,dt))return "falhou corte";Evento("fatear");}
     s.velocity=Vector3.down*2;
     s.ApararNoAr(v,.5f);s.Update(dt,centro,ctrl);
     if(s.EmboladaEm!=v)return "sem vinculo";
     Evento("enrosco");
     var pts=Campo<Vector3[]>(v,"linePts");
     for(int i=0;i<pts.Length;i++)pts[i]+=Vector3.forward*90f*dt*dt;
     typeof(Pipa).GetField("puxaoT",F).SetValue(v,0f);
     s.Update(dt,centro,ctrl);
     if(!s.Avoada)return "sem ruptura";
     Evento("ruptura");
     if(!s.CortarRabiola(10))return "cauda";
     Evento("rabiola");
     System.IO.File.WriteAllLines("../tools/pedidos_2026-12-12b/t3_lobby/qa_vps/fisica.txt",dados);
     return string.Join(", ",dados);
   } finally {Limpar();}
 }
}
