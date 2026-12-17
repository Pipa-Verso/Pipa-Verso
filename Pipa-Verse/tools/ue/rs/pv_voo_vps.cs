using UnityEngine;
using PipaVerse;
using PipaVerse.Online;
using PipaVerse.Demo;
using PipaVerse.Avatares;
using PipaVerse.AvatarProprio;
using System.Reflection;
using Newtonsoft.Json.Linq;
using System.Threading.Tasks;
public static class Script{
 const BindingFlags F=BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic;
 static ClienteServidor Cliente(string id){
   var c=new ClienteServidor(new ConfigServidor{url="http://127.0.0.1:18364/"+id,serverKey="qa",tentativas=1},new TransporteUnity(),new ArmazenamentoNaMemoria());
   typeof(ClienteServidor).GetProperty("Sessao").SetValue(c,new SessaoOnline{userId=id,token="qa",expira=4102444800,refreshExpira=4102444800});
   return c;
 }
 public static string Run(){
   var j=Object.FindFirstObjectByType<Jogo>();
   if(!Application.isPlaying||j==null||j.gameObject.scene.name!="ReeloCity"||!EstadoDemo.SemGravarTeste||!EstadoDemo.SemGravar||ModoJogo.Online||GrupoOnline.SalaAtual!=null||typeof(Jogo).GetField("tela",F).GetValue(j).ToString()!="Menu")return "ABORT";
   Medir();return "iniciado";
 }
 static async void Medir(){
   var log=new System.Text.StringBuilder();
   var a=Cliente("A");var b=Cliente("B");
   var t=new TransporteUnity();
   var fim=Application.exitCancellationToken;
   async Task<string> Entrar(ClienteServidor c){
     var r=await c.ChamarRpc("sala_entrar",new JObject{["modo"]="casual",["pedidoId"]=System.Guid.NewGuid().ToString("N")},false);
     var id=(string)r["sala"]["id"];
     if(id!="publica:01")throw new System.Exception("sala");
     var d=await c.ChamarRpc("cidade_entrar",new JObject{["salaId"]=id},false);
     return (string)d["bilhete"];
   }
   async Task<JObject> Passo(string ticket,int seq,float dir=0,bool puxar=false,bool rec=false){
     var p=new PedidoHttp{url="http://127.0.0.1:18365/passo",corpo=new JObject{["seq"]=seq,["direcao"]=dir,["puxar"]=puxar,["recolher"]=rec}.ToString()};
     p.cabecalhos["Authorization"]="Bearer "+ticket;
     p.cabecalhos["Content-Type"]="application/json";
     var r=await t.Enviar(p,fim);
     if(r.status!=200){log.AppendLine("http="+r.status);throw new System.Exception("passo");}
     var d=JObject.Parse(r.corpo);
     var pipas=(JArray)d["pipas"];
     Vector3 V(JToken v)=>new Vector3((float)v[0],(float)v[1],(float)v[2]);
     foreach(var k in pipas){
       if(Mathf.Abs(Vector3.Distance(V(k["mao"]),V(k["ponta"]))*1000-(int)k["linhaMm"])>1)throw new System.Exception("comprimento");
     }
     log.AppendLine($"tick={d["tick"]} A={pipas[0]["linhaMm"]} B={pipas[1]["linhaMm"]} cortes={d["cortes"]} recortes={d["recortes"]}");
     return d;
   }
   try{
     var ta=await Entrar(a);var tb=await Entrar(b);
     await Passo(ta,1);await Passo(tb,1);
     var corte=await Passo(tb,2,-1,true);
     var visto=await Passo(ta,1);
     if(!JToken.DeepEquals(corte,visto)||(int)corte["cortes"]!=1)throw new System.Exception("corte");
     await Passo(tb,3,-.75f,true);await Passo(tb,4,-1,true,true);
     var recorte=await Passo(tb,5,-.75f,true);
     var estado=await Passo(ta,1);
     if(!JToken.DeepEquals(recorte,estado)||(int)estado["recortes"]!=1||(int)estado["pipas"][0]["linhaMm"]!=3333)throw new System.Exception("recorte");
     log.AppendLine("OK dois clientes mesmo estado, comandos idempotentes");
   }catch(System.Exception ex){log.AppendLine("FALHA "+ex.GetType().Name+" "+(ex is ErroOnline e?e.Tipo.ToString():ex.StackTrace?.Split('\n')[0]));}
   finally{System.IO.File.WriteAllText("../tools/pedidos_2026-12-12b/t3_lobby/cq/voo_"+System.DateTime.Now.ToString("yyyyMMdd_HHmmss")+".txt",log.ToString());}
 }
}
