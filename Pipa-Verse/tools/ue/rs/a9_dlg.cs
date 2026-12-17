using UnityEngine; using System.Reflection;
public static class Script { public static string Run(){ var j=Object.FindFirstObjectByType<PipaVerse.Jogo>(); var F=BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public;
 var d=(PipaVerse.Demo.Dialogo)typeof(PipaVerse.Jogo).GetField("dialogo",F).GetValue(j); string txt=""+typeof(PipaVerse.Demo.Dialogo).GetField("textoCompleto",F).GetValue(d); int n=0; while(d.Ativo && n<30){ d.TesteAvancar(); n++; } return "texto=["+txt+"] avancou "+n+" ativo="+d.Ativo+" fila="+typeof(PipaVerse.Demo.Dialogo).GetField("fila",F)?.GetValue(d); } }
