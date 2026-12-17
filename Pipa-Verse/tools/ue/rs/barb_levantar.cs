using UnityEngine; using System.Reflection;
public static class Script { public static string Run() {
    var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); var bf = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    typeof(PipaVerse.Jogo).GetMethod("EncerrarCenaLoja", bf).Invoke(j, null);
    return $"t={Time.time:F1} encerrou cena";
} }
