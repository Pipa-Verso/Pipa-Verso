public static class Script { public static string Run() {
    var t = typeof(PipaVerse.UI.Pv); var tc = System.Type.GetType("PipaVerse.Demo.TelaCarregando, Assembly-CSharp");
    return $"LinhaTracejada={t.GetMethod("LinhaTracejada") != null} TelaCarregando={tc != null} Prontos={System.Type.GetType("PipaVerse.Avatares.NpcsGenies, Assembly-CSharp")?.GetField("Prontos") != null}";
} }
