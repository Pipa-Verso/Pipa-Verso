using UnityEngine; using System.Reflection;
public static class Script { public static string Run() {
    const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    var j = Object.FindFirstObjectByType<PipaVerse.Jogo>();
    var m = (PipaVerse.Demo.Missao)typeof(PipaVerse.Jogo).GetField("missao", F).GetValue(j);
    var dk = typeof(PipaVerse.Demo.Missao).GetField("digoKite", F).GetValue(m) as PipaVerse.Pipa;
    var dr = typeof(PipaVerse.Demo.Missao).GetField("digoRival", F).GetValue(m) as PipaVerse.Rival;
    return $"digoKite={dk.state} linha={dk.lineLength:F0} pos={dk.position} jogadorPipa={m.pipaJogador.position} agressao={dr.aggression} digoAndando={m.digo.Andando}";
} }
