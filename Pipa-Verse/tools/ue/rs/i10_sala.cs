// 11/11/2026 (agente item 10): troca a sala do Prólogo (EntrarSalaPrologo) para testar o pulo no quarto do adulto/criança.
using System.IO; using System.Reflection; using UnityEngine;
public static class Script { public static string Run() { if (!Application.isPlaying) return "fora do Play";
  var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); if (j == null) return "sem jogo";
  string id = File.ReadAllText("D:/Pipa Verse/Pipa-Verse/production/qa/evidence/quarto-sem-pulo-2026-11-11/_sala.txt").Trim();
  typeof(PipaVerse.Jogo).GetMethod("EntrarSalaPrologo", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(j, new object[] { id });
  return "sala " + id + " | jogador " + PipaVerse.Jogador.Atual?.Posicao.ToString("F2"); } }
