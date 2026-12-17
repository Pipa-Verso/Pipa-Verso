using System.Reflection;
public static class Script { public static string Run() { var f = typeof(PipaVerse.Morador).GetField("MEDIR_CADEIRA_DIST", BindingFlags.NonPublic | BindingFlags.Static); return "codigo novo: " + (f != null); } }
