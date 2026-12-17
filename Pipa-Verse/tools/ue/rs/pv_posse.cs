using UnityEngine;
using PipaVerse.Lobby;
using PipaVerse.Demo;
using Newtonsoft.Json.Linq;
using System.Reflection;
using System.Linq;
public static class Script {
 const BindingFlags F=BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic;
 public static string Run(){
   if(!Application.isPlaying || UnityEngine.SceneManagement.SceneManager.GetActiveScene().name!="ReeloCity" ||
      !EstadoDemo.SemGravarTeste || !EstadoDemo.SemGravar || Object.FindFirstObjectByType<LobbyOnline>()!=null)return "ABORT";
   var l=LobbyOnline.Criar();
   var t=typeof(LobbyOnline);
   object Call(string nome,params object[] args)=>t.GetMethod(nome,F).Invoke(l,args);
   var log=new System.Text.StringBuilder();
   try{
     t.GetField("meuId",F).SetValue(l,"qa1");
     var e=new EstadoDemo{nome="QA",contaOnline="qa1",avatarGenies="local"};
     log.AppendLine($"origem vazia={Call("LocalDaConta",e,new EstadoDemo())} propria={Call("LocalDaConta",e,e)}");
     e.contaOnline="qa2";
     log.AppendLine($"outra conta={Call("LocalDaConta",e,e)}");
     var cat=PipaVerse.AvatarProprio.CatalogoAvatar.Instancia;
     var x1=cat.entradas.First(x=>x!=null&&x.precoLoja>0&&cat.entradas.Any(y=>y!=null&&y.noCatalogo&&y.precoLoja<=0&&y.categoria==x.categoria));
     var ficha=new JObject{["equippedAssetIds"]=new JArray(x1.id),["teste"]="inalterado"};
     foreach(bool comprou in new[]{false,true,false}){
       t.GetField("conta",F).SetValue(l,new JObject{["itens"]=comprou?new JArray(x1.id):new JArray()});
       Call("LerBag");
       object[] args={ficha.ToString(),0};
       var alterada=JObject.Parse((string)Call("TrocarPagasSemPosse",args));
       var pe=cat.Entrada((string)alterada["equippedAssetIds"][0]);
       bool ok=pe.categoria==x1.categoria&&(comprou?pe.id==x1.id:pe.precoLoja<=0)&&(string)alterada["teste"]=="inalterado";
       log.AppendLine($"comprou={comprou} trocadas={args[1]} ok={ok}");
     }
     JObject Grupo(long agora,bool pend,bool aceito){
       var membros=new JArray(new JObject{["id"]="qa1",["apelido"]="QA"});
       if(aceito)membros.Add(new JObject{["id"]="qa2",["apelido"]="QA2"});
       return new JObject{["agora"]=agora,["dono"]="qa1",["membros"]=membros,
         ["pendentes"]=pend?new JArray(new JObject{["id"]="qa2",["apelido"]="QA2",["vence"]=61000}):new JArray()};
     }
     foreach(var esperado in new[]{"Convite recusado","Convite vencido","Convite aceito"}){
       Call("AplicarGrupo",Grupo(1000,true,false));
       Call("ConviteEnviado","qa2","QA2","");
       Call("AplicarGrupo",Grupo(esperado=="Convite vencido"?61000:3000,false,esperado=="Convite aceito"));
       var janela=(RectTransform)t.GetField("janela",F).GetValue(l);
       var textos=janela.GetComponentsInChildren<UnityEngine.UI.Text>();
       log.AppendLine(esperado+" presente="+textos.Any(x=>x.text==esperado)+" antigo="+textos.Any(x=>x.text=="Convite enviado"));
     }
   } finally { Object.Destroy(l.gameObject); }
   System.IO.File.WriteAllText(System.IO.Path.GetFullPath("../tools/pedidos_2026-12-12b/t3_lobby/cq/posse_"+System.DateTime.Now.ToString("yyyyMMdd_HHmmss")+".txt"),log.ToString());
   return log.ToString();
 }
}


