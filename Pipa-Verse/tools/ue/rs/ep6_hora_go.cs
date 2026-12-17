// 03/12/2026 (ep. 6): SÓ NO PLAY — devolve a hora do jogo (CicloDiaNoite) para 10.9 h.
using UnityEngine; public static class Script { public static string Run() { if (!Application.isPlaying) return "fora do Play";
  PipaVerse.CicloDiaNoite.DefinirHora(float.Parse("10.9", System.Globalization.CultureInfo.InvariantCulture)); return "hora " + PipaVerse.CicloDiaNoite.Hora; } }
