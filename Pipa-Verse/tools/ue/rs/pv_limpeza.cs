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
    foreach(float w in new[]{0f,7f}){
     var s=Criar("Alvo",new Vector3(0,18,0),Vector3.right*8);s.leve=false;
     Campo<Vento>(s,"windField").velocidade=w;
     s.Cortar(0);
     var a=Criar("Cruzando",new Vector3(0,18,0),Vector3.forward*12);a.leve=false;a.tension=5;
     var c=new CombateLinha{ajustes=AjustesCorteLinha.Carregar(),apararDepoisDe=0};
     var arr=new[]{a,s};
     void Mover(float y){
        var pts=Campo<Vector3[]>(a,"linePts");
        for(int i=0;i<33;i++)pts[i].y=18+y;
        a.Linha.SetPositions(pts);a.position=pts[32];
        typeof(Pipa).GetField("anchor",F).SetValue(a,pts[0]);
        c.Update(dt,arr);
     }
     for(int i=0;i<10;i++){Mover(-0.001f);Mover(0.001f);}
     log.AppendLine($"toques lentos: livre={s.Avoada}");
     Mover(-2);Mover(-0.1f);Mover(0.1f);
     log.AppendLine($"cruzamento: preso={s.EmboladaEm==a} fateadas={c.Fateadas}");
     s.Desembolar(); s.Update(dt,centro,new ControlesPipa());
     for(int i=0;i<3;i++)s.FatearSobra(0.5f,dt);
     var soltas=Campo<List<TrechoLinha>>(s,"largados");
     int ini=soltas.Count,n=0; if(ini!=3)throw new System.Exception("faltam fragmentos");
     var ctrl=new ControlesPipa();
     while(n<60*90&&soltas.Count>0){
        s.Update(dt,centro,ctrl);n++;
        if(n%120==0)yield return null;
     }
     log.AppendLine($"vento={w} inicio={ini} tempo={n*dt} fim={soltas.Count} pipa={s.state}");
     Limpar();
    }
   }finally{Limpar();}
   System.IO.File.WriteAllText(System.IO.Path.GetFullPath("../tools/pedidos_2026-12-12b/t1_linha_fatear/limpeza_"+System.DateTime.Now.ToString("yyyyMMdd_HHmmss")+".txt"),log.ToString());
 }
}
