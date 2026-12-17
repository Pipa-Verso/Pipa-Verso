// Teste das diárias (28/10/2026, ordem do Eduardo): só na memória (save não grava), Prólogo + Cap. 1 e 2 feitos, mundo livre.
using System.Reflection; using UnityEngine; using PipaVerse; using PipaVerse.Demo;
public static class Script { public static string Run() { if (!Application.isPlaying) return "fora do Play";
  EstadoDemo.SemGravar = true; var j = Object.FindFirstObjectByType<Jogo>(); var F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
  var est = (EstadoDemo)typeof(Jogo).GetField("estado", F).GetValue(j);
  est.nome = "Teste"; est.introConcluida = true; est.campanha.prologoConcluido = true; est.campanha.missao = "";
  foreach (var c in new[] { "cap01", "cap02" }) if (!est.campanha.capitulosConcluidos.Contains(c)) est.campanha.capitulosConcluidos.Add(c);
  typeof(Jogo).GetMethod("ContinuarExplorando", F).Invoke(j, null);
  typeof(Jogo).GetField("everLocked", F)?.SetValue(j, true);
  return "entrou; tela=" + typeof(Jogo).GetField("tela", F).GetValue(j) + " prologo=" + typeof(Jogo).GetField("emPrologo", F)?.GetValue(j); } }
