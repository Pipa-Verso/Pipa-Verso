using System.Reflection;
using System.Text;
using UnityEngine;
public static class Script {
 const BindingFlags F=BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public;
 static float Dist(Vector3 a,Vector3 b,Vector3 c,Vector3 d){PipaVerse.ObstaculosPipa.PontosMaisPerto(a,b,c,d,out var x,out var y,out _);return Vector3.Distance(x,y);}
 public static string Run(){
  var sb=new StringBuilder(); var jogo=Object.FindFirstObjectByType<PipaVerse.Jogo>(); var jog=Object.FindFirstObjectByType<PipaVerse.Jogador>(); if(jogo==null||jog==null||jogo.gameObject.scene.name!="ReeloCity")return "guard ReeloCity fail";
  var v=new PipaVerse.Vento{rajadas=0f}; var kite=new PipaVerse.Pipa(v,Color.white); System.Type t=typeof(PipaVerse.Pipa);
  try{
   t.GetField("state",F).SetValue(kite,PipaVerse.EstadoPipa.Voando);
   var feet=jog.Posicao; var hand=jog.PosicaoMao(); var handOut=hand-feet; handOut.y=0f; // hand rig real sem deslocamento de teste;
   t.GetField("jogadorPes",F).SetValue(kite,(Vector3?)feet); t.GetField("jogadorMao",F).SetValue(kite,(Vector3?)hand);
   var meth=t.GetMethod("AplicarFolgaDoCorpo",F,null,new[]{typeof(Vector3[]),typeof(Vector3[])},null);
   var axisA=feet+Vector3.up*.35f; var axisB=feet+Vector3.up*1.4f; var dirs=new[]{Vector3.forward,Vector3.back,Vector3.right,Vector3.left,(Vector3.forward+Vector3.right).normalized,(Vector3.forward+Vector3.left).normalized,(Vector3.back+Vector3.right).normalized,(Vector3.back+Vector3.left).normalized};
   sb.AppendLine($"feet={feet} hand={hand} handAxisDistance={Dist(axisA,axisB,hand,hand):F2}");
   foreach(var dir in dirs)foreach(float y in new[]{2f,12f,35f}){var end=feet+dir*30f+Vector3.up*y;var src=new Vector3[33];var dst=new Vector3[33];for(int i=0;i<33;i++)src[i]=Vector3.Lerp(hand,end,i/32f);meth.Invoke(kite,new object[]{src,dst});float min=999f,arc=0f,at=0f,closestArc=0f;for(int i=1;i<33;i++){float len=Vector3.Distance(dst[i-1],dst[i]);float skip=Mathf.Max(0f,1.01f-arc);if(skip<len){var a=Vector3.Lerp(dst[i-1],dst[i],skip/len);float dd=Dist(axisA,axisB,a,dst[i]);if(dd<min){min=dd;closestArc=arc+skip;}}arc+=len;}sb.AppendLine($"dir={dir} y={y:F0} axis={min:F2} clearance={min-.35f:F2} at={closestArc:F2}");}
   return sb.ToString();
  }catch(System.Exception e){return "ERROR "+e.GetType().Name+":"+e.Message;}finally{try{kite.Sumir();kite.Destruir();}catch{}var r=t.GetField("raiz",F).GetValue(kite) as GameObject;if(r!=null)Object.Destroy(r);}
 }
}


