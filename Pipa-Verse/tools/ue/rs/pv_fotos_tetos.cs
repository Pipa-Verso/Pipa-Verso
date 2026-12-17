using UnityEngine;
using UnityEngine.SceneManagement;
using System.IO;
using System.Text.RegularExpressions;
using System.Globalization;
public static class Script {
 static bool Seguro()=>Application.isPlaying && SceneManager.GetActiveScene().name=="ReeloCity" && !SceneManager.GetSceneByName("Quarto").isLoaded && PipaVerse.Demo.EstadoDemo.SemGravarTeste && PipaVerse.Demo.EstadoDemo.SemGravar;
 public static string Run(){
   if(!Seguro()||Camera.main==null)return "ABORT";
   var dir=Path.GetFullPath("../tools/pedidos_2026-12-12b/t2_teto/");
   var fotos=dir+"evidencias_codex/runtime/fotos_"+System.DateTime.Now.ToString("HHmmss");
   Directory.CreateDirectory(fotos);
   Object.FindFirstObjectByType<PipaVerse.Jogo>().StartCoroutine(Fotos(fotos,File.ReadAllText(dir+"ACEITE.md")));
   return fotos;
 }
 static System.Collections.IEnumerator Fotos(string dir,string texto){
   var cam=Camera.main;
   var tr=cam.transform;
   var origem=tr.position; var rot=tr.rotation;
   var menu=Object.FindFirstObjectByType<PipaVerse.Demo.MenuInicial>();
   var raiz=menu==null?null:typeof(PipaVerse.Demo.MenuInicial).GetField("raiz",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).GetValue(menu) as RectTransform;
   bool aberto=raiz!=null && raiz.gameObject.activeSelf;
   try{
     if(aberto)raiz.gameObject.SetActive(false);
     foreach(Match m in Regex.Matches("| G123 | `72.6;6.08;50.85`\n"+texto,@"\| (G\d+) \| `([\d.-]+);([\d.-]+);([\d.-]+)`")){
       float V(int i)=>float.Parse(m.Groups[i].Value,CultureInfo.InvariantCulture);
       var alvo=new Vector3(V(2),V(3)-0.3f,V(4));
       for(int k=0;k<2;k++){
         var deslocamento=k==0?new Vector3(0,13,0.01f):new Vector3(3,7,11);
         for(int quadro=0;quadro<3;quadro++){
           yield return null;
           if(!Seguro()||cam==null) yield break;
           tr.SetPositionAndRotation(alvo+deslocamento,Quaternion.LookRotation(-deslocamento));
           yield return new WaitForEndOfFrame();
         }
         if(!Seguro())yield break;
         var img=ScreenCapture.CaptureScreenshotAsTexture();
         try { File.WriteAllBytes(dir+"/"+m.Groups[1].Value+"_"+k+".png",img.EncodeToPNG()); }
         finally{Object.Destroy(img);}
       }
     }
   }finally{if(tr!=null)tr.SetPositionAndRotation(origem,rot);if(aberto && raiz!=null)raiz.gameObject.SetActive(true);}
 }
}
