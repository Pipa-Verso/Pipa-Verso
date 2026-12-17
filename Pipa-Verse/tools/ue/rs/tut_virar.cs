using UnityEngine; using System.Reflection;
// Simula a mão da linha virada (o que o mouse faz) para conferir que o passo "vire o bico" avança.
public static class Script { public static string Run() {
    const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); if (j == null) return "sem Jogo";
    typeof(PipaVerse.Jogo).GetField("maoLinha", F).SetValue(j, 0.9f);
    return "maoLinha=0.9";
} }
