// Em Play: aponta a câmera DO JOGO (CameraRig) do jogador para as galinhas mais próximas (só yaw/pitch/distância).
using UnityEngine; using System.Reflection; using System.Linq;
public static class Script { public static string Run() {
    var jogo = Object.FindFirstObjectByType(System.Type.GetType("PipaVerse.Jogo, Assembly-CSharp"));
    var rig = jogo.GetType().GetField("rig", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(jogo);
    var j = GameObject.Find("Jogador").transform.position;
    var g = GameObject.Find("Galinhas").transform.Cast<Transform>().OrderBy(t => Vector3.Distance(t.position, j)).Take(2).ToArray();
    var alvo = g[0].position; var d = alvo - j; d.y = 0;
    float yaw = Mathf.Atan2(d.x, -d.z);
    var t = rig.GetType(); t.GetField("yaw").SetValue(rig, yaw); t.GetField("pitch").SetValue(rig, -0.95f); t.GetField("distancia").SetValue(rig, 2.2f);
    return $"yaw {yaw * Mathf.Rad2Deg:F0}° alvo {alvo} dist {d.magnitude:F1}";
} }
