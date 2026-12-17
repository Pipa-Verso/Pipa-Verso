using UnityEngine; using System.Reflection;
// Atalho de teste: pula para o início da missão 3 (as 1 e 2 já testadas) e põe o jogador a 25 m do Digo, chegando da Vila.
public static class Script { public static string Run() {
    const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    var j = Object.FindFirstObjectByType<PipaVerse.Jogo>();
    var m = (PipaVerse.Demo.Missao)typeof(PipaVerse.Jogo).GetField("missao", F).GetValue(j);
    var av = typeof(PipaVerse.Demo.Dialogo).GetMethod("Avancar", F);
    for (int i = 0; i < 12 && m.dialogo.Ativo; i++) av.Invoke(m.dialogo, null);
    typeof(PipaVerse.Demo.Missao).GetMethod("ComecarIrLajeNova", F).Invoke(m, null);
    m.jogador.Teleportar(new Vector3(-33.5f, 0.5f, 172f));
    return "fase=" + m.fase;
} }
