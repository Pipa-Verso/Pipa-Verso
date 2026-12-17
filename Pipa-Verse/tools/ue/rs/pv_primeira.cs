using UnityEngine;
using PipaVerse.Lobby;
using PipaVerse.Demo;
using PipaVerse.AvatarProprio;
using System.Linq;
using System.Reflection;
using Newtonsoft.Json.Linq;
public static class Script {
 const BindingFlags F=BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic;
 public static string Run(){
   if(!Application.isPlaying || UnityEngine.SceneManagement.SceneManager.GetActiveScene().name!="ReeloCity" ||
      !EstadoDemo.SemGravarTeste || !EstadoDemo.SemGravar || Object.FindFirstObjectByType<LobbyOnline>()!=null)return "ABORT";
   var l=LobbyOnline.Criar();
   l.StartCoroutine(Teste(l));return "iniciado";
 }
 static System.Collections.IEnumerator Teste(LobbyOnline l){
   var esp=l.GetComponent<EspelhoLobby>();
   var tipo=typeof(LobbyOnline);
   string ficha=null;int vezes=0;
   bool Posse(EntradaCatalogo e)=>(bool)tipo.GetMethod("Posse",F).Invoke(l,new object[]{e});
   var log=new System.Text.StringBuilder();
   try{
     var tarefa=esp.AbrirPrimeira(Posse,f=>{vezes++;ficha=f;}).GetAwaiter();
     var limite=Time.realtimeSinceStartup+35;
     while(!tarefa.IsCompleted&&Time.realtimeSinceStartup<limite)yield return null;
     if(!tarefa.IsCompleted){log.AppendLine("tempo");yield break;}
     tarefa.GetResult();yield return null;
     log.AppendLine($"aberto={esp.Aberto}");
     var c=typeof(EspelhoLobby).GetField("criacao",F).GetValue(esp);
     var cat=CatalogoAvatar.Instancia;
     int permitidas=cat.entradas.Count(x=>x!=null&&x.precoLoja>0&&Posse(x));
     log.AppendLine($"pagasPermitidas={permitidas}");
     while((int)c.GetType().GetField("ocupado",F).GetValue(c)>0&&Time.realtimeSinceStartup<limite)yield return null;
     c.GetType().GetMethod("Confirmar",F).Invoke(c,null);yield return null;
     log.AppendLine($"fechou={!esp.Aberto} confirmacoes={vezes} ficha={!string.IsNullOrEmpty(ficha)}");
     if(!string.IsNullOrEmpty(ficha)){
       var ids=JObject.Parse(ficha)["equippedAssetIds"] as JArray;
       log.AppendLine($"itens={ids?.Count} pagas={ids?.Count(v=>cat.Entrada((string)v)?.precoLoja>0)}");
     }
   } finally{
     System.IO.File.WriteAllText("../tools/pedidos_2026-12-12b/t3_lobby/cq/primeira_"+System.DateTime.Now.ToString("yyyyMMdd_HHmmss")+".txt",log.ToString());
     Object.Destroy(l.gameObject);
   }
 }
}
