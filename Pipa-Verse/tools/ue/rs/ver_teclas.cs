using System.Reflection;
public static class Script { public static string Run() {
    var e = typeof(PipaVerse.Entrada).GetField("VelocidadeCameraTeclas", BindingFlags.NonPublic | BindingFlags.Static);
    var u = typeof(PipaVerse.Jogador).GetProperty("UltimaIntencao");
    var a = typeof(PipaVerse.Planador).GetMethod("AlvoTeclas", BindingFlags.NonPublic | BindingFlags.Instance);
    return $"camTeclas={(e != null)} ultimaIntencao={(u != null)} alvoTeclas={(a != null)}";
} }
