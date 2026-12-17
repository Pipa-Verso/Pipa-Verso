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
   var c=new ClienteServidor(new ConfigServidor{url="http://127.0.0.1:18366/"+id,serverKey="qa",tentativas=1},new TransporteUnity(),new ArmazenamentoNaMemoria());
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
     var queda=await a.ChamarRpc("conta_estado",new JObject(),false);
     var uid=(string)queda["equip"]["pipa"];
     var jogo=root.AddComponent<Jogo>();
     var e=new EstadoDemo();
     cache.SetValue(null,null);
     campo.SetValue(null,new ContaOnline(a));ModoJogo.Atual=ModoJogo.Tipo.Online;
     LojaServidor.Aplicar(e,queda);
     var tipo=typeof(Jogo);
     tipo.GetField("estado",F).SetValue(jogo,e);
     var linha=Equip.LinhaNoCarretel(e.equip,Equip.CarretelEquipado(e.equip));
     var antes=linha.metros;
     var p=new Pipa(new Vento(),Color.white){state=EstadoPipa.Voando,position=new Vector3(815,80,36),lineLength=40,linhaNaMaoAoCortar=true};
     tipo.GetField("pipa",F).SetValue(jogo,p);
     var mao=new Vector3(775,80,36);
     typeof(Pipa).GetField("anchor",F).SetValue(p,mao);
     var pts=(Vector3[])typeof(Pipa).GetField("linePts",F).GetValue(p);
     for(int i=0;i<pts.Length;i++)pts[i]=Vector3.Lerp(mao,p.position,(float)i/(pts.Length-1));
     p.Linha.enabled=true;p.Linha.SetPositions(pts);
     p.Cortar(.5f);
     tipo.GetMethod("CobrarPerdaDoCorte",F).Invoke(jogo,null);
     tipo.GetMethod("SincronizarQueda",F).Invoke(jogo,new object[]{uid,p.position,p.PerdaCorte});
     var t=p.TrechoMao;
     typeof(TrechoLinha).GetField("pontaChao",F).SetValue(t,mao+Vector3.right*t.Comprimento);
     p.Update(1f/60,mao-Vector3.right*2,new ControlesPipa());
     log.AppendLine($"antes={antes} perda={p.PerdaCorte} abandonada={!p.TemTrechoMao} compr={t.Comprimento}");
     for(int i=0;i<150&&LojaServidor.Ocupado;i++)await Task.Delay(100);
     log.AppendLine($"saldo={Equip.De(e.equip,linha.uid)?.metros} esperado={antes-32}");
     t.Destruir();p.Destruir();tipo.GetField("pipa",F).SetValue(jogo,null);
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
     System.IO.File.WriteAllText("../tools/pedidos_2026-12-12b/t3_lobby/cq/linha_"+System.DateTime.Now.ToString("yyyyMMdd_HHmmss")+".txt",log.ToString());
   }
 }
}
