using UnityEngine;
public static class Script { public static string Run() { var j = Object.FindFirstObjectByType<PipaVerse.Jogador>(); return $"t={Time.time:F1} pos={j.Posicao}"; } }
