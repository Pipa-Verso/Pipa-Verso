using UnityEngine; using System.Reflection; using UnityEngine.UI;
// Estado do tutorial: passo, pipa, direção pedida e textos de objetivo/dica na tela.
public static class Script { public static string Run() {
    const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); if (j == null) return "sem Jogo";
    var m = (PipaVerse.Demo.Missao)typeof(PipaVerse.Jogo).GetField("missao", F).GetValue(j);
    var h = m.hud; var ht = h.GetType();
    string Txt(string n) { var x = ht.GetField(n, F)?.GetValue(h) as Text; return x != null ? x.text : "?"; }
    var p = m.pipaJogador;
    return $"fase={m.fase} passo={typeof(PipaVerse.Demo.Missao).GetField("passoTutorial", F).GetValue(m)} pipa={p.state} linha={p.lineLength:F1} dir={p.direcaoPedida:F2} maoLinha={typeof(PipaVerse.Jogo).GetField("maoLinha", F).GetValue(j)}\nOBJ: {Txt("objetivoTxt")}\nDICA: {Txt("dicaTxt")}";
} }
