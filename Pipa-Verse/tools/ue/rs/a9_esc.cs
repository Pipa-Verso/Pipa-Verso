using UnityEngine; using System.Reflection;
public static class Script { public static string Run(){ var F=BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public; var j=Object.FindFirstObjectByType<PipaVerse.Jogo>(); var t=typeof(PipaVerse.Jogo);
 var dc=(PipaVerse.UI.DicaControle)t.GetField("dicaControle",F).GetValue(j);
 return $"escolha={PipaVerse.Historia.EscolhaUI.AlgumaAtiva} dica={(dc!=null?dc.Atual:"-")} visivel={(dc!=null&&dc.Visivel)} dlg={((PipaVerse.Demo.Dialogo)t.GetField("dialogo",F).GetValue(j)).Ativo}"; } }
