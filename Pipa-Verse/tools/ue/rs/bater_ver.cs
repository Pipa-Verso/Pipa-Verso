using UnityEngine;
public static class Script { public static string Run() {
    var p = Object.FindFirstObjectByType<PipaVerse.Jogador>(); var g = p.GetComponent<PipaVerse.Golpes>();
    return $"t={Time.time:F2} ativo={(g != null && g.Ativo)} pose={p.PoseClipe} q={p.PoseQuadro:F1}";
} }
