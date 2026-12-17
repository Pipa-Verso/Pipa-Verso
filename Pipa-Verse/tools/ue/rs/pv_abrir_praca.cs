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
   if(C<object>(j,"tela").ToString()=="Menu"){
     typeof(Jogo).GetField("vindoDoQuarto",F).SetValue(j,true);
     typeof(Jogo).GetMethod("ContinuarExplorando",F).Invoke(j,null);
     if(!Seguro(j))return "ABORT";
     typeof(Jogo).GetMethod("ConferirPor",F).Invoke(j,new object[]{(Vector3)mi.GetType().GetField("PRACA_VENTO",BindingFlags.Static|BindingFlags.NonPublic).GetValue(null)});
   }
   var lista=mi!=null?C<IList>(mi,"praca_"):null;
   var sb=new System.Text.StringBuilder();
   sb.AppendLine($"jogo={C<object>(j,"tela")} pos={jog.Posicao} mao={jog.PosicaoMao()} pipa={p.state} npcs={lista?.Count} time={Time.timeScale}");
   if(lista!=null)foreach(var e in lista){
      var k=C<Pipa>(e,"kite");
      if(k!=null&&k.Active&&Vector3.Distance(k.Ancora,jog.Posicao)<70)sb.AppendLine($"g={C<int>(e,"grupo")} ativa={k.state} mao={k.Ancora} p={k.position} corta={k.canCutLines}");
   }
   return sb.ToString();
 }
}
