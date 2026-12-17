// 03/12/2026 (ep. 6): liga o piloto de teste contra o alvo já marcado por ep6_alvo.cs (só no Play).
using UnityEngine; public static class Script { public static string Run() { if (!Application.isPlaying) return "fora do Play";
  if (PipaVerse.Jogo.AlvoPilotoTeste == null) return "sem alvo"; PipaVerse.Jogo.PilotoTeste = true; return "piloto ligado contra " + PipaVerse.Jogo.AlvoPilotoTeste.state; } }
