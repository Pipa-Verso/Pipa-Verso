using System.Reflection; using UnityEngine;
public static class Script { public static string Run() {
  var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); typeof(PipaVerse.Jogo).GetField("everLocked", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public).SetValue(j, true); return "sem cartão"; } }
