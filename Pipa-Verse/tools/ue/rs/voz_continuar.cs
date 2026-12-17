// 09/10: fluxo real "Continuar" com a intro não concluída (o Digo chega e saúda); mostra o erro interno se falhar
using UnityEngine; using System.Reflection;
public static class Script { public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    Application.runInBackground = true;
    const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); if (j == null) return "sem Jogo";
    var est = typeof(PipaVerse.Jogo).GetField("estado", F).GetValue(j);
    est.GetType().GetField("introConcluida").SetValue(est, false);
    var nome = est.GetType().GetField("nome");
    try { typeof(PipaVerse.Jogo).GetMethod("ContinuarExplorando", F).Invoke(j, null); }
    catch (TargetInvocationException e) { return "erro: " + e.InnerException; }
    return $"t={Time.time:F1} continuar ok, nome do jogador = {nome?.GetValue(est)}";
} }
