using UnityEngine; using System.Reflection;
public static class Script { public static string Run(){ var F=BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public; string s="";
 foreach(var d in Object.FindObjectsByType<PipaVerse.Demo.Dialogo>(FindObjectsSortMode.None)){ bool pg=(bool)typeof(PipaVerse.Demo.Dialogo).GetField("perguntando",F).GetValue(d); s+=$"[ativo={d.Ativo} perg={pg}] "; if(pg) d.TesteEscolher(2); }
 foreach(var e in Object.FindObjectsByType<PipaVerse.Historia.EscolhaUI>(FindObjectsSortMode.None)) s+=" escolha="+e.Ativa;
 foreach(var c in Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None)) foreach(var t in c.GetComponentsInChildren<UnityEngine.UI.Text>()) if(t.text.Contains("Bora entrar")) s+=" texto_em="+t.transform.parent.name+"/"+t.transform.parent.parent?.name+" comp="+t.GetComponentInParent<MonoBehaviour>()?.GetType().Name;
 return s; } }
