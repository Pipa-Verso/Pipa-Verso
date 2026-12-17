using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine;
using PipaVerse;
using PipaVerse.Demo;
using UnityEngine.SceneManagement;
using System.Reflection;
using System.Collections;
public static class Script{
 const BindingFlags F=BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public;
 static T C<T>(object o,string n)=>(T)o.GetType().GetField(n,F).GetValue(o);
 static bool Seguro(Jogo j)=>Application.isPlaying && j!=null && SceneManager.GetActiveScene().name=="ReeloCity" && !SceneManager.GetSceneByName("Quarto").isLoaded && !(bool)typeof(Jogo).GetProperty("NoQuarto",F).GetValue(j) && EstadoDemo.SemGravar && EstadoDemo.SemGravarTeste && ModoJogo.Historia;
 public static string Run(){
   var j=Object.FindFirstObjectByType<Jogo>();
   if(!Seguro(j))return "ABORT";
   var p=C<Pipa>(j,"pipa");var jog=C<Jogador>(j,"jogador");var mi=C<object>(j,"missao");
   if(Vector3.Distance(jog.Posicao,(Vector3)mi.GetType().GetField("PRACA_VENTO",BindingFlags.Static|BindingFlags.NonPublic).GetValue(null))>50||!jog.grounded||p.Active||Keyboard.current==null||C<object>(j,"tela").ToString()!="Jogo")return "condicoes ausentes";
   var dir=System.IO.Path.GetFullPath("../tools/pedidos_2026-12-12b/t1_linha_fatear/praca_"+System.DateTime.Now.ToString("HHmmss"));
   System.IO.Directory.CreateDirectory(dir);
   j.StartCoroutine(Medir(j,jog,p,dir));
   return dir;
 }
 static IEnumerator Medir(Jogo j,Jogador jog,Pipa p,string dir){
   int quadro=0;
   void Gravar(){
     var img=ScreenCapture.CaptureScreenshotAsTexture();
     try{System.IO.File.WriteAllBytes(dir+"/q"+(quadro++).ToString("D4")+".jpg",img.EncodeToJPG(90));}finally{Object.Destroy(img);}
   }
   var kb=Keyboard.current;var log=new System.Text.StringBuilder();
   log.AppendLine($"ReeloCity {jog.Posicao} assembly={typeof(Pipa).Module.ModuleVersionId}");
   var t=Time.realtimeSinceStartup;int eng=0,aum=0,cruz=0,n=0;float inicio=0,ant=999,menor=999;
   bool espaco=false,meio=false,rec=false;
   var cb=C<CombateLinha>(C<object>(j,"missao"),"combate");var rev=typeof(Jogo).GetField("revisaoFotos",F);var prevRev=rev.GetValue(j);rev.SetValue(j,true);
   var estado=C<EstadoDemo>(j,"estado");var original=estado.equip;
   try{
     var fixture=new EstadoDemo();Equip.Inicial(fixture.equip);estado.equip=fixture.equip;
     typeof(Jogo).GetMethod("AplicarEquipamento",F).Invoke(j,null);
     if(!Equip.PodeEmpinar(estado.equip,out string motivo)){log.AppendLine(motivo);yield break;}
     InputSystem.QueueStateEvent(kb,new KeyboardState(Key.F));yield return null;
     InputSystem.QueueStateEvent(kb,new KeyboardState());yield return null;
     log.AppendLine($"F {p.state} max={p.maxLine} mao={jog.PosicaoMao()}");
     if(!p.Active||!Seguro(j))yield break;
     Jogo.SoltarTeste=false;float iniciou=Time.time;
     for(int w=0;w<28&&p.Active&&!cb.Cruzada(p);w++)yield return null;
     if(!Seguro(j)||!p.Active)yield break;
     var lista=C<IList>(C<object>(j,"missao"),"praca_");
     Pipa alvo=null;Vector3 vetor=Vector3.zero;float melhor=999;
     var mao=jog.PosicaoMao();
     var wind=C<Vento>(p,"windField").DirecaoBase();
     foreach(var e in lista){
       var k=C<Pipa>(e,"kite");
       if(k==null||k.state!=EstadoPipa.Voando||k.EngateEm!=null||cb.Cruzada(k)||!k.canCutLines||C<bool>(e,"parada")||C<int>(e,"grupo")!=0)continue;
       for(int i=6;i<=25;i++){
          var q=k.PontoNaLinha(i/32f,out var tg)-mao;
          float dist=q.magnitude;
          if(dist<6||dist>21||q.y<4||Vector3.Cross(q.normalized,tg).magnitude<0.45f)continue;
          var vec=q.normalized*25;
          float custo=Mathf.Abs(dist-14)+10*(1-Vector3.Dot(wind,vec.normalized));
          if(custo>=melhor||Physics.Raycast(mao,vec.normalized,25,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))continue;
          alvo=k;vetor=vec;melhor=custo;
       }
     }
     if(alvo==null){log.AppendLine("sem par livre");yield break;}
     log.AppendLine($"origem={mao} NPC={alvo.position} alvo={mao+vetor} NPCmao={alvo.Ancora}");
     p.position=mao+vetor;p.lineLength=25;p.velocity=Vector3.zero;
     int som=PipaVerse.Audio.SomLinhaCortando.Toques;
     int inicioCortes=cb.Cortes,saidas=cb.SaidasSemCorte;
     float menorDist=999;
     int conjunto=0;
     while(Seguro(j)&&Time.realtimeSinceStartup-t<28f&&quadro<220){
       yield return new WaitForEndOfFrame();
       Gravar();
       string foto=null;
              if(!espaco&&(cb.Cruzada(p)||Time.time-iniciou>3||p.state!=EstadoPipa.Voando)){
         Jogo.SoltarTeste=null;inicio=p.lineLength;foto="inicio";espaco=true;
         InputSystem.QueueStateEvent(kb,new KeyboardState(Key.Space));
       }
       if(p.EngateEm!=null)eng++;
       if(cb.Cruzada(p)){cruz++;if(cb.Cruzada(alvo))conjunto++;menorDist=Mathf.Min(menorDist,Vector3.Distance(p.position,alvo.position));}
       if(p.state==EstadoPipa.Recolhendo){
         rec=true;
         if(p.lineLength>ant+0.001f)aum++;
         ant=p.lineLength;
         if(!meio&&ant<=inicio*0.6f){foto="meio";meio=true;}
         var pe=jog.Posicao;
         for(int i=1;i<33;i++){
           var v=p.Linha.GetPosition(i);
           if(Vector3.Distance(v,p.Linha.GetPosition(0))<=1)continue;
           menor=Mathf.Min(menor,Vector3.Distance(v,pe+Vector3.up*Mathf.Clamp(v.y-pe.y,0.62f,1.13f))-0.62f);
         }
       }
       if(!p.Active)foto="fim";
       if(foto!=null){
         var hud=C<object>(j,"hud");var painel=C<RectTransform>(hud,"start");bool ativo=painel.gameObject.activeSelf;
         painel.gameObject.SetActive(false);
         var img=ScreenCapture.CaptureScreenshotAsTexture();
         try{System.IO.File.WriteAllBytes(dir+"/"+foto+".png",img.EncodeToPNG());}finally{Object.Destroy(img);painel.gameObject.SetActive(ativo);}
       }
       log.AppendLine($"{n++} {p.state} L={p.lineLength:F3} t={p.tension:F2} h={p.AlturaAcimaDaMao():F2} eng={eng} cruz={cruz} {foto}");
       if(!p.Active){
         if(p.TemTrechoMao){
           InputSystem.QueueStateEvent(kb,new KeyboardState(Key.Space));
           int frames=0;float prev=p.TrechoMao.Comprimento;
           while(Seguro(j)&&p.TemTrechoMao&&frames++<150){
             yield return new WaitForEndOfFrame();
             Gravar();
             if(p.TemTrechoMao){if(p.TrechoMao.Comprimento>prev+0.001f)aum++;prev=p.TrechoMao.Comprimento;}
           }
           log.AppendLine($"apos corte frames={frames} fim={!p.TemTrechoMao}");
         }
         break;
       }
     }
     log.AppendLine($"par={conjunto} dist={menorDist} alvo={alvo.state} cortesGlobais={cb.Cortes-inicioCortes} sonsGlobais={PipaVerse.Audio.SomLinhaCortando.Toques-som} saidas={cb.SaidasSemCorte-saidas}");
   }finally{
     estado.equip=original;rev.SetValue(j,prevRev);
     Jogo.SoltarTeste=null;InputSystem.QueueStateEvent(kb,new KeyboardState());
     log.AppendLine($"fim={p.state} recolheu={rec} aumentos={aum} engates={eng} cruz={cruz} menor={menor}");
     System.IO.File.WriteAllText(dir+"/estado.txt",log.ToString());
   }
 }
}


