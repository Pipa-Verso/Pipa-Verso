using UnityEngine; using System.Reflection;
public static class Script { public static string Run(){ var j=Object.FindFirstObjectByType<PipaVerse.Jogo>(); var F=BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public; var t=typeof(PipaVerse.Jogo);
 var e=(PipaVerse.Demo.EstadoDemo)t.GetField("estado",F).GetValue(j); int n=e.itens.RemoveAll(x=>x=="dica_aprendida_pipa_recolher");
 var dc=t.GetField("dicasPipa",F)?.GetValue(j) ?? t.GetField("dicaControle",F).GetValue(j); var hs=dc.GetType().GetField("aprendidasSessao",F).GetValue(dc); hs.GetType().GetMethod("Remove").Invoke(hs,new object[]{"pipa_recolher"});
 return "removido="+n+" SemGravar="+PipaVerse.Demo.EstadoDemo.SemGravar; } }
