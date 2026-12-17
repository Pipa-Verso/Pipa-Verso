using UnityEngine; using System.Reflection;
public static class Script { public static string Run() {
    const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    var j = Object.FindFirstObjectByType<PipaVerse.Jogo>();
    var pd = (PipaVerse.Pedalar)typeof(PipaVerse.Jogo).GetField("pedalar", F).GetValue(j);
    bool ok = pd.AlternarMontar(true);
    return "montar=" + ok + " ativo=" + pd.Ativo;
} }
