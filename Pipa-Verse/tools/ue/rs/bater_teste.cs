using UnityEngine;
public static class Script { public static string Run() {
    var p = Object.FindFirstObjectByType<PipaVerse.Jogador>(); var g = p.GetComponent<PipaVerse.Golpes>();
    bool ok = g != null && g.Bater();
    return $"t={Time.time:F2} bater={ok} ativo={(g != null && g.Ativo)} pose={p.PoseClipe} q={p.PoseQuadro:F1} chao={p.grounded}";
} }
