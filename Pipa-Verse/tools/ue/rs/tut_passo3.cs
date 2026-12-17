using UnityEngine; using System.Reflection;
// Pula o passo de puxar (precisa do clique real) e vai ao "vire o bico".
public static class Script { public static string Run() {
    const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    var j = Object.FindFirstObjectByType<PipaVerse.Jogo>();
    var m = (PipaVerse.Demo.Missao)typeof(PipaVerse.Jogo).GetField("missao", F).GetValue(j);
    var tm = typeof(PipaVerse.Demo.Missao);
    tm.GetField("passoTutorial", F).SetValue(m, 2); tm.GetField("gateT", F).SetValue(m, 1f);
    return "passo 2 com gate cheio";
} }
