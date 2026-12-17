using UnityEngine; using UnityEditor;
public static class Script { public static string Run() {
    if (!EditorApplication.isPlaying) return "fora do play";
    var j = Object.FindFirstObjectByType<PipaVerse.Jogador>(); if (j == null) return "sem jogador";
    return "jogador ok grounded=" + j.grounded + " congelado=" + j.congelado + " t=" + Time.time.ToString("0.0");
} }
