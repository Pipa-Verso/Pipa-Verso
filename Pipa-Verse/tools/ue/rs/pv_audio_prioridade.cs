using UnityEngine;
using PipaVerse;
using PipaVerse.Audio;
public static class Script {
 public static string Run(){
   if(!Application.isPlaying || UnityEngine.SceneManagement.SceneManager.GetActiveScene().name!="ReeloCity" || !PipaVerse.Demo.EstadoDemo.SemGravarTeste || !PipaVerse.Demo.EstadoDemo.SemGravar)return "ABORT";
   var a=Object.FindAnyObjectByType<AudioListener>();
   if(a==null)return "sem audio";
   int n=SomLinhaCortando.Toques;
   SomLinhaCortando.Tocar(a.transform.position,false);
   int m=SomLinhaCortando.Toques;
   SomLinhaCortando.Tocar(a.transform.position,true);
   int k=SomLinhaCortando.Toques;
   SomLinhaCortando.Tocar(a.transform.position,false);
   return $"npc={m-n} jogador={k-m} npcRepetido={SomLinhaCortando.Toques-k}";
 }
}
