// 11/11/2026 item 14: (SemGravar ligado) libera a loja na memória e abre a barbearia (senta na cadeira)
using UnityEngine; using System.Reflection;
public static class Script { public static string Run() {
  if (!PipaVerse.Demo.EstadoDemo.SemGravar) return "SemGravar desligado: não mexo no estado";
  var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); var bf = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
  var est = typeof(PipaVerse.Jogo).GetField("estado", bf).GetValue(j);
  est.GetType().GetField("introConcluida").SetValue(est, true);
  typeof(PipaVerse.Jogo).GetMethod("AbrirLoja", bf).Invoke(j, new object[] { "barbearia" });
  return $"t={Time.time:F1} cenaLoja={typeof(PipaVerse.Jogo).GetField("cenaLoja", bf).GetValue(j)}";
} }
