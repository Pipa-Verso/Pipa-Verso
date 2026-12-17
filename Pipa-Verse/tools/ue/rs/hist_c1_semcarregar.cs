using System.Reflection; using UnityEngine;
public static class Script { public static string Run() {
  var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); var F = BindingFlags.Instance | BindingFlags.NonPublic;
  var tc = typeof(PipaVerse.Jogo).GetField("telaCarregando", F).GetValue(j); tc.GetType().GetMethod("Concluir").Invoke(tc, new object[] { null });
  return "carregamento fechado"; } }
