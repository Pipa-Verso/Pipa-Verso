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
   var aj=AjustesCorteLinha.Carregar();
   const float dt=1f/60;
   try {
     for(int k=0;k<=10;k++){
       yield return new WaitForSeconds(aj.somIntervaloMin+dt);
       if(SceneManager.GetActiveScene().name!="ReeloCity" || SceneManager.GetSceneByName("Quarto").isLoaded || !PipaVerse.Demo.EstadoDemo.SemGravarTeste || !PipaVerse.Demo.EstadoDemo.SemGravar) yield break;
       var a=Criar("PVA",centro,r);
       a.leve=false;
       var b=Criar("PVB",k==10?centro+Vector3.forward*0.6f:centro,k==10?r:new Vector3(0,15,20));
       if(k%2==1)b.state=EstadoPipa.Recolhendo;
       var c=new CombateLinha{ajustes=aj};
       var par=new[]{a,b}; int som=PipaVerse.Audio.SomLinhaCortando.Toques;
       int passos=0,engates=0,cruz=0;
       // Um passo para detectar, um para a margem de soma de floats no limiar.
       int teto=Mathf.CeilToInt(Mathf.Max(aj.tempoMaxCruzado,aj.tempoMaxSeguranca)/dt)+2;
       while(passos<teto && c.Cortes==0){
         c.Update(dt,par); passos++;
         if(a.EngateEm!=null || b.EngateEm!=null)engates++;
         if(c.Cruzamentos>0)cruz++;
       }
       log.AppendLine($"k={k} passos={passos} cruz={cruz} cortes={c.Cortes} som={PipaVerse.Audio.SomLinhaCortando.Toques-som} engates={engates} saidas={c.SaidasSemCorte}");
       Limpar();
     }
     // Sobra em X, linha ativa em Z, deslocamento normal em Y.
     // 0,2 m em 1/60 s = 12 m/s e ângulo de 90 graus.
     var solta=Criar("PVSolta",centro,Vector3.right*20);
     solta.Cortar(0f);
     var ativa=Criar("PVAtiva",centro,Vector3.forward*20);
     ativa.leve=false;
     var combate=new CombateLinha{ajustes=aj,apararDepoisDe=0};
     var duas=new[]{ativa,solta};
     void Mover(float y){
       var meio=Vector3.Lerp(solta.Linha.GetPosition(0),solta.Linha.GetPosition(32),0.5f)+Vector3.up*y;
       var pts=Campo<Vector3[]>(ativa,"linePts");
       for(int i=0;i<33;i++) pts[i]=meio+Vector3.forward*(40*i/32f-20);
       ativa.Linha.SetPositions(pts); ativa.position=pts[32];
       typeof(Pipa).GetField("anchor",F).SetValue(ativa,pts[0]);
       combate.Update(dt,duas);
     }
     for(int i=0;i<10;i++){Mover(-0.1f);Mover(0.1f);}
     log.AppendLine($"sem tensao: captura={solta.EmboladaEm!=null} cortes={combate.Fateadas}");
     ativa.tension=5;
     typeof(Pipa).GetField("puxaoT",F).SetValue(ativa,0f);
     for(int i=0;i<3;i++){
       Mover(-2);Mover(-0.1f);Mover(0.1f);Mover(-0.1f);Mover(0.1f);
       log.AppendLine($"varredura={i+1} fateadas={combate.Fateadas} sobra={Campo<float>(solta,"sobraComp")} cortesAtivos={combate.Cortes}");
     }
     Limpar();
     foreach(float f in new[]{0.25f,0.5f,0.75f}){
       var p=Criar("PVC",centro,r); p.linhaNaMaoAoCortar=true;
       var vis=new Vector3[33]; p.Linha.GetPositions(vis);
       for(int i=0;i<33;i++)vis[i].z+=0.8f*Mathf.Sin(Mathf.PI*i/32);
       p.Linha.SetPositions(vis);
       p.Cortar(f);
       float max=0;
       foreach(var lr in new[]{Campo<LineRenderer>(p.TrechoMao,"lr"),p.Linha}){
         for(int i=0;i<lr.positionCount;i++){
           float u=i/(float)(lr.positionCount-1);
           float x=32*(lr==p.Linha?1-(1-f)*u:f*u);
           int q=Mathf.Min(31,(int)x);
           max=Mathf.Max(max,Vector3.Distance(lr.GetPosition(i),Vector3.Lerp(vis[q],vis[q+1],x-q)));
         }
       }
       log.AppendLine($"f={f} mao={p.TrechoMao.Comprimento} sobra={Campo<float>(p,"sobraComp")} maxInicial={max} ponta={Vector3.Distance(p.TrechoMao.Ponta,p.Linha.GetPosition(32))}");
       for(int i=0;i<3;i++) if(!p.FatearSobra(0.5f,dt))break;
       var soltas=Campo<List<TrechoLinha>>(p,"largados");
       float soma=Campo<float>(p,"sobraComp");
       foreach(var t in soltas)soma+=t.ComprimentoAlvo>0?t.ComprimentoAlvo:t.Comprimento;
       log.AppendLine($"fateadas={p.Fateadas} fragmentos={soltas.Count} total={soma} esperado={50*(1-f)}");
       p.RecolhendoTrecho=true;
       var ctrl=new ControlesPipa();
       int passosMao=0,aumentos=0;
       while(p.TemTrechoMao && passosMao++<1200){
         float antes=p.TrechoMao.Comprimento;
         p.Update(dt,vis[0],ctrl);
         if(p.TemTrechoMao && p.TrechoMao.Comprimento>antes)aumentos++;
       }
       log.AppendLine($"recolhimento passos={passosMao} aumentos={aumentos} finalizou={!p.TemTrechoMao}");
       Limpar();
     }
   } finally { Limpar(); }
   System.IO.File.WriteAllText(System.IO.Path.GetFullPath("../tools/pedidos_2026-12-12b/t1_linha_fatear/medicao_pares_"+System.DateTime.Now.ToString("yyyyMMdd_HHmmss")+".txt"),log.ToString());
 }
}
