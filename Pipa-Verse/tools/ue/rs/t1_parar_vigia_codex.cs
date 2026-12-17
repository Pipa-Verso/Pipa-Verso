using System;
using System.Reflection;
using UnityEditor;
public static class Script {
 public static string Run() {
  foreach(var a in AppDomain.CurrentDomain.GetAssemblies()) {
   if(!a.GetName().Name.Contains("t1_vigia")) continue;
   var t=a.GetType("Script"); if(t==null) continue;
   var f=BindingFlags.Static|BindingFlags.Public|BindingFlags.NonPublic;
   var fim=t.GetField("fim",f); var q=t.GetMethod("Q",f); if(fim==null||q==null) continue;
   EditorApplication.update-= (EditorApplication.CallbackFunction)Delegate.CreateDelegate(typeof(EditorApplication.CallbackFunction),q);
   fim.SetValue(null,EditorApplication.timeSinceStartup); q.Invoke(null,null);
   return "vigia encerrada e relatório descarregado após falha 0/10; nenhum controle de jogo alterado";
  }
  return "vigia assembly não encontrado";
 }
}
