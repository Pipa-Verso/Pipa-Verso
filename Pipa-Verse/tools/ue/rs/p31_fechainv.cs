using UnityEngine; using System.Linq; using System.Reflection;
public static class Script { public static string Run() {
  var inv = Object.FindObjectsByType<PipaVerse.Demo.Inventario>(FindObjectsSortMode.None).FirstOrDefault(i => i.isActiveAndEnabled); if (inv == null) return "sem";
  var m = typeof(PipaVerse.Demo.Inventario).GetMethod("Fechar", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, System.Type.EmptyTypes, null);
  m.Invoke(inv, null); return "fechado"; } }
