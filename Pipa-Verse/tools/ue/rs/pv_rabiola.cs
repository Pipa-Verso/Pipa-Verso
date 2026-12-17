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
   const float dt=1f/60;
   try{
     foreach(bool solta in new[]{false,true}){
       var p=Criar("Alvo",centro,r); p.leve=false;
       p.ComprimentoRabiola(20);
       if(solta)p.Cortar(0.5f);
       var rab=Campo<Rabiola>(p,"rabiola"); rab.SetVisible(true); rab.Reset(p.position);
       var buf=new Vector3[128]; int n=p.PontosRabiola(buf);
       var a=Criar("Cortador",buf[n/2],Vector3.forward*20);
       typeof(Pipa).GetField("puxaoT",F).SetValue(a,0f);
       var combate=new CombateLinha{ajustes=AjustesCorteLinha.Carregar()};
       int cortes=0;
       for(int k=0;k<2;k++)cortes+=combate.Update(dt,new[]{a,p}).Count;
       log.AppendLine($"solta={solta} n={n} rabiolas={p.RabiolaCortes} controle={p.Active} linha={cortes} estado={p.state} restante={p.FracaoRabiola}");
       Limpar();
     }
     foreach(int idx in new[]{20,15,10,5,0,-1}){
       var p=Criar("Estabilidade",centro,r);
       p.ComprimentoRabiola(20);
       var rab=Campo<Rabiola>(p,"rabiola"); rab.Reset(p.position);
       if(idx<0)p.tail=false; else if(idx<20)p.CortarRabiola(idx);
       float est=(float)typeof(Pipa).GetProperty("EstabilidadeEf",F).GetValue(p);
       log.AppendLine($"idx={idx} fracao={p.FracaoRabiola} est={est} base={p.stability}");
       Limpar();
     }
     float min=float.MaxValue,max=0; string pequeno=null,grande=null;
     foreach(var info in PipasModelos.Todas){
       float escala=PipasModelos.EscalaModelo(info);
       float area=escala*escala*info.largura*info.altura;
       if(area>0&&area<min){min=area;pequeno=info.modelo;}
       if(area>max){max=area;grande=info.modelo;}
     }
     foreach(string modelo in new[]{pequeno,grande}){
       var p=Criar("Modelo",centro,r); p.leve=false; p.TrocarModeloRef(modelo); p.Cortar(0.5f);
       int n=0; var ctrl=new ControlesPipa();
       while(p.Avoada && n++<2400)p.Update(dt,centro-r,ctrl);
       log.AppendLine($"modelo={p.ModeloAtual} limite={p.quedaMaxCortada} tempo={n*dt} estado={p.state}");
       Limpar();yield return null;
     }
   } finally{Limpar();}
   System.IO.File.WriteAllText(System.IO.Path.GetFullPath("../tools/pedidos_2026-12-12b/t1_linha_fatear/rabiola_"+System.DateTime.Now.ToString("yyyyMMdd_HHmmss")+".txt"),log.ToString());
 }
}
