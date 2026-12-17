// 09/10: teste das falas com voz do Digo — começa a missão do zero (o Digo chega, saúda e abre o 1º diálogo)
using UnityEngine; using System.Reflection;
public static class Script { public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    Application.runInBackground = true;
    var m = Object.FindFirstObjectByType<PipaVerse.Demo.Missao>(); if (m == null) return "sem Missao";
    m.Iniciar();
    return $"t={Time.time:F1} missão iniciada";
} }
