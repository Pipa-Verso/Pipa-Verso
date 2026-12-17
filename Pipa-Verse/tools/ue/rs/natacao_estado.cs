using UnityEngine; using System.Reflection;
public static class Script {
    public static string Run() {
        var j = Object.FindFirstObjectByType<PipaVerse.Jogador>(); var tp = typeof(PipaVerse.Jogador);
        object F(string n) => tp.GetField(n, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public)?.GetValue(j);
        var jogo = Object.FindFirstObjectByType<PipaVerse.Jogo>(); var tj = typeof(PipaVerse.Jogo);
        var campos = new System.Text.StringBuilder();
        foreach (var f in tj.GetFields(BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public))
            if (f.FieldType == typeof(bool)) campos.Append(f.Name + "=" + f.GetValue(jogo) + " ");
        return $"congelado={F("congelado")} escalada={(F("escalada") == null ? "null" : "sim")} grounded={F("grounded")} nadando={F("nadando")} | Jogo bools: {campos}";
    }
}
