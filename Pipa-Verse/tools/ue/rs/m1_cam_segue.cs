using UnityEngine; using System.Reflection;
// leva o jogador para 3 m do lado do Digo de bike (acompanhando) e aponta a câmera para ele
public static class Script { public static string Run() {
    var d = Object.FindFirstObjectByType<PipaVerse.Demo.DigoNaBike>(); var j = Object.FindFirstObjectByType<PipaVerse.Jogador>();
    if (!d) return "sem digo";
    var fr = d.PoseRot * Vector3.forward; var dir = d.PoseRot * Vector3.right;
    j.Teleportar(d.PoseOrigem + dir * 3.2f + fr * 0.8f + Vector3.up * 0.2f);
    var f = d.PoseOrigem + Vector3.up * 0.8f - j.Posicao; f.y = 0; f.Normalize();
    var jogo = Object.FindFirstObjectByType<PipaVerse.Jogo>();
    var rig = typeof(PipaVerse.Jogo).GetField("rig", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(jogo);
    rig.GetType().GetField("yaw").SetValue(rig, Mathf.Atan2(f.x, -f.z)); rig.GetType().GetField("pitch").SetValue(rig, -0.15f);
    return "acompanhando " + d.PoseClipe + " q " + d.PoseQuadro.ToString("F1");
} }
