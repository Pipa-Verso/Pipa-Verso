// 11/12/2026 teste (sem gravar): menu "Começar" na cidade, cutscenes puladas
using UnityEngine; using System.Reflection; using PipaVerse; using PipaVerse.Demo;
public static class Script { public static string Run() { if (!Application.isPlaying) return "fora do Play"; EstadoDemo.SemGravar = true;
  var j = Object.FindFirstObjectByType<Jogo>(); var F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Static;
  typeof(Jogo).GetField("PularCutscenesTeste", F)?.SetValue(null, true);
  typeof(Jogo).GetMethod("ComecarJogoNovo", F).Invoke(j, null);
  return "ComecarJogoNovo chamado; cena=" + UnityEngine.SceneManagement.SceneManager.GetActiveScene().name; } }
