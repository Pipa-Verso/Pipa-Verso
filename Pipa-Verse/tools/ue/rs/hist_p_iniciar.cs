using System.Reflection; using UnityEngine;
public static class Script { public static string Run() {
  var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); if (j == null) return "sem jogo";
  typeof(PipaVerse.Jogo).GetMethod("IniciarPrologo", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(j, null);
  return "prologo iniciado"; } }
