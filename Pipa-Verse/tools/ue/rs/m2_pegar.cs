using UnityEngine;
// Aperta E no interativo mais próximo (como o JogoDemo faz).
public static class Script { public static string Run() {
    var j = Object.FindFirstObjectByType<PipaVerse.Jogador>();
    var it = PipaVerse.Demo.Interativos.MaisProximo(j.Posicao);
    if (it == null) return "nenhum interativo ao alcance";
    var n = it.name; it.aoInteragir?.Invoke(); return "interagiu com " + n;
} }
