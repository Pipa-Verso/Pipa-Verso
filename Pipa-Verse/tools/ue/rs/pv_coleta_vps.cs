using UnityEngine;
using PipaVerse;
using System.Collections;
using PipaVerse.Historia;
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
   var campo=typeof(OnlineJogo).GetField("conta",BindingFlags.Static|BindingFlags.NonPublic);
   var velha=campo.GetValue(null);
   var a=Cliente("A");
   var root=new GameObject("QA_Inativo");root.SetActive(false);
   var cache=typeof(EntradaOnline).GetProperty("UltimoEstado");
   var original=cache.GetValue(null);
   try{
     var g=await a.ChamarRpc("grupo_estado",new JObject(),false);
     a.Sessao.userId=(string)g["eu"];
     var queda=await a.ChamarRpc("equip_pipa_caiu",new JObject{["pedidoId"]=System.Guid.NewGuid().ToString("N"),["x"]=775,["y"]=1,["z"]=36},false);
     var uid=(string)queda["pipa"]["uid"];
     var jogo=root.AddComponent<Jogo>();
     var e=new EstadoDemo();
     cache.SetValue(null,null);
     campo.SetValue(null,new ContaOnline(a));ModoJogo.Atual=ModoJogo.Tipo.Online;
     LojaServidor.Aplicar(e,queda);
     var tipo=typeof(Jogo);
     tipo.GetField("estado",F).SetValue(jogo,e);
     var lista=(IList)tipo.GetField("caidas",F).GetValue(jogo);
     var tc=tipo.GetNestedType("PipaCaida",BindingFlags.NonPublic);
     var c=System.Activator.CreateInstance(tc);
     tc.GetField("uid",F).SetValue(c,uid);
     lista.Add(c);
     void Coletar()=>tipo.GetMethod("PegarCaida",F).Invoke(jogo,new object[]{c});
     Coletar();Coletar();
     log.AppendLine($"duploClique pendente={tc.GetField("coletando",F).GetValue(c)} marcadores={lista.Count} local={Equip.De(e.equip,uid)?.local}");
     for(int i=0;i<150&&LojaServidor.Ocupado;i++)await Task.Delay(100);
     var depois=await a.ChamarRpc("conta_estado",new JObject(),false);
     var itens=(JArray)depois["equip"]["itens"];
     int qtd=0;string destino="";
     foreach(var it in itens)if((string)it["uid"]==uid){qtd++;destino=(string)it["local"];}
     log.AppendLine($"fim marcadores={lista.Count} local={Equip.De(e.equip,uid)?.local} servidor={destino} quantidade={qtd}");
   }catch(System.Exception ex){log.AppendLine("FALHA "+ex.GetType().Name+" "+(ex is ErroOnline er?er.Tipo.ToString():ex.StackTrace?.Split('\n')[0]));}
   finally{
     cache.SetValue(null,original);campo.SetValue(null,velha);ModoJogo.Atual=ModoJogo.Tipo.Historia;
     Object.Destroy(root);
     System.IO.File.WriteAllText("../tools/pedidos_2026-12-12b/t3_lobby/cq/coleta_"+System.DateTime.Now.ToString("yyyyMMdd_HHmmss")+".txt",log.ToString());
   }
 }
}
