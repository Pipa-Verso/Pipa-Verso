using UnityEngine; using System.Reflection;
// Jogador a 3 m da rabiola; câmera de perto apontando para ela (foto).
public static class Script { public static string Run() {
    var r = GameObject.Find("RabiolaPerdida_Missao4"); if (!r) return "sem rabiola";
    var j = Object.FindFirstObjectByType<PipaVerse.Jogador>();
    j.Teleportar(r.transform.position + new Vector3(0, 0.3f, -2.5f));
    var jogo = Object.FindFirstObjectByType<PipaVerse.Jogo>();
    var rig = typeof(PipaVerse.Jogo).GetField("rig", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(jogo);
    rig.GetType().GetField("pitch").SetValue(rig, -0.6f); rig.GetType().GetField("yaw").SetValue(rig, Mathf.PI);
    return "perto da rabiola";
} }
