using UnityEngine; using System.Reflection;
public static class Script { public static string Run() {
    const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); var tj = typeof(PipaVerse.Jogo);
    var m = (PipaVerse.Demo.Missao)tj.GetField("missao", F).GetValue(j);
    var jog = (PipaVerse.Jogador)tj.GetField("jogador", F).GetValue(j);
    m.pipaJogador.Guardar(); tj.GetField("empinando", F).SetValue(j, false);
    jog.Teleportar(m.digo.transform.position + new Vector3(-6f, 0.4f, 0f));
    return "no campão, a 6 m do Digo";
} }
