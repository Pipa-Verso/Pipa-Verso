using UnityEngine; using System.Reflection;
public static class Script { public static string Run(){ var F=BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public; string s="";
 foreach(var e in Object.FindObjectsByType<PipaVerse.Historia.EscolhaUI>(FindObjectsSortMode.None)){ s+="ativa="+e.Ativa+" "; if(e.Ativa){ typeof(PipaVerse.Historia.EscolhaUI).GetMethod("Escolher",F).Invoke(e,new object[]{int.Parse("@ARG@")}); s+="-> escolheu @ARG@; "; } }
 return s==""?"nenhuma":s; } }
