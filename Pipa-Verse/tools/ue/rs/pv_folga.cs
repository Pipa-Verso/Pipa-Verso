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
   var aj=AjustesPipaJogador.Atual;
   if(aj==null)aj=Object.FindFirstObjectByType<AjustesPipaJogador>();
   log.AppendLine($"ajustes={aj!=null} voo={aj!=null&&aj.vooNovo}");
   const float dt=1f/60; var pes=new Vector3(0,25,0);
   var mao=pes+new Vector3(0.5f,1.35f,-0.4f);
   try{
    foreach(int modo in new[]{-1,1,0,2}){
     var a=Criar("Jogador",centro,r); a.leve=false; a.voo=aj; a.Lancar(mao);
     var vento=Campo<Vento>(a,"windField");
     a.position=mao+vento.DirecaoBase()*20+Vector3.up*15;
     a.lineLength=25;
     var ctrl=new ControlesPipa();
     for(int n=0;n<90;n++)a.Update(dt,mao,ctrl,pes);
     a.Apresentar(1,pes,mao);
     var origem=a.position;
     var lado=Campo<Vector3>(a,"side");
     var b=Criar("Outra",a.Linha.GetPosition(16),lado*16+Vector3.up*10);
     var c=new CombateLinha{ajustes=AjustesCorteLinha.Carregar()};
     var par=new[]{a,b};
     c.Update(dt,par);
     int cruz=0,eng=0,subiu=0,zero=0,pior=0;
     string piorP=""; float menor=1000,dist=1000;
     float inicial=a.lineLength;
     if(modo==0)a.Recolher();
     if(modo==1||modo==-1)ctrl.steer=modo;
     string pux="";
     int som=PipaVerse.Audio.SomLinhaCortando.Toques;
     for(int n=0;n<(modo==0?155:60)&&a.Active;n++){
       if(modo==2 && n%15==0)ctrl.puxoes=1;
       var antes=a.lineLength;
       a.Update(dt,mao,ctrl,pes);
       if(!a.Active)break;
       a.Apresentar(1,pes,mao);
       c.Update(dt,par);
       if(modo==2&&n%15==10)pux+=$" T={a.tension:F2} desgaste={b.lineWear:F3}";
       if(a.EngateEm!=null)eng++;
       if(a.lineLength>antes+0.001f)subiu++;
       if(c.EmContato(a)||a.emCorte)cruz++;
       if(a.tension<=0)zero++;else zero=0;
       pior=Mathf.Max(pior,zero);
       dist=Mathf.Min(dist,Vector3.Distance(a.position,b.position));
       if(a.Active){
         for(int i=1;i<33;i++){
           var v=a.Linha.GetPosition(i);
           if(Vector3.Distance(v,mao)<=1)continue;
           float d=Vector3.Distance(v,pes+Vector3.up*Mathf.Clamp(v.y-pes.y,0.62f,1.13f))-0.62f;
           if(d<menor){menor=d;piorP=$"n={n} i={i} mao={(v-mao).magnitude} p={v-pes} ponta={a.position-pes}";}
         }
       }
     }
     log.AppendLine($"modo={modo} cruz={cruz} iniciou={c.Cruzamentos} lado={Vector3.Dot(a.position-origem,lado):F3} dist={dist:F2} engates={eng} aumentos={subiu} inicial={inicial} final={a.lineLength} folga={menor:F3} zero={pior} estado={a.state} cortes={c.Cortes} {piorP} som={PipaVerse.Audio.SomLinhaCortando.Toques-som} {pux}");
     Limpar(); yield return null;
    }
   }finally{Limpar();}
   System.IO.File.WriteAllText(System.IO.Path.GetFullPath("../tools/pedidos_2026-12-12b/t1_linha_fatear/folga_"+System.DateTime.Now.ToString("yyyyMMdd_HHmmss")+".txt"),log.ToString());
 }
}
