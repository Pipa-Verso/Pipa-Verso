using UnityEngine;
public static class Script {
    public static string Run() {
        var j = Object.FindFirstObjectByType<PipaVerse.Jogador>();
        PipaVerse.Jogo.DirTeste = new Vector3(1f, 0f, 0f); PipaVerse.Jogo.CorrerTeste = false;   // para leste (x+), rumo à margem leste do lago
        return "nadando para x+ a partir de " + j.transform.position;
    }
}
