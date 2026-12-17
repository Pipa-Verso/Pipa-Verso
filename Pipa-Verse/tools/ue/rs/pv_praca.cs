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
   if(p.state!=EstadoPipa.Guardada)return "ABORT";
   var centro=(Vector3)mi.GetType().GetField("PRACA_VENTO",BindingFlags.Static|BindingFlags.NonPublic).GetValue(null);
   typeof(Jogo).GetMethod("ConferirPor",F).Invoke(j,new object[]{new Vector3(centro.x,float.NaN,centro.z)});
   return $"centro atual {centro} pos={jog.Posicao}";
 }
}
