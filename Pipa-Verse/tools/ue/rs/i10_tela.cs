using System.Reflection; using UnityEngine;
public static class Script { public static string Run() { var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); if (j==null) return "sem jogo";
  var f = typeof(PipaVerse.Jogo).GetField("tela", BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public);
  return "tela=" + (f!=null? f.GetValue(j):"?") + " intro=" + (typeof(PipaVerse.Jogo).GetField("estado", BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public)?.GetValue(j) is PipaVerse.Demo.EstadoDemo e ? e.introConcluida.ToString() : "?"); } }
