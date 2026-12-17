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
   var c=new ClienteServidor(new ConfigServidor{url="http://127.0.0.1:18362/"+id,serverKey="qa",tentativas=1},new TransporteUnity(),new ArmazenamentoNaMemoria());
   typeof(ClienteServidor).GetProperty("Sessao").SetValue(c,new SessaoOnline{userId=id,token="qa",expira=4102444800,refreshExpira=4102444800});
   return c;
 }
 public static string Run(){
   var j=Object.FindFirstObjectByType<Jogo>();
   if(!Application.isPlaying||j==null||j.gameObject.scene.name!="ReeloCity"||!EstadoDemo.SemGravarTeste||!EstadoDemo.SemGravar||ModoJogo.Online||GrupoOnline.SalaAtual!=null||typeof(Jogo).GetField("tela",F).GetValue(j).ToString()!="Menu")return "ABORT";
   Medir();return "iniciado";
 }
 static async void Medir(){
   var log=new System.Text.StringBuilder("B observa A\n");
   var campo=typeof(OnlineJogo).GetField("conta",BindingFlags.Static|BindingFlags.NonPublic);
   var velha=campo.GetValue(null);
   var tipo=typeof(Jogo).Assembly.GetType("PipaVerse.GrupoCidade");
   object grupo=null;
   var a=Cliente("B");var b=Cliente("A");
   var fim=Application.exitCancellationToken;
   try{
     var ga=await a.ChamarRpc("grupo_estado",new JObject(),false);
     var gb=await b.ChamarRpc("grupo_estado",new JObject(),false);
     a.Sessao.userId=(string)ga["eu"];b.Sessao.userId=(string)gb["eu"];
     log.AppendLine($"contas distintas={a.Sessao.userId!=b.Sessao.userId} membros={((JArray)ga["membros"]).Count}");
     campo.SetValue(null,new ContaOnline(a));ModoJogo.Atual=ModoJogo.Tipo.Online;
     var ra=await GrupoOnline.EntrarSala("casual",null,System.Guid.NewGuid().ToString("N"));
     var rb=await b.ChamarRpc("sala_entrar",new JObject{["modo"]="casual",["pedidoId"]=System.Guid.NewGuid().ToString("N")},false);
     if(!ra.Ok|| (string)ra.dados["cidade"]!="qa-contrato"|| (string)rb["cidade"]!="qa-contrato")throw new System.Exception("reserva");
     var sala=(JObject)ra.dados["sala"];
     bool igual=(string)sala["id"]==(string)rb["sala"]["id"];
     if(!igual||!GrupoOnline.ConfirmarSala(sala,"casual",a.Sessao.userId))throw new System.Exception("sala");
     log.AppendLine($"mesma sala={igual}");
     var cb=await b.ChamarRpc("cidade_entrar",new JObject{["salaId"]=sala["id"]},false);
     if((int)cb["conectados"]!=2 || (string)cb["cidade"]!=(string)ra.dados["cidade"])throw new System.Exception("bilhete");
     log.AppendLine("cidade confirmada pelo GrupoOnline, dois conectados");
     grupo=System.Activator.CreateInstance(tipo,new object[]{sala});
     int anterior=0;
     for(int k=0;k<2;k++){
       string ficha=MontadorAvatar.FichaPadrao(k==0);
       await b.ChamarRpc("avatar_salvar",new JObject{["ficha"]=ficha},false);
       Vector3 pos=new Vector3(775+k,1,36);
       bool ok=false;
       for(int i=0;i<16&&!ok;i++){
         await b.ChamarRpc("lobby_presenca",new JObject{["onde"]="mundo",["salaId"]=sala["id"],["posicao"]=new JArray(pos.x,pos.y,pos.z,45)},false);
         tipo.GetMethod("Passo",F).Invoke(grupo,new object[]{new Vector3(776,1,36),0f});
         await Task.Delay(350,fim);
         var go=GameObject.Find("ColegaDaSala");
         if(go==null||go.GetInstanceID()==anterior)continue;
         var av=go.GetComponent<AvatarJogador>();
         if(av==null||av.Raiz==null)continue;
         int meshes=av.Raiz.GetComponentsInChildren<SkinnedMeshRenderer>().Length;
         float erro=Vector3.Distance(pos,go.transform.position);
         ok=meshes>0&&erro<0.01f;
         if(ok){log.AppendLine($"visual={k} renderizadores={meshes} erroPos={erro} mudou={k>0&&anterior!=go.GetInstanceID()}");anterior=go.GetInstanceID();}
       }
       if(!ok)throw new System.Exception("avatar");
     }
     await b.ChamarRpc("sala_sair",new JObject(),false);
     for(int i=0;i<4;i++){tipo.GetMethod("Passo",F).Invoke(grupo,new object[]{new Vector3(776,1,36),0f});await Task.Delay(350,fim);}
     log.AppendLine($"saiu={GameObject.Find("ColegaDaSala")==null}");
   }catch(System.Exception ex){log.AppendLine("FALHA "+ex.GetType().Name+" "+(ex is ErroOnline e?e.Tipo.ToString():ex.StackTrace?.Split('\n')[0]));}
   finally{
     if(grupo!=null)tipo.GetMethod("Limpar",F).Invoke(grupo,null);
     await GrupoOnline.VoltarAoLobby();campo.SetValue(null,velha);ModoJogo.Atual=ModoJogo.Tipo.Historia;
     System.IO.File.WriteAllText(System.IO.Path.GetFullPath("../tools/pedidos_2026-12-12b/t3_lobby/cq/dupla_"+System.DateTime.Now.ToString("yyyyMMdd_HHmmss")+".txt"),log.ToString());
   }
 }
}
