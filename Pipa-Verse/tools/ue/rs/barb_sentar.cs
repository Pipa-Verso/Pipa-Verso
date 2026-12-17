using UnityEngine; using System.Reflection;
public static class Script { public static string Run() {
    var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); if (j == null) return "sem Jogo";
    var bf = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    typeof(PipaVerse.Jogo).GetMethod("EntrarInterior", bf).Invoke(j, new object[] { "barbearia" });
    typeof(PipaVerse.Jogo).GetMethod("AbrirLoja", bf).Invoke(j, new object[] { "barbearia" });
    return $"t={Time.time:F1} barbearia aberta";
} }
