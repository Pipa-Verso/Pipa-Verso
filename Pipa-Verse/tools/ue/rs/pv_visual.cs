using UnityEngine;
using UnityEngine.SceneManagement;
using PipaVerse;
using System.Reflection;
using System.Collections.Generic;
public static class Script {
 const BindingFlags F=BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance;
 static T Campo<T>(object p,string n)=>(T)p.GetType().GetField(n,F).GetValue(p);
 static readonly List<Pipa> criadas=new List<Pipa>();
 static Pipa Criar(string nome,Vector3 centro,Vector3 raio){
   var p=new Pipa(new Vento{rajadas=0},Color.white);
   criadas.Add(p);
   p.state=EstadoPipa.Voando; p.position=centro+raio; p.owner=nome; p.leve=true;
   p.canCutLines=p.canBeCut=true; p.requiresActivePull=false; p.slack=false; p.taut=1;
   p.nivelLinha=1; p.lineLength=2*raio.magnitude;
   typeof(Pipa).GetField("anchor",F).SetValue(p,centro-raio);
   var pts=Campo<Vector3[]>(p,"linePts");
   for(int i=0;i<pts.Length;i++) pts[i]=centro+raio*(2f*i/(pts.Length-1)-1);
   p.Linha.enabled=true; p.Linha.SetPositions(pts);
   return p;
 }
 static void Limpar(){
   foreach(var p in criadas){
     p.TrechoMao?.Destruir();
     foreach(var t in Campo<List<TrechoLinha>>(p,"largados")) t.Destruir();
     p.Destruir();
   }
   criadas.Clear();
 }
 public static string Run(){
   var j=Object.FindFirstObjectByType<Jogo>();
   if(!Application.isPlaying || SceneManager.GetActiveScene().name!="ReeloCity" || SceneManager.GetSceneByName("Quarto").isLoaded ||
      j==null || (bool)typeof(Jogo).GetProperty("NoQuarto",F).GetValue(j) ||
      !PipaVerse.Demo.EstadoDemo.SemGravarTeste || !PipaVerse.Demo.EstadoDemo.SemGravar) return "ABORT";
   j.StartCoroutine(Medir());
   return "iniciado";
 }
 static System.Collections.IEnumerator Medir(){
   var log=new System.Text.StringBuilder();
   log.AppendLine("Play ReeloCity, pares controlados, assembly "+typeof(Pipa).Module.ModuleVersionId);
   var centro=new Vector3(0,40,0);
   var r=new Vector3(20,15,0);
   const float dt=1f/60;
   var cam=Camera.main; var tr=cam.transform; var origem=tr.position;var rot=tr.rotation;
   var dir=System.IO.Path.GetFullPath("../tools/pedidos_2026-12-12b/t1_linha_fatear/fotos_"+System.DateTime.Now.ToString("HHmmss"));
   System.IO.Directory.CreateDirectory(dir);
   var menu=Object.FindFirstObjectByType<PipaVerse.Demo.MenuInicial>();
   var raiz=menu==null?null:Campo<RectTransform>(menu,"raiz");
   bool aberto=raiz!=null&&raiz.gameObject.activeSelf;
   var mao=centro-Vector3.up*10;
   var ctrl=new ControlesPipa();
   try{
     if(aberto)raiz.gameObject.SetActive(false);
     foreach(bool reel in new[]{false,true}){
       var a=Criar("PV",centro,r);a.leve=false;a.voo=AjustesPipaJogador.Atual;a.Lancar(mao);
       a.position=mao+Campo<Vento>(a,"windField").DirecaoBase()*20+Vector3.up*15;
       a.lineLength=25; a.linhaNaMaoAoCortar=true;
       for(int n=0;n<90;n++)a.Update(dt,mao,ctrl,mao-Vector3.up*1.4f);
       a.Apresentar(1,mao-Vector3.up*1.4f,mao);
       var meio=a.Linha.GetPosition(16);var eixo=Campo<Vector3>(a,"side");
       var b=Criar("PV2",meio,eixo*10+Vector3.up*7);
       typeof(Pipa).GetMethod("SetVisible",F).Invoke(b,new object[]{true});
       Campo<Transform>(b,"kiteMesh").position=b.position;
       Campo<Rabiola>(b,"rabiola").Reset(b.position);
       var combate=new CombateLinha{ajustes=AjustesCorteLinha.Carregar()};
       var par=new[]{a,b};
       combate.Update(dt,par);
       if(reel)a.Recolher();
       var olho=mao+Vector3.forward*12+Vector3.right*8;
       for(int k=0;k<=(reel?119:31);k++){
         if(k==1&&!reel)a.Cortar(0.5f);
         if(k>0&&(reel||k>1)){
           a.Update(dt,mao,ctrl,mao-Vector3.up*1.4f);
           a.Apresentar(1,mao-Vector3.up*1.4f,mao);
           if(reel)combate.Update(dt,par);
         }
         if(reel?k!=0&&k!=60&&k!=119:k!=0&&k!=1&&k!=16&&k!=31)continue;
         for(int q=0;q<3;q++){
           yield return null;
           if(SceneManager.GetActiveScene().name!="ReeloCity"||SceneManager.GetSceneByName("Quarto").isLoaded||!PipaVerse.Demo.EstadoDemo.SemGravarTeste)yield break;
           tr.SetPositionAndRotation(olho,Quaternion.LookRotation(meio-olho));
           yield return new WaitForEndOfFrame();
         }
         var img=ScreenCapture.CaptureScreenshotAsTexture();
         string nome=(reel?"recolher":"corte")+k;
         try{System.IO.File.WriteAllBytes(dir+"/"+nome+".png",img.EncodeToPNG());}finally{Object.Destroy(img);}
         log.AppendLine($"{nome} {a.state} comprimento={a.lineLength} engate={a.EngateEm!=null} cortes={combate.Cortes}");
       }
       Limpar();
     }
   }finally{Limpar();tr.SetPositionAndRotation(origem,rot);if(aberto&&raiz!=null)raiz.gameObject.SetActive(true);}
   System.IO.File.WriteAllText(dir+"/estado.txt",log.ToString());
 }
}
