using UnityEngine; using System.Reflection;
public static class Script { public static string Run(){ var j=Object.FindFirstObjectByType<PipaVerse.Jogo>(); var F=BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public; var t=typeof(PipaVerse.Jogo);
 var e=(PipaVerse.Demo.EstadoDemo)t.GetField("estado",F).GetValue(j); int n=e.itens.RemoveAll(x=>x=="dica_aprendida_correr"); t.GetField("dicaCorrerAprendida",F).SetValue(j,false); t.GetField("dicaCorrerCorrendo",F).SetValue(j,0f);
 var dc=t.GetField("dicaControle",F).GetValue(j); var cnt=dc.GetType().GetField("vezes",F)??dc.GetType().GetField("contagem",F); string c=""; if(cnt!=null){ var v=cnt.GetValue(dc); v.GetType().GetMethod("Clear")?.Invoke(v,null); c=" zerou "+cnt.Name; }
 foreach(var nm in new[]{"aprendidasSessao","ultimaVez"}){ var fv=dc.GetType().GetField(nm,F)?.GetValue(dc); fv?.GetType().GetMethod("Clear")?.Invoke(fv,null); }
 return "removido="+n+c+" SemGravar="+PipaVerse.Demo.EstadoDemo.SemGravar; } }
