using UnityEngine; using System.Reflection;
// câmera atrás do jogador, olhando quase reto (pitch −0,25), de frente para o carretel (norte)
public static class Script { public static string Run() {
    var jogo = Object.FindFirstObjectByType<PipaVerse.Jogo>();
    var rig = typeof(PipaVerse.Jogo).GetField("rig", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(jogo);
    rig.GetType().GetField("pitch").SetValue(rig, -0.25f); rig.GetType().GetField("yaw").SetValue(rig, Mathf.PI);
    return "câmera nivelada";
} }
