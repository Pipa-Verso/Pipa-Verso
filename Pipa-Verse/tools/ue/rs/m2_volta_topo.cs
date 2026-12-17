using UnityEngine; using System.Reflection;
public static class Script { public static string Run() {
    const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    var j = Object.FindFirstObjectByType<PipaVerse.Jogo>();
    var m = (PipaVerse.Demo.Missao)typeof(PipaVerse.Jogo).GetField("missao", F).GetValue(j);
    m.jogador.Teleportar(new Vector3(377f, 100.4f, 425f));
    typeof(PipaVerse.Demo.Missao).GetMethod("ComecarTutorialPlanar", F).Invoke(m, null);
    PipaVerse.Jogo.DirTeste = new Vector3(0, 0, -1);
    return "no topo, fase " + m.fase;
} }
