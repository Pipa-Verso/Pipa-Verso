using UnityEngine;
// Solta o jogador a 35 m sobre a praça de entrada da Arena (aberta): a queda dispara o planar.
public static class Script { public static string Run() { var j = Object.FindFirstObjectByType<PipaVerse.Jogador>(); j.Teleportar(new Vector3(371f, 35f, -115f)); PipaVerse.Jogo.DirTeste = null; return "no ar"; } }
