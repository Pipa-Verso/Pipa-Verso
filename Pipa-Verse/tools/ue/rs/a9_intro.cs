using UnityEngine; using System.Reflection;
public static class Script { public static string Run(){ var j=Object.FindFirstObjectByType<PipaVerse.Jogo>(); var F=BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public;
 var e=(PipaVerse.Demo.EstadoDemo)typeof(PipaVerse.Jogo).GetField("estado",F).GetValue(j); e.introConcluida=true; return "intro=true (memória) SemGravar="+PipaVerse.Demo.EstadoDemo.SemGravar; } }
