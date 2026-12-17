using UnityEngine;
public static class Script { public static string Run() {
    PipaVerse.Jogo.DirTeste = null;
    var j = Object.FindFirstObjectByType<PipaVerse.Jogador>(); j.GetComponent<PipaVerse.Mergulho>().Cancelar();
    var p = new Vector3(-112f + 84f, 5f, -232f);
    Physics.Raycast(p, Vector3.down, out var h, 40f, PipaVerse.Tri.MascaraCenario);
    j.Teleportar(h.point); j.facing = PipaVerse.Tri.YawDe(Vector3.left); j.transform.rotation = PipaVerse.Tri.Rot(j.facing);
    Physics.SyncTransforms();
    bool ok = j.GetComponent<PipaVerse.Mergulho>().PodeNaAgua(out var ag);
    return $"no raso: chão {h.point.y:F2} água {ag:F2} pode={ok} nadando={j.Nadando}";
} }
