using UnityEngine; using System.Reflection;
public static class Script { public static string Run(){ var F=BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public; var j=Object.FindFirstObjectByType<PipaVerse.Jogo>(); var t=typeof(PipaVerse.Jogo);
 var jog=(PipaVerse.Jogador)t.GetField("jogador",F).GetValue(j); var p=new Vector3(37f,60f,8f); if(Physics.Raycast(p,Vector3.down,out var h,100f)) p=h.point+Vector3.up*0.1f; jog.Teleportar(p);
 return "campinho "+p+" chao="+(h.collider?h.collider.name:"?"); } }
