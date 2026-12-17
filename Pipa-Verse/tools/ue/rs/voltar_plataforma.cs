using UnityEngine;
public static class Script { public static string Run() {
    PipaVerse.Jogo.DirTeste = null;
    var c = new Vector3(-112f, 0f, -232f); float ag = PipaVerse.AguaMundo.Nivel(c).Value;
    var j = Object.FindFirstObjectByType<PipaVerse.Jogador>(); j.GetComponent<PipaVerse.Mergulho>().Cancelar();
    j.Teleportar(new Vector3(c.x, ag + 0.30f, c.z + 0.6f)); j.facing = PipaVerse.Tri.YawDe(Vector3.forward); j.transform.rotation = PipaVerse.Tri.Rot(j.facing);
    Physics.SyncTransforms();
    bool ok = j.GetComponent<PipaVerse.Mergulho>().PodeDaBorda(out var o, out var a2);
    return $"na plataforma; pode={ok} nadando={j.Nadando}";
} }
