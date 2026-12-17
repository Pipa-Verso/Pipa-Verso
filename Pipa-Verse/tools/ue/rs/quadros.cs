// Diz o quadro atual, a hora do jogo e onde está o jogador.
using UnityEngine; public static class Script { public static string Run() { if (!Application.isPlaying) return "fora";
  var j = Object.FindFirstObjectByType<PipaVerse.Jogador>(); return $"quadro {Time.frameCount} t {Time.time:F1} hora {PipaVerse.CicloDiaNoite.Hora:F2} jogador {j.transform.position.ToString("F0")} pausa {UnityEditor.EditorApplication.isPaused} ts {Time.timeScale}"; } }
