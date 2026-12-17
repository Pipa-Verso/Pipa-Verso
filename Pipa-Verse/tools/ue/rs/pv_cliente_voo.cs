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
   var c=new ClienteServidor(new ConfigServidor{url="http://127.0.0.1:18367/"+id,serverKey="qa",tentativas=1},new TransporteUnity(),new ArmazenamentoNaMemoria());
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
   var tipo=typeof(Jogo).Assembly.GetType("PipaVerse.VooCidade");
   var vento=new Vento{rajadas=0};
   var pa=new Pipa(vento,Color.white);var pb=new Pipa(vento,Color.yellow);
   object va=null,vb=null;
   async Task<object> Abrir(ClienteServidor c){
      c.Sessao.userId=(string)(await c.ChamarRpc("grupo_estado",new JObject(),false))["eu"];
      var r=await c.ChamarRpc("sala_entrar",new JObject{["modo"]="casual",["pedidoId"]=System.Guid.NewGuid().ToString("N")},false);
      if((string)r["sala"]["protocoloVoo"]!="comandos-v1")throw new System.Exception("protocolo");
      return System.Activator.CreateInstance(tipo,new object[]{c,(string)r["sala"]["id"]});
   }
   async Task Passo(object v,Pipa p,int esperado,float dir=0,bool puxar=false,bool rec=false){
     var cmd=new ControlesPipa{steer=dir,puxoes=puxar?1:0,pull=rec};
     await Task.Delay(180);tipo.GetMethod("Passo",F).Invoke(v,new object[]{p,cmd,vento});
     for(int i=0;i<200&&(bool)tipo.GetField("ocupado",F).GetValue(v);i++)await Task.Delay(50);
     int tick=(int)tipo.GetField("tick",F).GetValue(v);
     var rem=(Pipa)tipo.GetField("remota",F).GetValue(v);
     log.AppendLine($"tick={tick} esperado={esperado} estado={p.state} replica={rem?.Linha.enabled} mm={Mathf.RoundToInt((float)typeof(Pipa).GetField("sobraComp",F).GetValue(p)*1000)}");
     if(tick!=esperado||rem==null)throw new System.Exception("tick");
   }
   try{
     va=await Abrir(a);vb=await Abrir(b);
     foreach(var p in new[]{pa,pb}){
       var mao=new Vector3(p==pa?773:777,1,36);
       p.Lancar(mao);p.lineLength=10;p.position=mao+new Vector3(0,6,8);
       var pts=(Vector3[])typeof(Pipa).GetField("linePts",F).GetValue(p);
       for(int i=0;i<pts.Length;i++)pts[i]=Vector3.Lerp(mao,p.position,(float)i/(pts.Length-1));
       p.Linha.SetPositions(pts);
     }
     await Passo(va,pa,1);await Passo(vb,pb,2);
     await Passo(vb,pb,3,-1,true);await Passo(va,pa,4);
     await Passo(vb,pb,5,-.75f,true);await Passo(vb,pb,6,-1,true,true);
     await Passo(vb,pb,7,-.75f,true);await Passo(va,pa,8);
     if(pa.Avoada&&pb.Active&&Mathf.Abs((float)typeof(Pipa).GetField("sobraComp",F).GetValue(pa)-3.333f)<.001f)log.AppendLine("OK corte e recorte aplicados em Pipa");else log.AppendLine("FALHA estado final");
     var cmd2=new ControlesPipa();
     await Task.Delay(200);
     tipo.GetMethod("Passo",F).Invoke(va,new object[]{pa,cmd2,vento});
     bool emCurso=(bool)tipo.GetField("ocupado",F).GetValue(va);
     pa.Lancar(new Vector3(773,1,36));
     for(int i=0;i<200&&(bool)tipo.GetField("ocupado",F).GetValue(va);i++)await Task.Delay(50);
     tipo.GetMethod("Passo",F).Invoke(va,new object[]{pa,cmd2,vento});
     log.AppendLine($"resposta pendente={emCurso} novoVoo={pa.state} antigoFechado={tipo.GetField("fechado",F).GetValue(va)}");
   }catch(System.Exception ex){log.AppendLine("FALHA "+ex.GetType().Name+" "+(ex is ErroOnline e?e.Tipo.ToString():ex.StackTrace?.Split('\n')[0]));}
   finally{
     if(va!=null)tipo.GetMethod("Limpar",F).Invoke(va,null);
     if(vb!=null)tipo.GetMethod("Limpar",F).Invoke(vb,null);
     pa.Destruir();pb.Destruir();
     System.IO.File.WriteAllText("../tools/pedidos_2026-12-12b/t3_lobby/cq/cliente_"+System.DateTime.Now.ToString("yyyyMMdd_HHmmss")+".txt",log.ToString());
   }
 }
}
