using UnityEngine;
public static class Script { public static string Run() { var j = Object.FindFirstObjectByType<PipaVerse.Jogador>(); PipaVerse.Jogo.DirTeste = PipaVerse.Tri.Frente(j.facing); PipaVerse.Jogo.CorrerTeste = false; return "dir frente"; } }
