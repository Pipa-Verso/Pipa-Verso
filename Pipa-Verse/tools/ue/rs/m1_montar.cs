using UnityEngine; using System.Reflection;
// Põe o jogador do lado da BMX vermelha e monta (como o E faz).
public static class Script { public static string Run() {
    const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    var j = Object.FindFirstObjectByType<PipaVerse.Jogo>();
    var jog = (PipaVerse.Jogador)typeof(PipaVerse.Jogo).GetField("jogador", F).GetValue(j);
    var pd = (PipaVerse.Pedalar)typeof(PipaVerse.Jogo).GetField("pedalar", F).GetValue(j);
    if (pd.Ativo) return "já montado";
    var b = GameObject.Find("BMX_Vermelha_oficina");
    jog.Teleportar(b.transform.position + b.transform.right * 0.8f);
    return "perto da bike dist=" + pd.DistanciaBike().ToString("F2");
} }
