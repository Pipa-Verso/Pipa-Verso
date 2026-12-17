using UnityEngine; using System.Reflection;
public static class Script {
    public static string Run() {
        var j = Object.FindFirstObjectByType<PipaVerse.Jogador>(); var tp = typeof(PipaVerse.Jogador); var BF = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Static;
        var p = j.transform.position; float? ag = PipaVerse.AguaMundo.Nivel(p);
        float k = (float)tp.GetProperty("EscalaCorpo", BF).GetValue(j);
        float fundo = (float)tp.GetMethod("FundoAgua", BF).Invoke(null, new object[] { p, ag ?? 0f });
        var intent = new PipaVerse.Intencao();
        bool r = (bool)tp.GetMethod("PassoAgua", BF).Invoke(j, new object[] { 0.02f, intent });
        return $"p={p} agua={ag} k={k:F3} fundo={fundo:F2} prof={(ag ?? 0) - fundo:F2} acimaPes={(ag ?? 0) - p.y:F2} -> PassoAgua={r} nadando={j.Nadando} p2={j.transform.position}";
    }
}
