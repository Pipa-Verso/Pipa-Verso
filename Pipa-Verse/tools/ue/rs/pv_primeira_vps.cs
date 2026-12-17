using UnityEngine;
using PipaVerse.Online;
using PipaVerse.Lobby;
using PipaVerse.Demo;
using PipaVerse.AvatarProprio;
using System.Linq;
using System.Reflection;
using Newtonsoft.Json.Linq;
public static class Script {
 const BindingFlags F=BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic;
 static ClienteServidor Cliente(string id){
   var c=new ClienteServidor(new ConfigServidor{url="http://127.0.0.1:18363/"+id,serverKey="qa",tentativas=1},new TransporteUnity(),new ArmazenamentoNaMemoria());
   typeof(ClienteServidor).GetProperty("Sessao").SetValue(c,new SessaoOnline{userId=id,token="qa",expira=4102444800,refreshExpira=4102444800});
   return c;
 }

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
     var a=Cliente("A");var b=Cliente("B");
     var antes=a.ChamarRpc("conta_estado",new JObject(),false);
     while(!antes.IsCompleted)yield return null;
     if(antes.IsFaulted){log.AppendLine("falhou leitura");yield break;}
     string Ficha(JToken j)=>(string)(j["avatar"] as JObject)?["ficha"]??"";
     if(Ficha(antes.Result)!=""){log.AppendLine("conta ja configurada");yield break;}
     log.AppendLine("A vazia antes");
     tipo.GetField("conta",F).SetValue(l,antes.Result);
     tipo.GetMethod("LerBag",F).Invoke(l,null);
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
       if(vezes!=1||permitidas>0||ids==null||ids.Any(v=>cat.Entrada((string)v)?.precoLoja>0))yield break;
       var salvar=a.ChamarRpc("avatar_salvar",new JObject{["ficha"]=ficha},false);
       while(!salvar.IsCompleted)yield return null;
       if(salvar.IsFaulted){log.AppendLine("erro salvar "+(salvar.Exception.GetBaseException() is ErroOnline er?er.Tipo.ToString():"rpc"));yield break;}
       var aa=Cliente("A").ChamarRpc("conta_estado",new JObject(),false);
       var bb=b.ChamarRpc("conta_estado",new JObject(),false);
       while(!aa.IsCompleted||!bb.IsCompleted)yield return null;
       log.AppendLine($"persistiu={Ficha(aa.Result)==ficha} outraVazia={Ficha(bb.Result)==""}");
     }
   } finally{
     System.IO.File.WriteAllText("../tools/pedidos_2026-12-12b/t3_lobby/cq/persistencia_"+System.DateTime.Now.ToString("yyyyMMdd_HHmmss")+".txt",log.ToString());
     Object.Destroy(l.gameObject);
   }
 }
}
