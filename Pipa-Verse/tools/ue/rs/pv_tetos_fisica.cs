using UnityEngine;
using UnityEngine.SceneManagement;
using System.IO;
using System.Text.RegularExpressions;
using System.Globalization;
public static class Script {
 public static string Run(){
   if(!Application.isPlaying || SceneManager.GetActiveScene().name!="ReeloCity" || SceneManager.GetSceneByName("Quarto").isLoaded ||
      !PipaVerse.Demo.EstadoDemo.SemGravarTeste || !PipaVerse.Demo.EstadoDemo.SemGravar)return "ABORT";
   var dir=Path.GetFullPath("../tools/pedidos_2026-12-12b/t2_teto/");
   var s=new System.Text.StringBuilder();
   var j=Object.FindFirstObjectByType<PipaVerse.Jogador>();
   Physics.SyncTransforms();
   int n=0,ok=0;
   foreach(Match m in Regex.Matches(File.ReadAllText(dir+"ACEITE.md"),@"\| (G\d+) \| `([\d.-]+);([\d.-]+);([\d.-]+)`")){
     float V(int i)=>float.Parse(m.Groups[i].Value,CultureInfo.InvariantCulture);
     string id=m.Groups[1].Value;
     var p=new Vector3(V(2),V(3),V(4));
     n++;
     if(Physics.Raycast(p,Vector3.down,out var h,1f,~0,QueryTriggerInteraction.Ignore)){
       s.AppendLine($"{id} {h.collider.name} dy={h.point.y-p.y+0.3f:F4}");
       if(h.collider.name.Contains(id+"_Laje") && Mathf.Abs(h.point.y-p.y+0.3f)<=0.01f)ok++;
       if(id=="G75")foreach(var x in Physics.RaycastAll(p,Vector3.down,1f,~0,QueryTriggerInteraction.Ignore))
         s.AppendLine($"G75 camada {x.collider.name} y={x.point.y:F4}");
     }else s.AppendLine(id+" sem colisao ativa");
   }
   s.AppendLine($"centros={ok}/{n}");
   var a=new Vector3(67.5f,6.08f,48.5f); var b=new Vector3(72.8f,6.08f,53.8f);
   int bons=0; float erro=0;
   for(int i=0;i<=75;i++){
     var p=Vector3.Lerp(a,b,i/75f);
     if(Physics.Raycast(p,Vector3.down,out var h,1f,~0,QueryTriggerInteraction.Ignore)){
       erro=Mathf.Max(erro,Mathf.Abs(h.point.y-5.78f));
       if(h.collider.name.Contains("G123_Laje") && Mathf.Abs(h.point.y-5.78f)<=0.01f)bons++;
       else s.AppendLine($"{i}: {h.collider.name} y={h.point.y}");
     }
   }
   s.AppendLine($"G123 diagonal={bons}/76 erroMax={erro} cc={j!=null && j.cc!=null && j.cc.enabled}");
   if(bons==76 && j!=null && j.cc!=null && j.cc.enabled){
     var origem=j.transform.position;
     try{
       j.Teleportar(a); Physics.SyncTransforms();
       j.cc.Move(Vector3.down*0.5f);
       float y0=j.transform.position.y, variacao=0; int chao=0;
       for(int i=0;i<75;i++){
         var flags=j.cc.Move((b-a)/75f+Vector3.down*0.03f);
         if((flags & CollisionFlags.Below)!=0)chao++;
         variacao=Mathf.Max(variacao,Mathf.Abs(j.transform.position.y-y0));
       }
       s.AppendLine($"CharacterController.Move inicioY={y0} fim={j.transform.position:F4} variacaoY={variacao} apoio={chao}/75");
     }finally{ j.Teleportar(origem); Physics.SyncTransforms(); }
   }
   File.WriteAllText(dir+"evidencias_codex/runtime/diagonal_"+System.DateTime.Now.ToString("yyyyMMdd_HHmmss")+".txt",s.ToString());
   return s.ToString();
 }
}
