// T1: põe o jogador no chão em (x;z) — raio de cima para baixo (ARG "x;z")
using UnityEngine; using System.Reflection;
public static class Script { public static string Run(){ var a="775;36".Split(';'); var ci=System.Globalization.CultureInfo.InvariantCulture; var p=new Vector3(float.Parse(a[0],ci),300f,float.Parse(a[1],ci));
 var j=Object.FindFirstObjectByType<PipaVerse.Jogo>(); var jog=(PipaVerse.Jogador)typeof(PipaVerse.Jogo).GetField("jogador",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(j);
 if(!Physics.Raycast(p,Vector3.down,out var h,400f,PipaVerse.Tri.MascaraCenario,QueryTriggerInteraction.Ignore)) return "sem chão em "+p; jog.Teleportar(h.point+Vector3.up*0.1f); return "jogador em "+(h.point+Vector3.up*0.1f)+" "+h.collider.name; } }
