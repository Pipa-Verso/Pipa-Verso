using UnityEngine;
using PipaVerse;
using PipaVerse.Demo;
using UnityEngine.SceneManagement;
using System.Reflection;
using System.Collections;
public static class Script{
 const BindingFlags F=BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public;
 static T C<T>(object o,string n)=>(T)o.GetType().GetField(n,F).GetValue(o);
 static bool Seguro(Jogo j)=>Application.isPlaying && j!=null && SceneManager.GetActiveScene().name=="ReeloCity" && !SceneManager.GetSceneByName("Quarto").isLoaded && !(bool)typeof(Jogo).GetProperty("NoQuarto",F).GetValue(j) && EstadoDemo.SemGravar && EstadoDemo.SemGravarTeste && ModoJogo.Historia;
 public static string Run(){
   var j=Object.FindFirstObjectByType<Jogo>();
   if(!Seguro(j))return "ABORT";
   var p=C<Pipa>(j,"pipa");var jog=C<Jogador>(j,"jogador");var mi=C<object>(j,"missao");
   j.StartCoroutine(Medir(j,mi));return "aguarda carga e mede 60s";
 }
 static IEnumerator Medir(Jogo j,object mi){
   var lista=C<IList>(mi,"praca_");
   int Ativas(){
     int n=0;
     foreach(var e in lista){var k=C<Pipa>(e,"kite");if(k!=null&&k.Active)n++;}
     return n;
   }
   float t=Time.realtimeSinceStartup;
   while(Ativas()<1&&Time.realtimeSinceStartup-t<50)yield return new WaitForSecondsRealtime(1);
   if(!Seguro(j))yield break;
   var log=new System.Text.StringBuilder();
   log.AppendLine($"Unity Editor {Application.unityVersion} assembly={typeof(Pipa).Module.ModuleVersionId} total={lista.Count} ativas={Ativas()}");
   using(var main=Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Internal,"Main Thread",512))
   using(var render=Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Internal,"Render Thread",512))
   using(var pipas=Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Scripts,"PV.Missao.Pipas",512))
   using(var total=Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Scripts,"PV.Missao.Combate",512))
   using(var pares=Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Scripts,"PV.Combate.Pares",512))
   using(var aparar=Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Scripts,"PV.Combate.Aparar",512)){
     long mem=UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong();
     long m=0,r=0,q=0,z=0;long a=0,b=0,pa=0,pb=0;
     int n=0;
     t=Time.realtimeSinceStartup;
     while(Time.realtimeSinceStartup-t<60){
       yield return null;
       if(!Seguro(j))yield break;
       n++;
       if(main.Valid)m+=main.LastValue;if(render.Valid)r+=render.LastValue;if(pipas.Valid)q+=pipas.LastValue;if(total.Valid)z+=total.LastValue;
       if(pares.Valid){a+=pares.LastValue;pa=System.Math.Max(pa,pares.LastValue);}
       if(aparar.Valid){b+=aparar.LastValue;pb=System.Math.Max(pb,aparar.LastValue);}
     }
     float tempo=Time.realtimeSinceStartup-t;
     log.AppendLine($"segundos={tempo} quadros={n} fps={n/tempo} ativasFim={Ativas()} memoriaBytes={mem} fim={UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong()}");
     log.AppendLine($"ms main={m/1e6/n} render={r/1e6/n} pipas={q/1e6/n} combate={z/1e6/n}");log.AppendLine($"pares={pares.Valid} mediaNs={a/n} picoNs={pa} aparar={aparar.Valid} mediaNs={b/n} picoNs={pb}");
   }
   System.IO.File.WriteAllText(System.IO.Path.GetFullPath("../tools/pedidos_2026-12-12b/t1_linha_fatear/custo_"+System.DateTime.Now.ToString("yyyyMMdd_HHmmss")+".txt"),log.ToString());
 }
}
