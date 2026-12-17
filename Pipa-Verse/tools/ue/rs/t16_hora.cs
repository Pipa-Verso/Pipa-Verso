// t16: põe a hora do dia (ARG em horas)
public static class Script { public static string Run() { if (!UnityEngine.Application.isPlaying) return "fora do Play"; PipaVerse.CicloDiaNoite.DefinirHora(float.Parse("@ARG@", System.Globalization.CultureInfo.InvariantCulture)); return "hora=" + PipaVerse.CicloDiaNoite.Hora + " noite=" + PipaVerse.CicloDiaNoite.Noite; } }
