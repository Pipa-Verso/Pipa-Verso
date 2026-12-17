using UnityEngine;
// Põe o jogador 1,2 m na frente do pé da escada mais alta e anda para a parede (Jogo.DirTeste).
public static class Script { public static string Run() {
    PipaVerse.EscadaMaoDef e = null; foreach (var x in PipaVerse.EscadasMao.Todas) if (e == null || x.topo > e.topo) e = x;
    var j = Object.FindFirstObjectByType<PipaVerse.Jogador>();
    var p = e.Pe + e.Normal * 1.2f; p.y = e.chao + 0.2f;
    j.Teleportar(p);
    PipaVerse.Jogo.DirTeste = -e.Normal;
    return "no pé da escada " + e.id + " em " + p;
} }
