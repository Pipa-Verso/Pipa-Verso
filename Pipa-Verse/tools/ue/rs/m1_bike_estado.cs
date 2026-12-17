using UnityEngine; using System.Reflection;
public static class Script { public static string Run() {
    const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    var j = Object.FindFirstObjectByType<PipaVerse.Jogo>();
    var m = (PipaVerse.Demo.Missao)typeof(PipaVerse.Jogo).GetField("missao", F).GetValue(j);
    var d = Object.FindFirstObjectByType<PipaVerse.Demo.DigoNaBike>();
    string s = d ? $"fase={d.GetType().GetField("fase", F).GetValue(d)} pos={d.PoseOrigem} q={d.PoseQuadro:F1} clipe={d.PoseClipe}" : "sem DigoNaBike";
    return $"t={Time.time:F0} missao={m.fase} {s} jog={m.jogador.Posicao} digoAtivo={m.digoP.gameObject.activeSelf} dialogo={m.dialogo.Ativo}";
} }
