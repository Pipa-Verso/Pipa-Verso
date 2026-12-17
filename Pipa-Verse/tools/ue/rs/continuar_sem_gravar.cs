// 20/10/2026: entra no jogo como "Continuar explorando" com o save do Eduardo, SEM gravar nada (EstadoDemo.SemGravar)
using System.Reflection; using UnityEngine;
public static class Script { public static string Run() { if (!Application.isPlaying) return "fora do Play";
  PipaVerse.Demo.EstadoDemo.SemGravar = true; var j = Object.FindFirstObjectByType<PipaVerse.Jogo>();
  typeof(PipaVerse.Jogo).GetMethod("ContinuarExplorando", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(j, null);
  typeof(PipaVerse.Jogo).GetField("everLocked", BindingFlags.Instance | BindingFlags.NonPublic)?.SetValue(j, true);
  return "continuar (sem gravar)"; } }
