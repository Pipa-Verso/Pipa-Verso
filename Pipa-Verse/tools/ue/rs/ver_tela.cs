using UnityEngine; using System.Reflection;
public static class Script { public static string Run() {
    var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); var bf = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    var tela = typeof(PipaVerse.Jogo).GetField("tela", bf)?.GetValue(j);
    var jog = Object.FindFirstObjectByType<PipaVerse.Jogador>();
    return $"t={Time.time:F1} timeScale={Time.timeScale} tela={tela} pos={(jog != null ? jog.Posicao.ToString("F2") : "-")} grounded={(jog != null && jog.grounded)} congelado={(jog != null && jog.congelado)}";
} }
