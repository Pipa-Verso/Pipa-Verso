// t27: hora do jogo (teste; fica forçada só neste Play)
public static class Script { public static string Run() { PipaVerse.CicloDiaNoite.DefinirHora(float.Parse("@ARG@", System.Globalization.CultureInfo.InvariantCulture)); return "hora " + PipaVerse.CicloDiaNoite.Hora; } }
