using UnityEngine; using System.Reflection;
// câmera do jogo virada para o Digo de bike (yaw pela direção jogador→Digo), um pouco de cima
public static class Script { public static string Run() {
    var d = Object.FindFirstObjectByType<PipaVerse.Demo.DigoNaBike>(); var j = Object.FindFirstObjectByType<PipaVerse.Jogador>();
    if (!d) return "sem digo";
    var f = d.PoseOrigem - j.Posicao; f.y = 0; f.Normalize();
    var jogo = Object.FindFirstObjectByType<PipaVerse.Jogo>();
    var rig = typeof(PipaVerse.Jogo).GetField("rig", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(jogo);
    rig.GetType().GetField("yaw").SetValue(rig, Mathf.Atan2(f.x, -f.z)); rig.GetType().GetField("pitch").SetValue(rig, -0.12f);
    return "câmera no Digo";
} }
