using System.Reflection; using UnityEngine; using PipaVerse;
public static class Script { public static string Run() {
  var j = Object.FindFirstObjectByType<Jogo>(); var F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
  typeof(Jogo).GetMethod("EntrarInterior", F).Invoke(j, new object[] { "roupas" }); return "ok entra"; } }
