using UnityEngine; using System.Reflection;
public static class Script { public static string Run(){ var F=BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public; var j=Object.FindFirstObjectByType<PipaVerse.Jogo>(); var t=typeof(PipaVerse.Jogo);
 var p=(PipaVerse.Pipa)t.GetField("pipa",F).GetValue(j); p.Pegar(); t.GetField("empinando",F).SetValue(j,false); return "pipa="+p.state; } }
