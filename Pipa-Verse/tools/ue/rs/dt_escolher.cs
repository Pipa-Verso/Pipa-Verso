using System.Reflection; using UnityEngine;
public static class Script { public static string Run() {
  var e = Object.FindFirstObjectByType<PipaVerse.Historia.EscolhaUI>();
  typeof(PipaVerse.Historia.EscolhaUI).GetMethod("Escolher", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(e, new object[] { 0 });
  return "escolheu 0"; } }
