using UnityEngine; using System.Reflection;
public static class Script { public static string Run() {
    var jogo = Object.FindFirstObjectByType<PipaVerse.Jogo>();
    var rig = typeof(PipaVerse.Jogo).GetField("rig", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(jogo);
    var j = Object.FindFirstObjectByType<PipaVerse.Jogador>();
    rig.GetType().GetField("pitch").SetValue(rig, PITCH);
    float yaw = -j.facing; // alinha a câmera atrás do jogador
    var f = PipaVerse.Tri.Frente(j.facing); rig.GetType().GetField("yaw").SetValue(rig, Mathf.Atan2(f.x, -f.z));
    return "pitch=" + PITCH;
} const float PITCH = -0.70f; }
