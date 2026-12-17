using System.Reflection; using UnityEngine;
public static class Script { public static string Run() {
  var d = Object.FindFirstObjectByType<PipaVerse.Demo.Dialogo>();
  typeof(PipaVerse.Demo.Dialogo).GetMethod("Avancar", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(d, null);
  return "avançou; ativo=" + d.Ativo; } }
