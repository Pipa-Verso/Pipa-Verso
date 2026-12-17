// 18/11/2026 (T14): onde está o jogador e os pontos de E da casa (Play)
using System.Reflection; using System.Text; using UnityEngine;
public static class Script { public static string Run() {
  var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); if (j == null) return "sem Jogo";
  var jog = (PipaVerse.Jogador)typeof(PipaVerse.Jogo).GetField("jogador", BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public).GetValue(j);
  var sb = new StringBuilder($"jog {jog.Posicao:F2} tr {jog.transform.position:F2} interior={typeof(PipaVerse.Jogo).GetField("interiorAtual", BindingFlags.Instance|BindingFlags.NonPublic).GetValue(j)} | ");
  foreach (var i in PipaVerse.Demo.Interativo.Todos) if (i.name.StartsWith("interativo_casa")) sb.Append($"{i.name} {i.transform.position:F2} a{i.alcance} d{Vector3.Distance(i.transform.position, jog.Posicao):F2}; ");
  return sb.ToString(); } }
