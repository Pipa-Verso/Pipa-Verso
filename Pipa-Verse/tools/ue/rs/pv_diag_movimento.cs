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
   var ctrl=new ControlesPipa();
   try {
    foreach(int hz in new[]{30,60}) foreach(float w in new[]{4f,8f})foreach(float f in new[]{0.25f,0.5f,0.75f}){
     float dt=1f/hz;
     var p=Criar("PV",centro,r); p.leve=false; p.linhaNaMaoAoCortar=true;
     Campo<Vento>(p,"windField").velocidade=w;
     p.Cortar(f);
     p.RecolhendoTrecho=true;
     var pts=Campo<Vector3[]>(p,"linePts");
     var old=(Vector3[])pts.Clone(); float ang=0,lat=0,jump=0,err=0;
     int n=0,reel=0,up=0;
     float vel=p.VelRecolher; string pico="";
     while((p.Avoada || p.TemTrechoMao) && n<hz*45){
       float len=p.TemTrechoMao?p.TrechoMao.Comprimento:0;
       n++;
       p.Update(dt,centro-r,ctrl,centro-r-Vector3.up*1.5f);
       if(len>0)reel=n;
       if(p.TemTrechoMao){
         if(p.TrechoMao.Comprimento>len)up++;
         err=Mathf.Max(err,Vector3.Distance(Campo<LineRenderer>(p.TrechoMao,"lr").GetPosition(0),centro-r));
       }
       if(p.Avoada && p.position.y>15){
         for(int i=1;i<pts.Length;i++){
           var d=pts[i]-old[i];
           if(n==1)jump=Mathf.Max(jump,d.magnitude);
           if(new Vector2(d.x,d.z).magnitude*hz>lat)pico=$"n={n} i={i} pos={p.position} v={p.velocity} de={old[i]} a={pts[i]} planos={Campo<int>(p,"sobraPlanos")}"; lat=Mathf.Max(lat,new Vector2(d.x,d.z).magnitude*hz);
           ang=Mathf.Max(ang,Vector3.Angle(pts[i]-pts[i-1],old[i]-old[i-1]));
         }
         pts.CopyTo(old,0);
       }
     }
     log.AppendLine($"{hz}Hz vento={w} f={f} t={n*dt:F3} estado={p.state} ang={ang:F2} lat={lat:F3} jump={jump:F4} mao={err:F4} vel={vel} reel={reel} aumentos={up} fim={!p.TemTrechoMao} {pico}");
     Limpar(); yield return null;
    }
    foreach(float a in new[]{30f,90f}){
      float dt=1f/60;
      var v=Criar("Dono",centro,r); v.leve=false;
      var s=Criar("Avoada",centro-r-Vector3.up*5,r);
      s.Cortar(0.5f); s.velocity=Vector3.down*2;
      var pos=s.position; s.ApararNoAr(v,0.5f);
      float salto=(s.position-pos).magnitude;
      s.Update(dt,centro,ctrl);
      log.AppendLine($"deslizamento={v.PontoNaLinha(Campo<float>(s,"emboladaFracao"),out _)-Campo<Vector3>(s,"pontoResgateAnterior")} f={Campo<float>(s,"emboladaFracao"):F7} limite={s.romperEnroscoAcel}"); bool preso=s.EmboladaEm==v;
      var pts=Campo<Vector3[]>(v,"linePts");
      for(int i=0;i<pts.Length;i++)pts[i]+=Vector3.forward*a*dt*dt;
      typeof(Pipa).GetField("puxaoT",F).SetValue(v,0f);
      pos=s.position;
      s.Update(dt,centro,ctrl);
      log.AppendLine($"a={a} preso={preso} salto={salto} peso={v.velocity.magnitude} puxando={v.Puxando} livre={s.Avoada} delta={(s.position-pos).magnitude}");
      Limpar();
    }
   }finally{Limpar();}
   System.IO.File.WriteAllText(System.IO.Path.GetFullPath("../tools/pedidos_2026-12-12b/t1_linha_fatear/diag_"+System.DateTime.Now.ToString("yyyyMMdd_HHmmss")+".txt"),log.ToString());
 }
}
