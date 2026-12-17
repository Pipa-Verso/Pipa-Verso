// 03/12/2026 (ep. 6): SÓ NO PLAY — devolve a hora do jogo (CicloDiaNoite) para @ARG@ h.
using UnityEngine; public static class Script { public static string Run() { if (!Application.isPlaying) return "fora do Play";
  PipaVerse.CicloDiaNoite.DefinirHora(float.Parse("@ARG@", System.Globalization.CultureInfo.InvariantCulture)); return "hora " + PipaVerse.CicloDiaNoite.Hora; } }
