// 07/12/2026: sai do menu do Jogo (Continuar, sem gravar) para o teste do combate.
using System.Reflection; using UnityEngine; using PipaVerse; using PipaVerse.Demo;
public static class Script { public static string Run() { if (!Application.isPlaying) return "fora do Play";
  EstadoDemo.SemGravar = true; var j = Object.FindFirstObjectByType<Jogo>(); var F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
  var tela = typeof(Jogo).GetField("tela", F).GetValue(j);
  if (tela.ToString() == "Menu") typeof(Jogo).GetMethod("ContinuarExplorando", F).Invoke(j, null);
  return "tela antes=" + tela + " depois=" + typeof(Jogo).GetField("tela", F).GetValue(j); } }
