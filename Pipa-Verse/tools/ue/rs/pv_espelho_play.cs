using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using PipaVerse.Lobby;
using PipaVerse.Demo;
using System.Linq;
using System.IO;
public static class Script {
 static bool Seguro()=>Application.isPlaying && UnityEngine.SceneManagement.SceneManager.GetActiveScene().name=="ReeloCity" && EstadoDemo.SemGravarTeste && EstadoDemo.SemGravar;
 public static string Run(){
   if(!Seguro() || Keyboard.current==null || Object.FindFirstObjectByType<LobbyOnline>()!=null)return "ABORT";
   var l=LobbyOnline.Criar();
   var path=Path.GetFullPath("../tools/pedidos_2026-12-12b/t3_lobby/cq/esc_"+System.DateTime.Now.ToString("yyyyMMdd_HHmmss")+".txt");
   l.StartCoroutine(Executar(l,path));
   return path;
 }
 static System.Collections.IEnumerator Executar(LobbyOnline l,string path){
   var palco=l.GetComponent<LobbyPalco>();
   var esp=l.GetComponent<EspelhoLobby>();
   var kb=Keyboard.current;
   bool pressionou=false;
   try{
     var carga=palco.Principal.Carregar("").GetAwaiter();
     float inicio=Time.realtimeSinceStartup;
     while(!carga.IsCompleted && Time.realtimeSinceStartup-inicio<30)yield return null;
     if(!carga.IsCompleted || !carga.GetResult() || !palco.PrincipalPronto){File.AppendAllText(path,"avatar indisponivel");yield break;}
     palco.Religar();
     foreach(string nome in new[]{"nav_4","meu_personagem"}){
       if(!Seguro())yield break;
       var botao=l.GetComponentsInChildren<UnityEngine.UI.Button>(true).Single(b=>b.name==nome);
       string antes=palco.Principal.Definicao();
       botao.onClick.Invoke();
       yield return null;
       File.AppendAllText(path,nome+" abriu="+esp.Aberto+" ");
       if(!esp.Aberto)yield break;
       InputSystem.QueueStateEvent(kb,new KeyboardState(Key.Escape)); pressionou=true;
       yield return null;
       File.AppendAllText(path,"esc="+kb.escapeKey.wasPressedThisFrame+" ");
       InputSystem.QueueStateEvent(kb,new KeyboardState()); pressionou=false;
       yield return null;
       File.AppendAllText(path,"fechou="+(!esp.Aberto)+" fichaIgual="+(antes==palco.Principal.Definicao())+"\n");
       if(esp.Aberto)yield break;
     }
   }finally{
     if(pressionou)InputSystem.QueueStateEvent(kb,new KeyboardState());
     if(esp!=null && esp.Aberto)esp.Voltar();
     Object.Destroy(l.gameObject);
   }
 }
}
