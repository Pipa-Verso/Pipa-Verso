using System.Reflection; using UnityEngine; using PipaVerse;
public static class Script { public static string Run() {
  var j = Object.FindFirstObjectByType<Jogo>(); var F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
  var i = (PipaVerse.Demo.Interativo)typeof(Jogo).GetField("falarCida", F).GetValue(j);
  i.aoInteragir(); return "falou; ativo=" + i.ativo; } }
