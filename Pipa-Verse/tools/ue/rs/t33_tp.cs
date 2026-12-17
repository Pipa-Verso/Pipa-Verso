using UnityEngine;
public static class Script { public static string Run() { var j = Object.FindFirstObjectByType<PipaVerse.Jogador>(); var sk = j.GetComponent<PipaVerse.Skate>(); if (sk.Ativo) sk.Desmontar(); j.Teleportar(new Vector3(371f, 4.5f, -51f)); return "tp"; } }
