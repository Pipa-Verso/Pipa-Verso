using UnityEngine;
using PipaVerse;
using PipaVerse.Demo;
using PipaVerse.Lobby;
using PipaVerse.Online;
using Newtonsoft.Json.Linq;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
public static class Script {
 class Local:ITransporteHttp {
    public int presenca,saida,inesperado;
    public Task<RespostaHttp> Enviar(PedidoHttp p,CancellationToken ct){
      if(p.url.Contains("/lobby_presenca?") && (string)JObject.Parse(p.corpo)["onde"]=="mundo")presenca++;
      else if(p.url.Contains("/sala_sair?"))saida++;
      else inesperado++;
      return Task.FromResult(new RespostaHttp{status=200,corpo="{}"});
    }
 }
 public static string Run(){
   if(!Application.isPlaying||!EstadoDemo.SemGravarTeste||!EstadoDemo.SemGravar||ModoJogo.Online||GrupoOnline.SalaAtual!=null||Object.FindFirstObjectByType<LobbyOnline>()!=null)return "ABORT";
   Medir();return "iniciado"; }
 static async void Medir(){
   var campo=typeof(OnlineJogo).GetField("conta",BindingFlags.Static|BindingFlags.NonPublic);
   var old=campo.GetValue(null);
   var h=new Local();
   var c=new ClienteServidor(new ConfigServidor{url="https://local.invalid",serverKey="fixture"},h,new ArmazenamentoNaMemoria());
   var s=new SessaoOnline{userId="QA",token="fixture",expira=4102444800,refreshExpira=4102444800};
   typeof(ClienteServidor).GetProperty("Sessao").SetValue(c,s);
   var l=LobbyOnline.Criar();
   try{
     campo.SetValue(null,new ContaOnline(c));
     ModoJogo.Atual=ModoJogo.Tipo.Online;
     var m=typeof(LobbyOnline).GetMethod("IdEntrada",BindingFlags.Instance|BindingFlags.NonPublic);
     string Id(string modo,string codigo)=>(string)m.Invoke(l,new object[]{modo,codigo});
     var a=Id("casual",null);
     bool igual=a==Id("casual",null);
     var b=Id("privada","PV1000");
     bool troca=a!=b && b!=Id("privada","PV1001");
     var sala=new JObject{["id"]="publica:01",["modo"]="casual"};
     bool invalida=!GrupoOnline.ConfirmarSala(null,"casual","QA")&&!GrupoOnline.ConfirmarSala(sala,"treino","QA")&&!GrupoOnline.ConfirmarSala(sala,"casual","outra");
     bool aceita=GrupoOnline.ConfirmarSala(sala,"casual","QA");
     await Task.Delay(31500,Application.exitCancellationToken);
     var fim=GrupoOnline.VoltarAoLobby();
     var fim2=GrupoOnline.VoltarAoLobby();
     var res=$"transporte em memoria, assembly={typeof(Pipa).Module.ModuleVersionId} repeticao={igual} troca={troca} rejeicoes={invalida} valida={aceita} presenca={h.presenca} saida={h.saida} extra={h.inesperado} limpa={GrupoOnline.SalaAtual==null}";
     System.IO.File.WriteAllText(System.IO.Path.GetFullPath("../tools/pedidos_2026-12-12b/t3_lobby/cq/renovacao_"+System.DateTime.Now.ToString("yyyyMMdd_HHmmss")+".txt"),res);
     Debug.Log(res);
   }finally{
      GrupoOnline.VoltarAoLobby();
      campo.SetValue(null,old);
      ModoJogo.Atual=ModoJogo.Tipo.Historia;
      Object.Destroy(l.gameObject);
   }
 }
}

