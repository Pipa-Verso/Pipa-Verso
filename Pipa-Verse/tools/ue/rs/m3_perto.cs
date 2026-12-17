using UnityEngine;
public static class Script { public static string Run() { var j = Object.FindFirstObjectByType<PipaVerse.Jogador>(); j.Teleportar(new Vector3(-33.5f, 0.6f, 186f)); PipaVerse.Jogo.DirTeste = new Vector3(0, 0, 1); return "a 14 m do Digo, andando"; } }
