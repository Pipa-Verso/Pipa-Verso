using UnityEngine; using System.Reflection;
public static class Script { public static string Run(){ var F=BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public; string s="";
 foreach(var d in Object.FindObjectsByType<PipaVerse.Demo.Dialogo>(FindObjectsInactive.Include,FindObjectsSortMode.None)){ var p=(RectTransform)typeof(PipaVerse.Demo.Dialogo).GetField("painel",F).GetValue(d);
  s+=$"[{d.gameObject.name} id={d.GetInstanceID()} mostrando={d.Ativo} perg={typeof(PipaVerse.Demo.Dialogo).GetField("perguntando",F).GetValue(d)} painel={(p!=null&&p.gameObject.activeInHierarchy)} txt={typeof(PipaVerse.Demo.Dialogo).GetField("textoCompleto",F).GetValue(d)}] "; }
 var j=Object.FindFirstObjectByType<PipaVerse.Jogo>(); s+=" jogo.dialogo="+((Object)typeof(PipaVerse.Jogo).GetField("dialogo",F).GetValue(j)).GetInstanceID(); return s; } }
