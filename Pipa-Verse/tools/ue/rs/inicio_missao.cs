using UnityEngine; using System.Reflection;
public static class Script { public static string Run() {
    Application.runInBackground = true;
    var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); if (j == null) return "sem Jogo";
    var f = typeof(PipaVerse.Jogo).GetField("jogador", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
    if (f.GetValue(j) == null) return $"t={Time.time:F1} jogador ainda nulo";
    var est = typeof(PipaVerse.Jogo).GetField("estado", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public).GetValue(j);
    est.GetType().GetField("introConcluida").SetValue(est, false);
    typeof(PipaVerse.Jogo).GetMethod("ContinuarExplorando", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public).Invoke(j, null);
    return $"t={Time.time:F1} no jogo";
} }
