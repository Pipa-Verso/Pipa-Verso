using UnityEngine; using System.Reflection;
// Solta a pipa como o F faz (Jogo.Atalhos) e dá 16 m de linha.
public static class Script { public static string Run() {
    const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); if (j == null) return "sem Jogo";
    var t = typeof(PipaVerse.Jogo);
    var pipa = (PipaVerse.Pipa)t.GetField("pipa", F).GetValue(j);
    var jog = (PipaVerse.Jogador)t.GetField("jogador", F).GetValue(j);
    if (!pipa.InWorld) { pipa.Lancar(jog.PosicaoMao()); t.GetField("empinando", F).SetValue(j, true); return "lançada"; }
    pipa.lineLength = 16f; return "linha 16 m";
} }
