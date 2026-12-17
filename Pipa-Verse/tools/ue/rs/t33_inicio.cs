using UnityEngine; using System.Reflection;
public static class Script { public static string Run() {
    Application.runInBackground = true;
    var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); if (j == null) return "sem Jogo";
    var f = typeof(PipaVerse.Jogo).GetField("jogador", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
    if (f.GetValue(j) == null) return $"t={Time.time:F1} jogador ainda nulo";
    var est = typeof(PipaVerse.Jogo).GetField("estado", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public).GetValue(j);
    est.GetType().GetField("introConcluida").SetValue(est, true); var camp = est.GetType().GetField("campanha").GetValue(est); camp.GetType().GetField("prologoConcluido").SetValue(camp, true); // T33: só em memória (SemGravar), para sair do Prólogo em 1ª pessoa
    typeof(PipaVerse.Jogo).GetMethod("ContinuarExplorando", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public).Invoke(j, null);
    return $"t={Time.time:F1} no jogo";
} }
