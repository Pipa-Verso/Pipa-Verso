using System.Reflection; using UnityEngine;
public static class Script { public static string Run() { var j = Object.FindFirstObjectByType<PipaVerse.Jogo>();
  var e = (PipaVerse.Demo.EstadoDemo)typeof(PipaVerse.Jogo).GetField("estado", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public).GetValue(j); e.reeloRubis = 60; e.reeloCoins = 500; return "teste: 60 Rubis, 500 Coins"; } }
