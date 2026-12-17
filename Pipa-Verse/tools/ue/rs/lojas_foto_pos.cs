using UnityEngine; using System.Reflection;
// Em Play: põe o jogador num ponto e vira a câmera do jogo (linha de lojas_pos.txt: x z alvoX alvoZ pitch). Sem câmera extra.
public static class Script { public static string Run() {
    var p = System.IO.File.ReadAllText("D:/Pipa Verse/Pipa-Verse/tools/ue/rs/lojas_pos.txt").Trim().Split(' ');
    float x = float.Parse(p[0], System.Globalization.CultureInfo.InvariantCulture), z = float.Parse(p[1], System.Globalization.CultureInfo.InvariantCulture);
    float ax = float.Parse(p[2], System.Globalization.CultureInfo.InvariantCulture), az = float.Parse(p[3], System.Globalization.CultureInfo.InvariantCulture), pitch = float.Parse(p[4], System.Globalization.CultureInfo.InvariantCulture);
    var j = Object.FindFirstObjectByType<PipaVerse.Jogador>();
    float y = Physics.Raycast(new Vector3(x, 20f, z), Vector3.down, out var h, 40f, ~0, QueryTriggerInteraction.Ignore) ? h.point.y : 0f;
    j.Teleportar(new Vector3(x, y + 0.05f, z));
    var f = new Vector3(ax - x, 0, az - z).normalized;
    j.facing = PipaVerse.Tri.YawDe(f); j.transform.rotation = PipaVerse.Tri.Rot(j.facing);
    var jogo = Object.FindFirstObjectByType<PipaVerse.Jogo>();
    var rig = typeof(PipaVerse.Jogo).GetField("rig", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(jogo);
    rig.GetType().GetField("yaw").SetValue(rig, Mathf.Atan2(f.x, -f.z)); rig.GetType().GetField("pitch").SetValue(rig, pitch);
    return $"jogador em {x},{y:F2},{z} olhando {ax},{az}";
} }
