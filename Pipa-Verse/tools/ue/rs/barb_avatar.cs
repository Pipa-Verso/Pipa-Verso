using UnityEngine; using System.Reflection;
public static class Script { public static string Run() {
    var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); var bf = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    var av = typeof(PipaVerse.Jogo).GetField("avatarJogador", bf).GetValue(j);
    var pronto = av != null && (bool)av.GetType().GetProperty("Pronto").GetValue(av);
    return $"t={Time.time:F1} avatarPronto={pronto}";
} }
