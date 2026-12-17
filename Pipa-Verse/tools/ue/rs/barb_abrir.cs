using UnityEngine; using System.Reflection;
public static class Script { public static string Run() {
    var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); var bf = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    bool dentro = (bool)typeof(PipaVerse.Jogo).GetProperty("DentroDeLoja", bf).GetValue(j);
    typeof(PipaVerse.Jogo).GetMethod("AbrirLoja", bf).Invoke(j, new object[] { "barbearia" });
    return $"t={Time.time:F1} dentro={dentro} cenaLoja={typeof(PipaVerse.Jogo).GetField("cenaLoja", bf).GetValue(j)}";
} }
