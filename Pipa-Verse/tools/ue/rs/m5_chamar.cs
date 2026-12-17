using UnityEngine; using System.Reflection;
// Chama um passo da missão pelo nome (arquivo m5_metodo.txt) e pula diálogos abertos.
public static class Script { public static string Run() {
    const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    var nome = System.IO.File.ReadAllText("D:/Pipa Verse/Pipa-Verse/tools/ue/rs/m5_metodo.txt").Trim();
    var j = Object.FindFirstObjectByType<PipaVerse.Jogo>();
    var m = (PipaVerse.Demo.Missao)typeof(PipaVerse.Jogo).GetField("missao", F).GetValue(j);
    var mt = typeof(PipaVerse.Demo.Missao).GetMethod(nome, F);
    mt.Invoke(m, mt.GetParameters().Length == 1 ? new object[] { true } : null);
    return nome + " → fase " + m.fase;
} }
