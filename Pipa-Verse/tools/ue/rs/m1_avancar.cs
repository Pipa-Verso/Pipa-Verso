using UnityEngine; using System.Reflection;
// Avança UMA fala do diálogo (completa o texto e passa).
public static class Script { public static string Run() {
    const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    var d = Object.FindFirstObjectByType<PipaVerse.Demo.Dialogo>();
    var av = typeof(PipaVerse.Demo.Dialogo).GetMethod("Avancar", F);
    av.Invoke(d, null); av.Invoke(d, null);
    return "ativo=" + d.Ativo;
} }
